# Skipro AI 快速开始指南

## 🚀 快速运行

### 1. 环境要求
- Windows 10/11
- .NET 8 SDK
- Visual Studio 2022 / Rider

### 2. 编译运行
```bash
# 克隆项目
git clone https://github.com/1206660/skipro_ai.git
cd skipro_ai

# 编译
dotnet build SkiproAI.sln

# 运行
dotnet run --project src/SkiproAI.App/SkiproAI.App.csproj
```

### 3. 基础使用流程

#### 步骤1：加载视频
- 点击 **📂 Primary** 按钮加载你的滑雪视频
- 可选：点击 **📂 Secondary** 按钮加载参考视频用于对比

#### 步骤2：分析视频
- 点击 **🔍 Analyze** 按钮运行AI姿态分析
- 等待分析完成（状态栏会显示进度）

#### 步骤3：播放查看
- 点击 **▶️ Play** 按钮播放视频，查看实时数据叠加
- 使用 **◀️ Prev** / **Next ▶️** 按钮逐帧查看
- 拖动进度条快速跳转到指定位置
- 勾选/取消勾选 **Show Pose** / **Show Metrics** 控制叠加显示

#### 步骤4：导出数据
- 点击 **💾 Export** 按钮选择导出方式：
  - **Export Video with Overlay**：导出帧序列（可手动用FFmpeg合成视频）
  - **Export Data (CSV)**：导出所有指标数据为CSV文件
  - **Export Analysis Report**：导出HTML分析报告
  - **Save Project**：保存项目文件以便后续继续分析

## 📋 当前版本功能（v1.0.1）

### ✅ 已实现功能
- [x] 双视频同步播放（左右分屏）
- [x] 基础视频控制（播放/暂停/逐帧/进度条）
- [x] 姿态关键点叠加显示
- [x] 实时指标面板（速度/角度/G力/姿态得分）
- [x] 交互式趋势图表（速度/角度/得分）
- [x] 项目保存/加载
- [x] CSV/HTML/帧序列导出

### ⚡ 开发中功能
- [ ] MediaPipe真实模型推理
- [ ] 视频叠加层导出为MP4
- [ ] PDF报告生成
- [ ] 高级同步偏移调整

## 🎹 快捷键
- `Ctrl + O` - 打开主视频
- `Ctrl + S` - 保存项目
- `Ctrl + E` - 打开导出菜单
- `Ctrl + A` - 运行分析
- `Space` - 播放/暂停
- `←` - 上一帧
- `→` - 下一帧

## 💡 常见问题

### Q: 为什么没有真实的AI检测效果？
A: 当前版本使用模拟数据保证快速运行，真实MediaPipe模型集成会在下一个版本提供。

### Q: 如何导出完整的MP4视频？
A: 当前版本导出为帧序列，你可以使用FFmpeg命令合成：
```bash
ffmpeg -framerate 30 -i frame_%06d.png -c:v libx264 -pix_fmt yuv420p output.mp4
```

### Q: 支持什么视频格式？
A: 支持MP4/AVI/MOV/MKV等所有FFmpeg支持的视频格式。
