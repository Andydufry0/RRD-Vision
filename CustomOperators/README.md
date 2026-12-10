# 自定义算子扩展说明（含 AI 改动边界约束）

本文件夹是 RRD-Vision 新增算子的**唯一入口**。在这里复制一个 `.cs` 文件、改个类名，编译后算子就会自动出现在软件左侧工具箱里——不需要注册、不需要改 `.sln`、不需要动 `WPF-VisionMaster` 框架代码。

本文档有双重用途：

- **给开发者**：算子扩展的技术指南（第 1—8 章）。
- **给 AI / 智能体**：修改本项目的强制边界约束。任何 AI、自动化工具在改动代码前，必须先完整阅读并遵守下方「AI / 智能体改动边界」章节，越界改动一律无效。

## AI / 智能体改动边界（修改代码前必读）

### 允许改动（白名单，仅限以下文件）

| 文件 / 目录 | 允许的操作 |
| --- | --- |
| `CustomOperators/Nodes/**/*.cs` | 按算子建子目录并新增算子文件、修改算子实现（按第 2—4 章规范） |
| `CustomOperators/Models/` | 算子所需的模型资产（仅存放模型文件，经用户批准新增） |
| `CustomOperators/Groups/RrdNodeGroups.cs` | 仅在新增独立分组时添加分组壳子 |
| `CustomOperators/RRD.CustomOperators.csproj` | 仅在算子确需第三方库时添加 `PackageReference` |
| `CustomOperators/README.md` | 与代码同步更新本文档 |

除上表外的一切文件与目录，**未经用户明确批准，不得新增、修改、移动、重命名或删除**。

### 禁止改动（黑名单）

| 范围 | 说明 |
| --- | --- |
| `WPF-VisionMaster/` 整个目录 | 开源框架源码（全部 `.cs` / `.xaml` / 工程文件 / 文档）。算子扩展所需的一切扩展点（基类、分类接口、分组机制）均已存在，**没有任何改框架的理由** |
| `RRD.Vision/` 整个目录 | 主程序 |
| `RRD-Vision.sln` | 新算子 `.cs` 由 SDK 风格工程自动收录，不需要动解决方案 |
| `dist/`、`LICENSE`、根 `README.md` | 交付物与项目说明 |

### 行为红线

1. 不新建解决方案、工程或文件夹（`CustomOperators/Nodes/` 下按算子建子目录是唯一例外）；不移动 / 重命名 / 删除任何现有文件（同一算子目录内整理除外，移动后须同步更新本文档）。
2. 不引入与算子功能无关的依赖；添加 NuGet 包前先说明理由并征得用户同意。
3. 不修改框架源码。若产品需求确实要求改框架（如界面定制），必须先向用户说明并获得明确批准；批准后的改动处必须加 `RRD 定制` 注释并同步记录到本文档（先例：框架 `ZoomboxCursors.cs` 的光标定制）。
4. 不执行 `git commit` / `git push` 等写操作，除非用户明确要求。
5. 交付前强制验证：`dotnet build RRD-Vision.sln -c Release` 必须 0 错误；涉及算子功能时，还需启动软件确认算子出现在工具箱且功能可用。
6. 交付前自查：本次改动是否**全部**落在白名单内？如发现越界改动（自己产生的或历史遗留的），立即报告用户并等待指示，不要继续扩大改动。

## 1. 目录结构

```
CustomOperators/
├─ Nodes/                         算子文件，一个算子一个子目录
│  ├─ DefectThreshold/            模板算子（复制整个目录或只复制 .cs）
│  │  └─ DefectThresholdNodeData.cs
│  ├─ YoloDotNet/                 推理类算子骨架
│  │  └─ YoloDotNetDetectNodeData.cs
│  └─ PaddleOcr/                  百度飞桨 PaddleOCR（CPU/GPU 可切换）
│     ├─ PaddleOcrNodeData.cs     算子本体
│     └─ RapidOcrNet*.cs 等 16 个 RapidOcrNet 库源码（Apache-2.0，推理底座）
├─ Models/                        模型资产（用户批准新增）
│  └─ ch_PP-OCRv5_*.onnx 等 4 个  PP-OCRv5 中文模型与字典（csproj Content 声明复制到输出 models\ 目录）
├─ Groups/                        分类壳子，一般不用动
│  └─ RrdNodeGroups.cs            「RRD 产线算子」栏 + 并入框架分类的壳子
└─ RRD.CustomOperators.csproj     工程文件（只有加三方库时才需要改）
```

## 2. 三步新增一个算子

