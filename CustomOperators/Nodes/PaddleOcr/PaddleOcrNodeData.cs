using G.Common.Attributes;
using G.Controls.Diagram.Presenter.DiagramDatas.Base;
using G.Controls.Diagram.Presenter.Flowables;
using G.Extensions.FontIcon;
using G.VisionMaster.NodeData;
using G.VisionMaster.NodeData.Base;
using G.VisionMaster.NodeGroup.Groups.Detector;
using G.VisionMaster.OpenCV.Base;
using Microsoft.ML.OnnxRuntime;
using OpenCvSharp;
using RapidOcrNet;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Text;

namespace RRD.CustomOperators;

/// <summary>
/// PaddleOCR 推理设备。
/// </summary>
public enum PaddleOcrInferenceDevice
{
    /// <summary>CPU 推理（默认，所有机器可用）</summary>
    Cpu,
    /// <summary>GPU CUDA 推理（需 NVIDIA 显卡 + CUDA 12 运行库；初始化失败自动回落 CPU）</summary>
    GpuCuda,
    /// <summary>GPU TensorRT 加速（需额外安装 TensorRT 运行库；失败自动回落 CUDA，再回落 CPU；首次运行需构建引擎，耗时较长）</summary>
    GpuTensorRT,
}

/// <summary>
/// 百度飞桨 PaddleOCR 文字识别算子（离线）。
/// </summary>
/// <remarks>
/// 功能：对输入图像做文本检测 + 文本识别，把识别结果绘制到输出图，
/// 并把全文写入结果属性（下游算子可用 IVisionNodeData 取 OcrText）。
///
/// 推理底座（重要）：
///   1. 底层用 PaddleOCR 官方 PP-OCRv5 ONNX 模型 + ONNX Runtime 推理引擎
///      （RapidOcrNet 源码集成，Apache-2.0，随 Nodes\ 目录分发）；
///      模型与字典由 csproj 的 Content 声明复制到输出 models\ 目录；
///   2. 推理设备可选 CPU / GPU(CUDA) / GPU(TensorRT)。GPU 需要 NVIDIA 显卡与
///      CUDA 12 运行库；TensorRT 需要另行安装 TensorRT 库。任何一档初始化失败
///      都会自动降级（TensorRT → CUDA → CPU）并在识别消息里提示实际生效的设备；
///   3. 引擎（三个 ONNX 会话）初始化开销大，用静态字段全程序复用，
///      设备/线程参数变化时重建；推理非线程安全，全程持锁串行。
///   4. 属性「ROI范围」（基础参数组，基类 ROINodeData 自带，支持 绘制/输入/继承 三种模式）：
///      设置后只在 ROI 内识别（先裁剪再推理），识别框坐标自动平移回全图输出；
///      未设置或无效则全图识别。
/// </remarks>
[Icon(FontIcons.Font)]
[Display(Name = "PaddleOCR 文字识别", GroupName = "对象识别模块",
         Description = "百度飞桨 PaddleOCR 离线识别图中文字（中英文/数字），支持 CPU/GPU 推理切换，结果绘制到输出图并写入结果属性", Order = 101)]
public class PaddleOcrNodeData : OpenCVNodeDataBase, IDetectorGroupableNodeData
{
    // ==================== 引擎（静态复用，全程序共享一份） ====================

    private static RapidOcr _engine;
    private static string _engineKey = string.Empty;
    private static readonly object EngineLock = new object();

    // ==================== 模型路径（csproj Content 复制到输出 models\ 目录） ====================

    private static readonly string ModelsDir = Path.Combine(AppContext.BaseDirectory, "models");
    private static readonly string DetModelPath = Path.Combine(ModelsDir, "ch_PP-OCRv5_det_mobile.onnx");
    private static readonly string ClsModelPath = Path.Combine(ModelsDir, "ch_PP-LCNet_x0_25_textline_ori_cls_mobile.onnx");
    private static readonly string RecModelPath = Path.Combine(ModelsDir, "ch_PP-OCRv5_rec_mobile.onnx");
    private static readonly string KeysPath = Path.Combine(ModelsDir, "ppocrv5_ch_dict.txt");

