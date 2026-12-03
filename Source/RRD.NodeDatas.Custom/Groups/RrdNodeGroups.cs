using G.Common.Attributes;
using G.Controls.Diagram.Datas;
using G.Controls.Diagram.Presenter.DiagramDatas.Base;
using G.Extensions.Common;
using G.Extensions.Mvvm.ViewModels;
using G.VisionMaster.NodeGroup.Groups.Blurs;
using G.VisionMaster.NodeGroup.Groups.Conditions;
using G.VisionMaster.NodeGroup.Groups.Detector;
using G.VisionMaster.NodeGroup.Groups.Morphologys;
using G.VisionMaster.NodeGroup.Groups.Others;
using G.VisionMaster.NodeGroup.Groups.Outputs;
using G.VisionMaster.NodeGroup.Groups.Preprocessings;
using G.VisionMaster.NodeGroup.Groups.SrcImages;
using G.VisionMaster.NodeGroup.Groups.Takeoffs;
using G.VisionMaster.NodeGroup.Groups.TemplateMatchings;
using G.VisionMaster.OpenCV.Base;
using G.VisionMaster.OpenCV.NodeDataGroups;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace RRD.NodeDatas.Custom;

/// <summary>
/// RRD 自有分类的标记接口：实现该接口的算子会出现在左侧「RRD 产线算子」栏。
/// </summary>
public interface IRrdGroupableNodeData : INodeData, IDisplayBindable
{
}

// ============================================================================
//  以下为「并入框架已有分类」的分组壳子。
//
//  框架的每个分组只扫描"自己所在程序集"里的算子（this.GetType().Assembly），
//  所以在 G.VisionMaster.OpenCV 里的算子能被扫到，而本程序集里的扫不到。
//
//  继承一下父分组，GetType() 就指向了本程序集，于是本程序集里实现了对应
//  分类接口的算子就会被扫出来；画布侧再按分组名合并，界面上不会多出一栏。
//
//  用法：算子实现对应的分类接口即可，无需改这里。
//      IPreprocessingGroupableNodeData → 图像预处理模块
//      IDetectorGroupableNodeData      → 对象识别模块
//      IOtherGroupableNodeData         → 其他模块
//      ...
// ============================================================================

/// <summary>图像数据源分类壳子</summary>
public class RrdSrcImageDataGroup : SrcImageDataGroup
{
}

/// <summary>图像预处理模块分类壳子</summary>
public class RrdPreprocessingDataGroup : PreprocessingDataGroup
{
}

/// <summary>滤波模块分类壳子</summary>
public class RrdBlurDataGroup : BlurDataGroup
{
}

/// <summary>图像分割提取模块分类壳子</summary>
public class RrdTakeoffDataGroup : TakeoffDataGroup
{
}

/// <summary>形态学模块分类壳子</summary>
public class RrdMorphologyDataGroup : MorphologyDataGroup
{
}

/// <summary>逻辑模块分类壳子</summary>
public class RrdConditionDataGroup : ConditionDataGroup
{
}

/// <summary>模板匹配模块分类壳子</summary>
public class RrdTemplateMatchingDataGroup : TemplateMatchingDataGroup
{
}

/// <summary>对象识别模块分类壳子</summary>
public class RrdDetectorDataGroup : DetectorDataGroup
{
}

/// <summary>
/// 特征识别模块分类壳子。
/// 注意：框架该分组把程序集写死成 typeof(IFeatureDetectorOpenCVNodeData).Assembly，继承改不掉，
/// 必须覆盖 CreateNodeDatas 指向本程序集，否则扫出来的还是框架自己那批算子。
/// </summary>
public class RrdFeatureDetectorDataGroup : FeatureDetectorDataGroup
{
    protected override IEnumerable<INodeData> CreateNodeDatas()
        => this.GetType().Assembly.GetInstances<IFeatureDetectorOpenCVNodeData>().OrderBy(x => x.Order);
}

/// <summary>其他模块分类壳子</summary>
public class RrdOtherDataGroup : OtherDataGroup
{
}

/// <summary>结果输出模块分类壳子</summary>
public class RrdOutputDataGroup : OutputDataGroup
{
}

// ============================================================================
//  RRD 自有分类：不归入框架任何模块的算子放这里（Order 20000，排在最后）
// ============================================================================

/// <summary>
/// RRD 产线算子分类：收集本程序集中实现了 <see cref="IRrdGroupableNodeData"/> 的算子。
/// </summary>
[Icon("\uE7B8")]
[Display(Name = "RRD 产线算子", Description = "公司自研产线专用算子", Order = 20000)]
public class RrdDataGroup : NodeDataGroupBase, IImageDataGroup
{
    protected override IEnumerable<INodeData> CreateNodeDatas()
    {
        return this.GetType().Assembly.GetInstances<IRrdGroupableNodeData>().OrderBy(x => x.Order);
    }
}