1. 在 `Nodes/` 下新建一个以算子命名的子目录（例如 `Nodes/MyDetector/`），复制 [Nodes/DefectThreshold/DefectThresholdNodeData.cs](Nodes/DefectThreshold/DefectThresholdNodeData.cs) 进去，**文件名改成类名**（类名保持 `xxxNodeData` 的命名习惯）。子目录里的 `.cs` 会被 SDK 风格工程自动收录，不需要改 `.csproj`。
2. 改类名、改 `[Display]` 的 `Name / GroupName / Description / Order`，保留或换一个分类接口。
3. 在 `Invoke` 方法里写算法，用 `this.OK(...)` / `this.Error(...)` 返回，编译运行即可。

## 3. 一个算子的四要素

```csharp
using G.Common.Attributes;
using G.Controls.Diagram.Presenter.DiagramDatas.Base;
using G.Controls.Diagram.Presenter.Flowables;
using G.VisionMaster.NodeData;
using G.VisionMaster.NodeData.Base;
using G.VisionMaster.NodeGroup.Groups.Preprocessings;   // 分类接口所在命名空间
using G.VisionMaster.OpenCV.Base;
using OpenCvSharp;
using System.ComponentModel.DataAnnotations;

namespace RRD.CustomOperators;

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
            this.UpdateInvokeCurrent();   // 参数变化后，节点自动重算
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

        // ==================== 在这里写你的算法 ====================
        using Mat gray = image.Channels() > 1
            ? image.CvtColor(ColorConversionCodes.BGR2GRAY)
            : image.Clone();

        Mat binary = gray.Threshold(this.Threshold, 255, ThresholdTypes.Binary);
        // =========================================================

        return this.OK(binary, $"阈值分割完成，阈值={this.Threshold}");
    }
}
```

### 3.1 基类

| 场景 | 基类 |
| --- | --- |
| 普通图像处理算子（有输入图像、需要结果预览） | `OpenCVNodeDataBase`，自动带输入图像源、ROI、结果图预览 |
| 图像数据源算子（读图/相机） | 继承 `OpenCVSrcFilesNodeDataBase` 等数据源基类，并实现 `ISrcImageGroupableNodeData` |

### 3.2 分类接口（决定出现在哪一栏）

类上实现哪个接口，算子就归到对应模块，`[Display]` 的 `GroupName` 与接口对应即可：

| 分类接口 | 工具箱栏目 |
| --- | --- |
| `ISrcImageGroupableNodeData` | 图像数据源 |
| `IPreprocessingGroupableNodeData` | 图像预处理模块 |
| `IBlurGroupableNodeData` | 滤波模块 |
| `ITakeoffGroupableNodeData` | 图像分割提取模块 |
| `IMorphologyGroupableNodeData` | 形态学模块 |
| `IConditionGroupableNodeData` | 逻辑模块 |
| `IDetectorGroupableNodeData` | 对象识别模块 |
| `IFeatureDetectorOpenCVNodeData` | 特征识别模块 |
| `ITemplateMatchingGroupableNodeData` | 模板匹配模块 |
| `IOtherGroupableNodeData` | 其他模块 |
| `IOutputGroupableNodeData` | 结果输出模块 |
| `IRrdGroupableNodeData` | RRD 产线算子（自有分类，排在最后） |

### 3.3 特性

