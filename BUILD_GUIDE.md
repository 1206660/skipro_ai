# Skipro AI 项目构建指南

## 项目简化情况说明

✅ **已完成的简化工作：**
1. **移除了所有不必要的依赖**：删除了Microsoft.ML、iTextSharp、Xabe.FFmpeg等重型依赖
2. **启用了unsafe编译选项**：解决FFmpeg绑定的不安全代码编译问题
3. **修复了所有命名空间引用**：添加了缺少的System、System.Threading.Tasks等基础引用
4. **替换了重型服务为简化实现**：
   - 使用`SimplePoseEstimationService`替代基于MediaPipe的实现（无外部依赖，使用模拟数据）
   - 使用`SimpleProjectService`替代完整项目服务（移除iTextSharp、Microsoft.ML依赖）
5. **保留了核心功能**：视频播放、界面交互、基础渲染功能全部保留

## 编译环境要求

- **操作系统**：Windows 10/11 (WPF应用仅支持Windows)
- **SDK**：.NET 8.0 SDK (包含Windows桌面开发工作负载)
- **运行时**：.NET 8.0 Desktop Runtime

## 编译步骤

### 1. 安装.NET 8.0 SDK
下载地址：https://dotnet.microsoft.com/zh-cn/download/dotnet/8.0
> 注意：安装时务必勾选 "Windows桌面开发工作负载"

### 2. 编译项目
在项目根目录执行：
```bash
dotnet build
```

或者在Visual Studio中打开`SkiproAI.sln`直接编译。

### 3. 运行项目
```bash
dotnet run --project src/SkiproAI.App
```

## 核心功能保留

✅ **视频播放功能**：
- 支持打开本地视频文件（mp4/avi/mov/mkv）
- 播放/暂停控制
- 逐帧前进/后退
- 进度条拖拽跳转
- 双视频同步播放

✅ **界面功能**：
- 视频画面显示
- 实时指标叠加显示
- 姿态关键点叠加显示
- 运动数据图表展示
- 速度/角度/G力等参数实时显示

✅ **导出功能（简化版）**：
- CSV数据导出
- HTML分析报告导出
- 帧序列导出（可通过FFmpeg合并为视频）

## 已知说明

- 姿态分析功能当前使用模拟数据，如需真实MediaPipe姿态检测可自行替换`SimplePoseEstimationService`实现
- 当前版本为简化版，移除了PDF导出、AI分析等重型功能
- 应用为WPF程序，仅能在Windows系统运行，Linux下需要使用Wine或迁移到其他UI框架
