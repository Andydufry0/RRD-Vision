# RRD-Vision 工业视觉检测系统

> **来源声明**
>
> 本项目**基于开源项目 [WPF-VisionMaster](https://github.com/xingshuai0603/WPFVisionSolution) 开发**。
>
> - **原作者**：xingshuai0603（版权声明署名 `G`）
> - **原项目源码**：https://github.com/xingshuai0603/WPFVisionSolution
> - **原项目协议**：[MIT License](ThirdParty/WPF-VisionMaster/LICENSE)（可商用、可闭源分发，义务为保留版权声明）
> - **本项目沿用的部分**：`ThirdParty/WPF-VisionMaster/` 目录下的全部框架源码 —— 视觉算法框架、OpenCV/ONNX 算子、流程图引擎、工程模型、WPF 控件库、设置/主题/模块体系及应用基类。该部分按 MIT 协议原样引入并在此基础上修改。
> - **本项目原创的部分**：`Source/` 目录下的启动入口、应用配置、部署路径服务与自定义算子库。

工业视觉检测系统（WPF / .NET 9），启动即用、绿色部署。

## 下载与使用

### 普通用户（推荐）：直接下载可执行包

到 [Releases](https://github.com/Andydufry0/RRD-Vision/releases) 页面下载最新版本压缩包：

| 文件 | 说明 |
|------|------|
| `RRD-Vision-v1.0.0-win-x64.zip` | Windows 64 位独立运行包（已内置 .NET 运行时，无需安装任何环境） |

使用步骤：

1. 下载压缩包并解压到任意目录（如 `D:\RRD-Vision`）
2. 双击 `RRD.Vision.exe` 启动

**无需安装 .NET 运行时 / Visual Studio / 任何依赖库**，目标机器零配置。程序数据（设置、项目、日志、缓存）自动生成在解压目录的 `Data\` 下，整体可绿色拷贝部署。

### 开发者：获取源代码

```bash
git clone https://github.com/Andydufry0/RRD-Vision.git
```

源代码在本仓库 `main` 分支中，每次版本更新同步提交到分支。

## 项目结构

```
RRD-Vision/
├── Source/
│   ├── RRD.Vision/                # 主程序（启动入口、配置、路径服务）
│   └── RRD.NodeDatas.Custom/      # 自定义算子库
├── ThirdParty/
│   └── WPF-VisionMaster/          # 开源视觉框架（MIT，源码引用）
└── RRD-Vision.sln
```

## 开发环境

- Windows 10/11 x64
- Visual Studio 2022（.NET 桌面开发工作负载）
- .NET 9 SDK

编译运行：用 VS 2022 打开 `RRD-Vision.sln`，将 `RRD.Vision` 设为启动项目，F5 运行。

## 发布打包

```bash
dotnet publish Source/RRD.Vision/RRD.Vision.csproj -c Release -r win-x64 ^
  --self-contained true -p:PublishReadyToRun=false -o dist/RRD-Vision-v1.0.0
```

发布后移除示例资产与调试符号可显著减小体积（约 565MB → 236MB，压缩后约 101MB）：

```bash
rm -rf dist/RRD-Vision-v1.0.0/Assets/* dist/RRD-Vision-v1.0.0/Data/*
find dist/RRD-Vision-v1.0.0 -name "*.pdb" -delete
```

## 添加自定义算子

在 `Source/RRD.NodeDatas.Custom/` 目录下创建新类，继承开源框架的 NodeData 基类，实现算子逻辑后重新编译即可在流程图中使用。

## 来源与归属

本项目在开源项目 **WPF-VisionMaster** 基础上开发，逐模块归属如下：

| 代码位置 | 来源 | 内容 | 协议 |
|----------|------|------|------|
| `ThirdParty/WPF-VisionMaster/Source/WPF-Control/` | WPF-VisionMaster | WPF 控件库、应用基类（`ApplicationBase`）、模块体系（设置 / 主题 / 项目 / 向导 / 消息） | MIT |
| `ThirdParty/WPF-VisionMaster/Source/VisionMaster/` | WPF-VisionMaster | 视觉框架、OpenCV 算子、流程图引擎、工程与节点模型 | MIT |
| `ThirdParty/WPF-VisionMaster/Source/NodeDatas/` | WPF-VisionMaster | ONNX 推理算子、Zoo 扩展算子 | MIT |
| `ThirdParty/WPF-VisionMaster/Source/Apps/G.App.VisionMaster.OpenCV/` | WPF-VisionMaster | 上游演示程序，本项目将其由可执行程序降级为类库被引用，主窗口 `G.App.VisionMaster.OpenCV.MainWindow` 直接实例化复用 | MIT |
| `Source/RRD.Vision/` | **本项目原创** | 启动入口（`App.xaml.cs`）、应用配置、单实例检测、部署路径服务（`RrdAppPathService`） | MIT |
| `Source/RRD.NodeDatas.Custom/` | **本项目原创** | 自定义算子库（产线专用算子在此扩展） | MIT |

- 原项目作者：**xingshuai0603**
- 原项目源码：https://github.com/xingshuai0603/WPFVisionSolution
- 上游版权声明保留于 [`ThirdParty/WPF-VisionMaster/LICENSE`](ThirdParty/WPF-VisionMaster/LICENSE)（`Copyright (c) 2025 G`），未做任何删改。
- 本项目自身代码以 [MIT License](LICENSE) 发布。

### 对上游源码的修改

仅为工程化与缺陷修复，不改变原有算法逻辑：

| 修改点 | 说明 |
|--------|------|
| 资源路径锚定 | `Assets` 由相对路径改为基于 exe 目录，杜绝工作目录依赖 |
| 图标路径本地化 | 移除硬编码外部盘符路径 |
| 字体加载 | 改为加载 Windows 系统字体，不再分发微软字体文件 |
| 设置加载日志 | 首次运行缺配置文件时不再误报 ERROR |
| 样例工程容错 | 默认工程目录不存在时安全降级 |

## 说明

- 仓库与发布包均**不包含**框架的样例资产（演示图片/视频/示例模型，约 311MB）。如需运行内置样例流程，请从
  [原项目](https://github.com/xingshuai0603/WPFVisionSolution) 获取并放置到
  `ThirdParty/WPF-VisionMaster/Source/Apps/G.App.VisionMaster.OpenCV/Assets/`。
  样例资产中含 AGPL 协议的 YOLOv5 模型，不随本项目分发。
- 界面图标字体使用 Windows 系统自带字体（Segoe MDL2 Assets / Segoe Fluent Icons），无需额外安装。