    // ==================== 运行参数（设备/线程变化会重建引擎） ====================

    private PaddleOcrInferenceDevice _inferenceDevice = PaddleOcrInferenceDevice.Cpu;
    [Display(Name = "推理设备", GroupName = VisionPropertyGroupNames.RunParameters,
             Description = "CPU：所有机器可用（默认）；GPU(CUDA)：需 NVIDIA 显卡 + CUDA 12 运行库；GPU(TensorRT)：需安装 TensorRT 库，首次运行需构建引擎（分钟级），仅建议固定模型的长期产线。GPU 初始化失败自动回落 CPU 并提示")]
    public PaddleOcrInferenceDevice InferenceDevice
    {
        get { return _inferenceDevice; }
        set
        {
            _inferenceDevice = value;
            RaisePropertyChanged();
            ResetEngine();
            this.UpdateInvokeCurrent();
        }
    }

    private int _cpuThreads = 0;
    [Display(Name = "CPU 线程数", GroupName = VisionPropertyGroupNames.RunParameters,
             Description = "CPU 推理线程数，0 = 自动（按 CPU 核数）")]
    public int CpuThreads
    {
        get { return _cpuThreads; }
        set
        {
            _cpuThreads = value;
            RaisePropertyChanged();
            ResetEngine();
            this.UpdateInvokeCurrent();
        }
    }

    private bool _useAngleCls = false;
    [Display(Name = "方向分类", GroupName = VisionPropertyGroupNames.RunParameters,
             Description = "是否使用文字方向分类器（处理上下颠倒文本，略慢）")]
    public bool UseAngleCls
    {
        get { return _useAngleCls; }
        set
        {
            _useAngleCls = value;
            RaisePropertyChanged();
            this.UpdateInvokeCurrent();
        }
    }

    private int _maxSideLen = 1024;
    [Display(Name = "最长边缩放", GroupName = VisionPropertyGroupNames.RunParameters,
             Description = "输入图像最长边超过此值则等比缩小（越小越快，精度略降；0 = 按短边自适应缩放）")]
    public int MaxSideLen
    {
        get { return _maxSideLen; }
        set
        {
            _maxSideLen = value;
            RaisePropertyChanged();
            this.UpdateInvokeCurrent();
        }
    }

    private double _boxThresh = 0.3;
    [Display(Name = "检测框阈值", GroupName = VisionPropertyGroupNames.RunParameters,
             Description = "文本检测二值化阈值，越小越容易检出（漏检可调小）")]
    public double BoxThresh
    {
        get { return _boxThresh; }
        set
        {
            _boxThresh = value;
            RaisePropertyChanged();
            this.UpdateInvokeCurrent();
        }
    }

    private double _unclipRatio = 1.6;
    [Display(Name = "框紧致度", GroupName = VisionPropertyGroupNames.RunParameters,
             Description = "文本框扩张系数，越小框越贴近文字")]
    public double UnclipRatio
    {
        get { return _unclipRatio; }
        set
        {
            _unclipRatio = value;
            RaisePropertyChanged();
            this.UpdateInvokeCurrent();
        }
    }

    private double _minScore = 0.5;
    [Display(Name = "最低置信度", GroupName = VisionPropertyGroupNames.RunParameters,
             Description = "低于此平均字符分数的文本行将被丢弃（0.5 为官方推荐值）")]
    public double MinScore
    {
        get { return _minScore; }
        set
        {
            _minScore = value;
            RaisePropertyChanged();
            this.UpdateInvokeCurrent();
        }
    }

    // ==================== 显示参数（不影响引擎） ====================

    private bool _drawMark = true;
    [Display(Name = "绘制文本框", GroupName = VisionPropertyGroupNames.DisplayParameters)]
    public bool DrawMark
    {
        get { return _drawMark; }
        set
        {
            _drawMark = value;
            RaisePropertyChanged();
            this.UpdateInvokeCurrent();
        }
    }

