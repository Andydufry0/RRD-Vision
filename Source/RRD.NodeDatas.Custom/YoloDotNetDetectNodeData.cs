using G.Common.Attributes;
using G.Controls.Diagram.Presenter.DiagramDatas.Base;
using G.Controls.Diagram.Presenter.Flowables;
using G.VisionMaster.NodeData;
using G.VisionMaster.NodeData.Base;
using G.VisionMaster.NodeGroup.Groups.Detector;
using G.VisionMaster.OpenCV.Base;
using OpenCvSharp;
using System.ComponentModel.DataAnnotations;
using System.IO;

namespace RRD.NodeDatas.Custom;

/// <summary>
/// YoloDotNet 目标检测算子（预留骨架）。
/// </summary>
/// <remarks>
/// 接入步骤（下一步做这块时按顺序补）：
/// 1. 在本项目 csproj 加 YoloDotNet 包引用；
/// 2. 在 <see cref="EnsureSession"/> 里按模型路径懒加载一次推理会话，
///    换模型时释放旧会话、重建新的（不要在 Invoke 里每次 new，会拖慢产线节拍）；
/// 3. 在 <see cref="Invoke"/> 的标注区内做推理并把检测框画到输出图上；
/// 4. 如需把类别/置信度/坐标传给下游算子，把结果写成本类的只读属性，
///    下游用 IVisionNodeData 取值即可。
///
/// 该节点已挂在「对象识别模块」分类下，现在运行会明确提示"未接入"，
/// 不会静默返回原图造成误判。
/// </remarks>
[Icon("\uE7B8")]
[Display(Name = "YoloDotNet 目标检测", GroupName = "对象识别模块",
         Description = "使用 YoloDotNet 运行自训练 YOLO 模型", Order = 100)]
public class YoloDotNetDetectNodeData : OpenCVNodeDataBase, IDetectorGroupableNodeData
{
    private string _modelPath = string.Empty;
    [Display(Name = "模型路径", GroupName = VisionPropertyGroupNames.RunParameters)]
    public string ModelPath
    {
        get { return _modelPath; }
        set
        {
            _modelPath = value;
            RaisePropertyChanged();
            this.ReleaseSession();        // 换模型必须释放旧会话
            this.UpdateInvokeCurrent();
        }
    }

    private double _confidence = 0.25;
    [Display(Name = "置信度", GroupName = VisionPropertyGroupNames.RunParameters)]
    public double Confidence
    {
        get { return _confidence; }
        set
        {
            _confidence = value;
            RaisePropertyChanged();
            this.UpdateInvokeCurrent();
        }
    }

    private double _iou = 0.45;
    [Display(Name = "IoU 阈值", GroupName = VisionPropertyGroupNames.RunParameters)]
    public double Iou
    {
        get { return _iou; }
        set
        {
            _iou = value;
            RaisePropertyChanged();
            this.UpdateInvokeCurrent();
        }
    }

    protected override FlowableResult<Mat> Invoke(
        ISrcVisionNodeData<Mat> srcImageNodeData,
        IVisionNodeData<Mat> from,
        IFlowableDiagramData diagram)
    {
        Mat image = from?.Mat;
        if (image == null || image.Empty())
            return this.Error(image, "输入图像为空");

        if (string.IsNullOrWhiteSpace(this.ModelPath))
            return this.Error(image, "未设置模型路径");
        if (!File.Exists(this.ModelPath))
            return this.Error(image, $"模型文件不存在：{this.ModelPath}");

        // ==================== YoloDotNet 推理接在这里 ====================
        // 1. var session = this.EnsureSession(this.ModelPath);
        // 2. var results = session.Run(image, this.Confidence, this.Iou);
        // 3. 遍历 results 画框 -> 输出 Mat
        // ==============================================================
        return this.Error(image, "YoloDotNet 尚未接入，请在 Invoke 中补全推理逻辑");
    }

    private void ReleaseSession()
    {
        // 预留：接入 YoloDotNet 后在此释放推理会话（IDisposable）
    }
}
