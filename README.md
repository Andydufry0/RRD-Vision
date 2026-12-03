# RRD-Vision 工业视觉检测系统

工业视觉检测系统（WPF / .NET 9）。

## 来源

本项目基于开源项目 **WPF-VisionMaster** 开发。

- 原作者：xingshuai0603
- 源码地址：https://github.com/xingshuai0603/WPFVisionSolution
- 协议：MIT

## 下载运行

到 [Releases](https://github.com/Andydufry0/RRD-Vision/releases) 下载 `RRD-Vision-v1.0.0-win-x64.zip`，解压后双击 `RRD.Vision.exe`。已内置 .NET 运行时，无需安装环境。

## 源码编译

用 Visual Studio 2022 打开 `RRD-Vision.sln`，启动项目选 `RRD.Vision`，F5 运行。

命令行方式（根目录执行）：

```powershell
# 编译
dotnet build RRD-Vision.sln -c Release

# 发布自包含安装包（含 .NET 运行时，即 Releases 中 zip 的来源）
dotnet publish RRD.Vision -c Release -r win-x64 --self-contained true
```

## 文档

- [操作指导书](rrd-vision-operation-guide/rrd-vision-operation-guide.html)：软件使用手册，含界面布局图与八步上手动画演示，浏览器直接打开
- [算子扩展说明与 AI 改动边界](CustomOperators/README.md)：如何新增自定义算子，以及 AI/智能体改动代码的强制约束

## 目录

- `RRD.Vision/` 主程序
- `CustomOperators/` 自定义算子扩展接口：新增算子只需复制 `Nodes/` 下的模板 `.cs` 文件修改，详见 [算子扩展说明与 AI 改动边界](CustomOperators/README.md)（内含 AI/智能体的强制改动约束）
- `WPF-VisionMaster/` 开源框架源码