    private bool _drawText = true;
    [Display(Name = "绘制识别文字", GroupName = VisionPropertyGroupNames.DisplayParameters)]
    public bool DrawText
    {
        get { return _drawText; }
        set
        {
            _drawText = value;
            RaisePropertyChanged();
            this.UpdateInvokeCurrent();
        }
    }

    private double _textScale = 1.0;
    [Display(Name = "文字缩放", GroupName = VisionPropertyGroupNames.DisplayParameters,
             Description = "绘制文字的大小缩放比例")]
    public double TextScale
    {
        get { return _textScale; }
        set
        {
            _textScale = value;
            RaisePropertyChanged();
            this.UpdateInvokeCurrent();
        }
    }

    private int _thickness = 1;
    [Display(Name = "框线宽", GroupName = VisionPropertyGroupNames.DisplayParameters)]
    public int Thickness
    {
        get { return _thickness; }
        set
        {
            _thickness = value;
            RaisePropertyChanged();
            this.UpdateInvokeCurrent();
        }
    }

    // ==================== 结果属性（只读，供下游算子取值） ====================

    /// <summary>全部文本块按检测顺序拼接的识别全文。</summary>
    [Display(Name = "识别全文", GroupName = VisionPropertyGroupNames.ResultParameters)]
    public string OcrText { get; private set; } = string.Empty;

    /// <summary>每个文本块一行：文字（置信度，位置），便于排查。</summary>
    [Display(Name = "识别明细", GroupName = VisionPropertyGroupNames.ResultParameters)]
    public string OcrDetail { get; private set; } = string.Empty;

    /// <summary>识别到的文本块数量。</summary>
    [Display(Name = "文本块数量", GroupName = VisionPropertyGroupNames.ResultParameters)]
    public int TextBlockCount { get; private set; }

