using G.App.VisionMaster.OpenCV.NodeDatas.SrcImages;
using G.Controls.Diagram.Datas;
using G.VisionMaster.DiagramData;
using G.VisionMaster.Network.Groups;
using G.VisionMaster.NodeGroup.Groups.SrcImages;

namespace G.App.VisionMaster.OpenCV.DiagramDatas;

[Display(Name = "机器视觉流程", GroupName = "机器视觉", Order = 0)]
public class OpenCVVisionDiagramData : VisionDiagramDataBase
{
    protected override IEnumerable<INodeDataGroup> CreateNodeGroups()
    {
        List<INodeDataGroup> groups = typeof(OpenCVSrcImageDataGroup).GetInstances<IImageDataGroup>()
            // 自有算子程序集：其内每个分类壳子会扫描本程序集的算子，与框架分类同名合并
            .Concat(typeof(RRD.NodeDatas.Custom.RrdDataGroup).GetInstances<IImageDataGroup>())
            .Concat(this.CreateLocalNodeGroups())
            .OrderBy(x => x.Order)
            .ToList();
        return MergeGroupsByName(groups);
    }

    /// <summary>
    /// 按分组名合并同名分类：框架分类与自有分类壳子指向同一栏，避免界面上出现两个同名分组。
    /// </summary>
    private static IEnumerable<INodeDataGroup> MergeGroupsByName(IEnumerable<INodeDataGroup> groups)
    {
        List<INodeDataGroup> merged = new List<INodeDataGroup>();
        Dictionary<string, INodeDataGroup> byName = new Dictionary<string, INodeDataGroup>();
        foreach (INodeDataGroup group in groups)
        {
            string key = group.Name ?? group.GetType().Name;
            if (byName.TryGetValue(key, out INodeDataGroup host))
            {
                foreach (INodeData nodeData in group.NodeDatas)
                {
                    if (!host.NodeDatas.Contains(nodeData))
                        host.NodeDatas.Add(nodeData);
                }
                continue;
            }
            byName[key] = group;
            merged.Add(group);
        }
        return merged;
    }

    private IEnumerable<INodeDataGroup> CreateLocalNodeGroups()
    {
        OnnxDataGroup dnn = new OnnxDataGroup();
        dnn.NodeDatas.Add(new Yolov5OnnxNodeData());
        //dnn.NodeDatas.Add(new Yolov5RuntimeOnnxNodeData());
        dnn.NodeDatas.Add(new AgeInferOnnxNodeData());
        dnn.NodeDatas.Add(new GenderClsOnnxNodeData());
        dnn.NodeDatas.Add(new HumanSemSegOnnxNodeData());
        dnn.NodeDatas.Add(new Yolov5FaceOnnxNodeData());
        yield return dnn;
        yield return new OpenCVZooNodeDataGroup();
        yield return new NetworkDataGroup();
    }
}
