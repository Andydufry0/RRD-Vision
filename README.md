# RRD-Vision 工业视觉检测系统

基于开源框架 WPF-VisionMaster 构建的工业视觉检测系统（WPF / .NET 9）。

## 开源组件声明

本项目基于以下开源项目修改和扩展：

- **原项目**：[WPF-VisionMaster](https://github.com/xingshuai0603/WPFVisionSolution)
- **原作者**：xingshuai0603
- **源代码**：https://github.com/xingshuai0603/WPFVisionSolution
- **协议**：[MIT License](ThirdParty/WPF-VisionMaster/LICENSE)
- **修改说明**：ThirdParty 目录下的框架源码按 MIT 协议引入，包含少量缺陷修复（字体加载路径、图标路径本地化）。原版权声明保留于 `ThirdParty/WPF-VisionMaster/LICENSE`。

## 项目结构

```
RRD-Vision/
├── Source/
│   ├── RRD.VisionMaster/          # 主程序（业务逻辑）
│   └── RRD.NodeDatas.Custom/      # 自定义算子库
├── ThirdParty/
│   └── WPF-VisionMaster/          # 开源视觉框架（MIT，源码引用）
└── RRD-Vision.sln
```

## 环境要求

- Windows 10/11
- Visual Studio 2022（.NET 桌面开发工作负载）
- .NET 9 SDK

## 使用方法

1. 用 VS 2022 打开 `RRD-Vision.sln`
2. 右键 `RRD.VisionMaster` → 设为启动项目
3. F5 运行

## 添加自定义算子

在 `Source/RRD.NodeDatas.Custom/` 目录下创建新类，继承开源框架的 NodeData 基类，实现算子逻辑后重新编译即可在流程图中使用。

## 说明

- 框架的样例资产（演示图片/视频/示例模型，约 166MB）未包含在仓库中，需从
  [原项目](https://github.com/xingshuai0603/WPFVisionSolution) 获取并放置到
  `ThirdParty/WPF-VisionMaster/Source/Apps/G.App.VisionMaster.OpenCV/Assets/`
  方可运行内置样例项目。
- 界面图标字体使用 Windows 系统自带字体（Segoe MDL2 Assets / Segoe Fluent Icons），无需额外安装。