    protected override FlowableResult<Mat> Invoke(
        ISrcVisionNodeData<Mat> srcImageNodeData,
        IVisionNodeData<Mat> from,
        IFlowableDiagramData diagram)
    {
        Mat image = from?.Mat;
        if (image == null || image.Empty())
            return this.Error(image, "输入图像为空");

        if (!EnsureEngine(out string actualDevice, out string initError))
            return this.Error(image, $"PaddleOCR 引擎初始化失败：{initError}");

        Mat output = null;
        try
        {
            // 输入统一归一成 8 位 BGR（灰度/16 位/BGRA 都能进引擎）
            output = ToBgr8(image);

            // ROI 范围（基类 ROINodeData 自带属性，支持 绘制/输入/继承 三种模式）：
            // 设置了有效 ROI 时先裁剪子图再识别（只检测区域内字符），识别坐标平移回全图；
            // 未设置或无效（空框/越界/完全在图外）则全图识别，行为与原来一致。
            OpenCvSharp.Rect? roi = GetEffectiveRoi(output, this.ROI?.Rect ?? System.Windows.Rect.Empty);
            using Mat roiMat = roi is null ? null : new Mat(output, roi.Value);   // ROI 子图视图（共享数据，不拷贝）
            Mat ocrInput = roiMat ?? output;

            // BGR Mat → BGRA 内存直接包装为 SKBitmap（零拷贝），进 ONNX 推理
            List<(string Text, double Score, Rect Rect)> blocks;
            using (Mat bgra = ocrInput.CvtColor(ColorConversionCodes.BGR2BGRA))
            using (var bmp = new SKBitmap())
            {
                if (!bmp.InstallPixels(new SKImageInfo(bgra.Width, bgra.Height, SKColorType.Bgra8888, SKAlphaType.Opaque), bgra.Data))
                    throw new InvalidOperationException("SKBitmap 包装输入图像失败");

                var options = RapidOcrOptions.Default with
                {
                    ImgResize = this.MaxSideLen,        // 长边上限（0 = 短边自适应）
                    BoxThresh = (float)this.BoxThresh,
                    UnClipRatio = (float)this.UnclipRatio,
                    DoAngle = this.UseAngleCls,
                    TextScore = (float)this.MinScore,
                    RecMaxDegreeOfParallelism = -1,     // 多行文本识别走线程池并行（实测比串行快约 1/3）
                };

                lock (EngineLock)
                {
                    OcrResult ocrResult = _engine.Detect(bmp, options);
                    blocks = ExtractBlocks(ocrResult);
                }
            }

            if (roi is not null)
            {
                // 子图坐标平移回全图（输出图/预览/下游属性都用全图坐标）
                blocks = blocks.Select(b => (b.Text, b.Score, new Rect(b.Rect.X + roi.Value.X, b.Rect.Y + roi.Value.Y, b.Rect.Width, b.Rect.Height))).ToList();
            }

            if (blocks.Count > 0 && (this.DrawMark || this.DrawText))
                DrawResults(output, blocks);

            this.TextBlockCount = blocks.Count;
            this.OcrText = string.Join(Environment.NewLine, blocks.Select(b => b.Text));
            var detail = new StringBuilder();
            foreach (var b in blocks)
            {
                detail.AppendLine($"{b.Text}（置信度 {b.Score:F3}，区域 x={b.Rect.X}, y={b.Rect.Y}, w={b.Rect.Width}, h={b.Rect.Height}）");
            }
            this.OcrDetail = detail.ToString().TrimEnd();
            RaisePropertyChanged(nameof(OcrText));
            RaisePropertyChanged(nameof(OcrDetail));
            RaisePropertyChanged(nameof(TextBlockCount));

            string roiNote = roi is null
                ? string.Empty
                : $"，ROI({roi.Value.X},{roi.Value.Y} {roi.Value.Width}×{roi.Value.Height})";
            string deviceNote = actualDevice == this.InferenceDevice.ToString()
                ? string.Empty
                : $"（所选设备不可用，已自动回落到 {actualDevice}）";
            string message = blocks.Count > 0
                ? $"OCR 完成（{actualDevice}）：识别到 {blocks.Count} 个文本块{roiNote}{deviceNote}"
                : $"OCR 完成（{actualDevice}）：未识别到文本{roiNote}{deviceNote}（可调低检测框阈值，或检查图像清晰度 / ROI 范围）";
            return this.OK(output, message);
        }
        catch (Exception ex)
        {
            output?.Dispose();
            return this.Error(image, $"OCR 识别异常：{ex.Message}");
        }
    }

    /// <summary>把 OcrResult 转成（文字，分数，包围矩形）列表。</summary>
    private static List<(string Text, double Score, Rect Rect)> ExtractBlocks(OcrResult ocrResult)
    {
        var blocks = new List<(string Text, double Score, Rect Rect)>();
        if (ocrResult?.TextBlocks == null) return blocks;

        foreach (var block in ocrResult.TextBlocks)
        {
            if (block == null || block.BoxPoints == null || block.BoxPoints.Length == 0)
                continue;

            double score = block.CharScores != null && block.CharScores.Length > 0
                ? block.CharScores.Average()
                : block.BoxScore;

            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;
            foreach (var p in block.BoxPoints)
            {
                minX = Math.Min(minX, p.X);
                minY = Math.Min(minY, p.Y);
                maxX = Math.Max(maxX, p.X);
                maxY = Math.Max(maxY, p.Y);
            }
            int x = (int)Math.Floor(minX);
            int y = (int)Math.Floor(minY);
            int w = Math.Max(1, (int)Math.Ceiling(maxX - minX));
            int h = Math.Max(1, (int)Math.Ceiling(maxY - minY));
            blocks.Add((block.Text ?? string.Empty, score, new Rect(x, y, w, h)));
        }
        return blocks;
    }

