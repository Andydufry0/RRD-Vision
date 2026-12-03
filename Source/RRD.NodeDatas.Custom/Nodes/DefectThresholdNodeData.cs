using G.Common.Attributes;
using G.Controls.Diagram.Presenter.DiagramDatas.Base;
using G.Controls.Diagram.Presenter.Flowables;
using G.VisionMaster.NodeData;
using G.VisionMaster.NodeData.Base;
using G.VisionMaster.NodeGroup.Groups.Preprocessings;
using G.VisionMaster.OpenCV.Base;
using OpenCvSharp;
using System.ComponentModel.DataAnnotations;

namespace RRD.NodeDatas.Custom;

/// <summary>
/// 示例算子：灰度阈值分割。
/// </summary>
/// <remarks>
/// 本文件同时是新增算子的模板。新增一个算子：
///   1. 复制本文件到同目录，文件名改成「类名.cs」（类名以 NodeData 结尾）；
///   2. 改类名、改 [Display(Name/GroupName/Description/Order)]；
///   3. 换掉实现的那个分类接口（决定它在界面哪一栏）；
///   4. 在 Invoke 的标注区内写自己的算法。
/// 不需要注册、不需要改 sln、不需要动框架代码 —— 编译后自动出现在工具箱。
///
/// 四要素：
/// 1. 继承 <see cref="OpenCVNodeDataBase"/>（自动带：输入图像源、ROI、结果图预览）；
/// 2. 实现一个分类接口，决定它出现在界面哪一栏（见下方对照表）；
/// 3. 类上加 [Icon] 与 [Display(Name/GroupName/Description/Order)]；
/// 4. 重写 Invoke，写自己的算法，用 this.OK(...) / this.Error(图, "原因") 返回。
///
/// 分类接口对照表（实现哪个就进哪一栏）：
///   ISrcImageGroupableNodeData       → 图像数据源（读图类，基类不同，不用 OpenCVNodeDataBase）
///   IPreprocessingGroupableNodeData → 图像预处理模块
///   IBlurGroupableNodeData          → 滤波模块
///   ITakeoffGroupableNodeData       → 图像分割提取模块
///   IMorphologyGroupableNodeData    → 形态学模块
///   IConditionGroupableNodeData     → 逻辑模块
///   IDetectorGroupableNodeData      → 对象识别模块
///   IFeatureDetectorOpenCVNodeData  → 特征识别模块
///   ITemplateMatchingGroupableNodeData → 模板匹配模块
///   IOtherGroupableNodeData         → 其他模块
///   IOutputGroupableNodeData        → 结果输出模块
///   IRrdGroupableNodeData           → RRD 产线算子（自有分类）
/// </remarks>
[Icon("\uE71C")]
[Display(Name = "缺陷阈值分割", GroupName = "图像预处理模块",
         Description = "按灰度阈值提取缺陷区域", Order = 100)]
public class DefectThresholdNodeData : OpenCVNodeDataBase, IPreprocessingGroupableNodeData
{
    private double _threshold = 128;
    [Display(Name = "阈值", GroupName = VisionPropertyGroupNames.RunParameters)]
    public double Threshold
    {
        get { return _threshold; }
        set
        {
            _threshold = value;
            RaisePropertyChanged();
            this.UpdateInvokeCurrent();   // 参数变了，界面上的节点自动重算
        }
    }

    private bool _invert;
    [Display(Name = "反向", GroupName = VisionPropertyGroupNames.RunParameters)]
    public bool Invert
    {
        get { return _invert; }
        set
        {
            _invert = value;
            RaisePropertyChanged();
            this.UpdateInvokeCurrent();
        }
    }

    /// <summary>
    /// 算子执行入口。
    /// </summary>
    /// <param name="srcImageNodeData">源头图像节点（模板匹配等需要取原图时用）。</param>
    /// <param name="from">上游接进来的图像，主输入走 from.Mat。</param>
    /// <param name="diagram">所属流程图。</param>
    protected override FlowableResult<Mat> Invoke(
        ISrcVisionNodeData<Mat> srcImageNodeData,
        IVisionNodeData<Mat> from,
        IFlowableDiagramData diagram)
    {
        Mat image = from?.Mat;
        if (image == null || image.Empty())
            return this.Error(image, "输入图像为空");

        // ==================== 你的算法写在这里 ====================
        using Mat gray = image.Channels() > 1
            ? image.CvtColor(ColorConversionCodes.BGR2GRAY)
            : image.Clone();

        Mat binary = gray.Threshold(
            this.Threshold,
            255,
            this.Invert ? ThresholdTypes.BinaryInv : ThresholdTypes.Binary);
        // =========================================================

        return this.OK(binary, $"缺陷分割完成，阈值={this.Threshold}");
    }
}