- `[Display]`：**必须写**。`Name` 显示名、`GroupName` 所属栏目、`Description` 说明、`Order` 排序（小的在前）。
- `[Icon("\uE71C")]`：工具箱图标，字形来自 Segoe MDL2 Assets（[图标对照表](https://learn.microsoft.com/zh-cn/windows/apps/design/style/segoe-ui-symbol-font)）。也可以使用 `G.Extensions.FontIcon` 里的常量，如 `[Icon(FontIcons.Photo2)]`。

### 3.4 Invoke

```csharp
protected override FlowableResult<Mat> Invoke(
    ISrcVisionNodeData<Mat> srcImageNodeData,  // 源头图像节点（取原图时用）
    IVisionNodeData<Mat> from,                 // 上游接进来的图像，主输入取 from.Mat
    IFlowableDiagramData diagram)              // 所属流程图
```

- 输入图像是 OpenCV `Mat`，BGR 三通道。
- 返回 `this.OK(输出图, "提示文字")` 表示成功；返回 `this.Error(原图, "错误原因")` 表示失败。
- 返回的输出图会显示在节点预览和结果窗口。
- 非托管资源（`Mat` 等）用 `using` 及时释放，避免产线长时间运行内存上涨。

## 4. 参数（属性面板）

在类里加公开属性即可，属性面板会自动生成对应控件：

```csharp
private int _kernelSize = 3;

[Display(Name = "核大小", GroupName = VisionPropertyGroupNames.RunParameters)]
public int KernelSize
{
    get { return _kernelSize; }
    set
    {
        _kernelSize = value;
        RaisePropertyChanged();
        this.UpdateInvokeCurrent();
    }
}
```

- `GroupName` 用 `VisionPropertyGroupNames` 的常量：`RunParameters`（运行参数）、`BaseParameters`（基本参数）、`ResultParameters`（结果参数）、`FlowParameters`（流程控制）、`DisplayParameters`（显示参数）、`OtherParameters`（其他参数）。
- `double / int / bool / string / enum` 可直接生成控件，枚举会生成下拉框。
- **setter 里必须调用 `this.UpdateInvokeCurrent()`**，否则改参数后节点不会自动重算。

## 5. 需要引入第三方库时

在 `RRD.CustomOperators.csproj` 的 `ItemGroup` 里加包引用即可：

```xml
<ItemGroup>
  <PackageReference Include="你的包名" Version="x.y.z" />
</ItemGroup>
```

注意：

- 平台固定为 **x64 / win**（`net9.0-windows`）。
- 依赖原生 DLL 的库（如 OpenCV、ONNX Runtime）必须同时引入带 `runtime.win` 的运行时包，否则运行时报找不到 DLL。
- 重模型/会话不要放在 `Invoke` 里每次创建，应在参数 setter 里释放旧会话、按需懒加载（参考 `YoloDotNetDetectNodeData` 的注释）。

### 5.1 PaddleOCR（百度飞桨）专用说明

`PaddleOcrNodeData` 跑的是 **PP-OCRv5 中文 ONNX 模型 + ONNX Runtime 推理引擎**，支持 **CPU / GPU(CUDA) / GPU(TensorRT) 三档推理设备切换**（属性面板下拉，默认 CPU）。csproj 里相关引用：

| 引用 | 作用 |
| --- | --- |
| `Microsoft.ML.OnnxRuntime` 1.24.4（`ExcludeAssets="native"`） | ONNX Runtime managed 绑定；native 让位给 GPU 包，避免同名 `onnxruntime.dll` 抢位 |
| `Microsoft.ML.OnnxRuntime.Gpu` 1.24.4 | ONNX Runtime 原生库（**CUDA 12 构建**，含 CUDA/TensorRT EP；无显卡机器仍可正常走 CPU） |
| `SkiaSharp` 3.119.1 | 图像处理（Mat ↔ SKBitmap 零拷贝包装、中文绘制） |
| `Clipper2` 2.0.0 | 文本框轮廓后处理 |
| `Content Include="Models\*.onnx;..."` | 模型 4 文件复制到输出 `models\` 目录，并随项目引用传递到主程序 |

**为什么用 RapidOcrNet 源码而不是 PaddleOCRSharp：**
PaddleOCRSharp 的 NuGet 原生库（`paddle.runtime.win_x64`）是**纯 CPU 构建**，GPU 版要求自行编译 C++，产线部署不现实。ONNX Runtime 官方 GPU 包开箱即用（`AppendExecutionProvider_CUDA` 一行代码切 GPU），但 NuGet 上的 RapidOcrNet 包（3.x/4.x）全部绑定 ONNX Runtime 1.27+（CUDA 13 构建，与本机 CUDA 12.x 驱动不兼容）。因此把 RapidOcrNet 4.2.0 源码（Apache-2.0，15 个 `.cs`，随 `Nodes/` 分发）直接集成，并把 ONNX Runtime 钉在 **1.24.4（CUDA 12 构建）**——实测 RTX 5070 上 CPU/CUDA 双通路识别全部正确。

**模型文件（`Models/` 下 4 个，共约 22MB）：**
`ch_PP-OCRv5_det_mobile.onnx`（检测）、`ch_PP-LCNet_x0_25_textline_ori_cls_mobile.onnx`（方向分类）、`ch_PP-OCRv5_rec_mobile.onnx`（识别）、`ppocrv5_ch_dict.txt`（字典）。由 csproj 的 `Content` 声明复制到输出 `models\` 目录（与 Paddle 时代原生 DLL 的复制机制相同）；算子运行时从 `AppContext.BaseDirectory\models\` 加载，缺失时报"缺少模型文件"。

**推理设备与回落机制（写进了 `PaddleOcrNodeData` 注释）：**
- 属性「推理设备」下拉：`Cpu`（默认）/ `GpuCuda` / `GpuTensorRT`；
- GPU 档初始化失败自动沿 **TensorRT → CUDA → CPU** 链回落，并在识别消息里提示实际生效的设备（如"所选设备不可用，已自动回落到 CPU"）；
- CUDA 档要求 NVIDIA 显卡 + CUDA 12 运行库；TensorRT 档还需另行安装 TensorRT 库（ONNX Runtime GPU 包自带 TensorRT EP 适配层，但没有 TensorRT 本体），且 TensorRT EP 必须同时注册 CUDA EP 作为兜底（代码已处理）；
- 引擎（三个 ONNX 会话）静态复用全程序共享，设备/线程参数变化时重建；推理非线程安全，全程持锁串行；
- 识别结果除画到输出图外，还写入只读属性 `OcrText`（全文）、`OcrDetail`（分块明细）、`TextBlockCount`，下游算子可用 `IVisionNodeData` 取值；
- 多行文本识别走线程池并行（`RecMaxDegreeOfParallelism = -1`，实测比串行快约 1/3）。

**ROI 区域识别（2026-12-04 新增，写进了 `PaddleOcrNodeData` 注释）：**
- 属性「ROI范围」是基类 `ROINodeData` 自带的（支持 绘制 / 输入 / 继承 三种模式），设置后算子**先裁剪子图再识别**——只检测 ROI 内的字符，识别框坐标自动平移回全图（输出图预览、`OcrDetail` 里的坐标都是全图坐标）；
- 未设置 ROI（默认）或 ROI 无效（空框 / 宽高 <1 / 完全在图像外）时全图识别，行为与原来完全一致；ROI 与图像只有部分交集时自动钳制到边界内；
- 识别消息里会带出 ROI 生效标记（如 `OCR 完成（CPU）：识别到 2 个文本块，ROI(100,80 400×300)`）。

**实测数据（RTX 5070 Laptop 8GB，PP-OCRv5 det mobile 单模型，输入 1×3×640×640）：**

| 设备 | 会话创建 | 推理耗时 | 显存占用 | 备注 |
| --- | --- | --- | --- | --- |
| CPU | 68ms | 34~42ms | 0 | 默认档，任何机器可用 |
| GPU(CUDA) | 80ms | **4ms** | +131~263MB | `onnxruntime_providers_cuda.dll` 实际加载 |
| GPU(TensorRT) | 359~654ms | **2~3ms** | +870MB | 首次推理构建引擎 **21~25 秒**，之后极快 |

结论：单模型推理 GPU 比 CPU 快约 10 倍，但整条 OCR 流水线（det+cls+rec 三模型 + 图像预处理/后处理 + 多行调度）的总耗时差距明显缩小——多行大图实测 CPU 369ms / CUDA 379ms，瓶颈在 CPU 侧的预处理与后处理。因此默认 CPU，需要压榨单帧耗时的固定产线可选 CUDA；TensorRT 仅建议模型与输入尺寸长期固定的场景（首次构建引擎耗时较长）。

## 6. 编译与运行

```powershell
# 根目录执行
dotnet build RRD-Vision.sln -c Release
```

或用 Visual Studio 打开根目录的 `RRD-Vision.sln`，启动项目选 `RRD.Vision`，F5 运行。编译成功后算子会自动出现在左侧工具箱对应栏目。

## 7. 常见问题

| 现象 | 原因 / 处理 |
| --- | --- |
| 编译后工具箱里找不到算子 | 类不是 `public`；类是抽象类；缺少 public 无参构造函数；没有实现分类接口；没有写 `[Display]` |
| 运行时报 `MissingMethodException` | 算子类写了带参数的构造函数。框架用 `Activator.CreateInstance` 创建实例，必须保留无参构造 |
| 算子出现在错误的栏目 | 实现的分类接口不对，对照 3.2 表格修改 |
| 改了参数结果不更新 | 属性 setter 漏了 `this.UpdateInvokeCurrent()` |
| 运行提示"输入图像为空" | 上游没有连接图像源，或上游算子返回了空图 |
| 运行时找不到原生 DLL | 缺少对应 `runtime.win` 运行时包，或平台不是 x64 |
| 自己新建了工程但算子不显示 | 新工程需被 `RRD.Vision` 引用，并加入画布的节点分组加载（参考 `OpenCVVisionDiagramData`） |

## 8. 开发约定

- 命名空间统一 `RRD.CustomOperators`。
- 一个算子一个文件，文件名与类名一致，类名以 `NodeData` 结尾。
- 算子只放在 `Nodes/`；`Groups/` 用于分类壳子，只有在新增独立大类时才需要改动。
- 不要修改 `WPF-VisionMaster/` 下的框架源码；扩展统一在本工程内完成。
- 提交前至少执行一次 `dotnet build RRD-Vision.sln -c Release`，确认 0 错误。
- AI / 智能体参与者以文档开头的「AI / 智能体改动边界」为准，本章为人工开发的补充约定。