    /// <summary>
    /// 把属性面板「ROI范围」（System.Windows.Rect，绘制/输入/继承三种模式统一给 Rect）
    /// 转成钳制到图像边界内的 OpenCvSharp.Rect；未设置、空框或完全在图外时返回 null（= 全图识别）。
    /// </summary>
    private static OpenCvSharp.Rect? GetEffectiveRoi(Mat image, System.Windows.Rect roi)
    {
        if (roi.IsEmpty || roi.Width < 1 || roi.Height < 1)
            return null;

        double x = Math.Max(0, roi.X);
        double y = Math.Max(0, roi.Y);
        double right = Math.Min(image.Width, roi.X + roi.Width);
        double bottom = Math.Min(image.Height, roi.Y + roi.Height);
        if (right - x < 1 || bottom - y < 1)
            return null;    // ROI 与图像无交集 → 全图

        return new OpenCvSharp.Rect((int)x, (int)y, (int)(right - x), (int)(bottom - y));
    }

    /// <summary>
    /// 懒加载 OCR 引擎（静态复用）。按所选设备初始化，失败时沿
    /// TensorRT → CUDA → CPU 链自动回落，并带出实际生效的设备名。
    /// </summary>
    private bool EnsureEngine(out string actualDevice, out string error)
    {
        actualDevice = this.InferenceDevice.ToString();
        error = string.Empty;

        // 引擎存在且设备/线程参数未变 → 直接复用
        string key = $"{this.InferenceDevice}|{this.CpuThreads}";
        if (_engine != null && _engineKey == key) return true;

        lock (EngineLock)
        {
            if (_engine != null && _engineKey == key) return true;

            // 模型文件缺失直接报错（不回落，设备无关）
            string missing = new[] { DetModelPath, ClsModelPath, RecModelPath, KeysPath }
                .FirstOrDefault(p => !File.Exists(p));
            if (missing != null)
            {
                error = $"缺少模型文件 {Path.GetFileName(missing)}（应随程序发布在 models\\ 目录）";
                return false;
            }

            // 设备回落链：TensorRT → CUDA → CPU
            var chain = this.InferenceDevice switch
            {
                PaddleOcrInferenceDevice.GpuTensorRT => new[]
                {
                    (PaddleOcrInferenceDevice.GpuTensorRT, "GPU(TensorRT)"),
                    (PaddleOcrInferenceDevice.GpuCuda, "GPU(CUDA)"),
                    (PaddleOcrInferenceDevice.Cpu, "CPU"),
                },
                PaddleOcrInferenceDevice.GpuCuda => new[]
                {
                    (PaddleOcrInferenceDevice.GpuCuda, "GPU(CUDA)"),
                    (PaddleOcrInferenceDevice.Cpu, "CPU"),
                },
                _ => new[] { (PaddleOcrInferenceDevice.Cpu, "CPU") },
            };

            var errors = new List<string>();
            foreach (var (device, displayName) in chain)
            {
                try
                {
                    var ocr = new RapidOcr();
                    try
                    {
                        using SessionOptions so = RapidOcr.GetDefaultSessionOptions(this.CpuThreads);
                        if (device == PaddleOcrInferenceDevice.GpuTensorRT)
                        {
                            // TensorRT EP 官方要求同时注册 CUDA EP：TRT 不支持的节点由 CUDA 兜底
                            so.AppendExecutionProvider_Tensorrt(0);
                            so.AppendExecutionProvider_CUDA(0);
                        }
                        else if (device == PaddleOcrInferenceDevice.GpuCuda)
                            so.AppendExecutionProvider_CUDA(0);

                        ocr.InitModels(DetModelPath, ClsModelPath, RecModelPath, KeysPath, so);

                        _engine?.Dispose();
                        _engine = ocr;
                        _engineKey = $"{this.InferenceDevice}|{this.CpuThreads}";
                        actualDevice = displayName;
                        return true;
                    }
                    catch
                    {
                        ocr.Dispose();
                        throw;
                    }
                }
                catch (Exception ex)
                {
                    errors.Add($"{displayName}: {ex.Message}");
                }
            }

            error = string.Join("；", errors);
            return false;
        }
    }

