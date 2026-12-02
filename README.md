# RRD-Vision 工业视觉检测系统

基于开源框架 WPF-VisionMaster 构建的工业视觉检测系统（WPF / .NET 9）。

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

## 开源组件声明

本项目基于以下开源项目修改和扩展：

- **原项目**：[WPF-VisionMaster](https://github.com/xingshuai0603/WPFVisionSolution)
- **原作者**：xingshuai0603
- **源代码**：https://github.com/xingshuai0603/WPFVisionSolution
- **协议**：[MIT License](ThirdParty/WPF-VisionMaster/LICENSE)
- **修改说明**：ThirdParty 目录下的框架源码按 MIT 协议引入，包含缺陷修复与工程化调整：

  | 修改点 | 说明 |
  |--------|------|
  | 资源路径锚定 | `Assets` 由相对路径改为基于 exe 目录，杜绝工作目录依赖 |
  | 图标路径本地化 | 移除硬编码外部盘符路径 |
  | 字体加载 | 改为加载 Windows 系统字体，不再分发微软字体文件 |
  | 设置加载日志 | 首次运行缺配置文件时不再误报 ERROR |
  | 样例工程容错 | 默认工程目录不存在时安全降级 |

  原版权声明保留于 `ThirdParty/WPF-VisionMaster/LICENSE`。

## 说明

- 仓库与发布包均**不包含**框架的样例资产（演示图片/视频/示例模型，约 311MB）。如需运行内置样例流程，请从
  [原项目](https://github.com/xingshuai0603/WPFVisionSolution) 获取并放置到
  `ThirdParty/WPF-VisionMaster/Source/Apps/G.App.VisionMaster.OpenCV/Assets/`。
  样例资产中含 AGPL 协议的 YOLOv5 模型，不随本项目分发。
- 界面图标字体使用 Windows 系统自带字体（Segoe MDL2 Assets / Segoe Fluent Icons），无需额外安装。