    /// <summary>设备/线程参数变化时释放引擎，下次 Invoke 重建。</summary>
    private void ResetEngine()
    {
        lock (EngineLock)
        {
            _engine?.Dispose();
            _engine = null;
            _engineKey = string.Empty;
        }
    }

    /// <summary>把输入归一成 8 位 BGR 三通道（引擎要求 8bit 图）。</summary>
    private static Mat ToBgr8(Mat src)
    {
        if (src.Type() == MatType.CV_8UC3)
            return src.Clone();

        Mat normalized = null;
        try
        {
            Mat input = src;
            if (src.Depth() != MatType.CV_8U)
            {
                normalized = new Mat();
                Cv2.ConvertScaleAbs(src, normalized);
                input = normalized;
            }
            return input.Channels() == 1
                ? input.CvtColor(ColorConversionCodes.GRAY2BGR)
                : input.CvtColor(ColorConversionCodes.BGRA2BGR);
        }
        finally
        {
            normalized?.Dispose();
        }
    }

    /// <summary>
    /// 把文本框/文字画到输出图上。中文用 SkiaSharp 渲染（OpenCV PutText 不支持中文会乱码）。
    /// </summary>
    private void DrawResults(Mat img, List<(string Text, double Score, Rect Rect)> blocks)
    {
        if (img == null || img.Empty()) return;

        if (this.DrawMark)
        {
            var scalar = new Scalar(50, 205, 50);   // 春绿色，标记框
            foreach (var b in blocks)
            {
                Cv2.Rectangle(img, b.Rect, scalar, this.Thickness);
            }
        }

        var withText = blocks.Where(b => !string.IsNullOrEmpty(b.Text)).ToList();
        if (!this.DrawText || withText.Count == 0) return;

        try
        {
            // BGR → BGRA 共享内存包装成 SKBitmap，画完后转回 BGR 写回
            using Mat bgra = img.CvtColor(ColorConversionCodes.BGR2BGRA);
            using var bmp = new SKBitmap();
            if (!bmp.InstallPixels(new SKImageInfo(bgra.Width, bgra.Height, SKColorType.Bgra8888, SKAlphaType.Opaque), bgra.Data))
                throw new InvalidOperationException("SKBitmap 包装图像失败");

            using var canvas = new SKCanvas(bmp);
            using var typeface = SKTypeface.FromFamilyName("Microsoft YaHei")
                ?? SKTypeface.FromFamilyName(null);
            float fontSize = (float)(this.TextScale <= 0 ? 1.0 : this.TextScale) * 16f;
            using var font = new SKFont(typeface, fontSize);
            using var paint = new SKPaint { Color = SKColors.Red, IsAntialias = true };

            var metrics = font.Metrics;
            float textHeight = metrics.Descent - metrics.Ascent;
            foreach (var b in withText)
            {
                float tw = font.MeasureText(b.Text);
                float th = textHeight;
                float tx = b.Rect.X;
                float ty = b.Rect.Y - th;            // 默认贴框左上角上方
                if (ty < 0) ty = b.Rect.Y;           // 上方不足 → 框内顶端
                if (tx + tw > bmp.Width) tx = Math.Max(0, bmp.Width - tw);
                if (tx < 0) tx = 0;
                if (ty < 0) ty = 0;
                canvas.DrawText(b.Text, tx, ty - metrics.Ascent, font, paint);
            }
            canvas.Flush();

            using Mat back = bgra.CvtColor(ColorConversionCodes.BGRA2BGR);
            back.CopyTo(img);
        }
        catch
        {
            foreach (var b in withText)
            {
                Cv2.PutText(img, b.Text, new OpenCvSharp.Point(b.Rect.X, Math.Max(10, b.Rect.Y - 2)),
                    HersheyFonts.HersheySimplex, this.TextScale <= 0 ? 1.0 : this.TextScale,
                    new Scalar(0, 0, 255), 1);
            }
        }
    }
}
