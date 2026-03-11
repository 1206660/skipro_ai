# Skipro AI - MVP Version

A .NET WPF-based AI-powered sports video analysis tool.

## 🎯 MVP Version Features (1-day build)

This is the minimal viable version with core functionality:

### ✅ Implemented Features
1. **Three-zone UI Layout**
   - Upper zone: Video player with control bar
   - Lower zone: Data display panel
   - Responsive window layout

2. **Basic Video Playback**
   - Load local video files (mp4/avi/mov/mkv)
   - Play/Pause control
   - Progress bar seeking
   - Time display

3. **Frame-by-Frame Control**
   - Previous frame button (← key)
   - Next frame button (→ key)
   - Space bar for play/pause toggle
   - Frame number display

4. **Basic Data Display**
   - Real-time speed indicator
   - Angle indicator
   - G-Force indicator
   - Frame count display
   - Mock data generation for demonstration

### 🚀 Upcoming Features
- Dual video synchronized playback
- AI motion analysis algorithm
- Video data overlay
- Advanced analytics dashboard
- Data export functionality

## Project Structure

```
skipro_ai/
├── src/
│   └── SkiproAI.App/              # WPF main application
│       ├── App.xaml               # Application entry
│       ├── App.xaml.cs
│       ├── MainWindow.xaml        # Main window UI
│       ├── MainWindow.xaml.cs     # Main window logic
│       ├── MainWindowViewModel.cs # MVVM ViewModel
│       ├── Assets/                # Static resources
│       └── SkiproAI.App.csproj
├── docs/                          # Documentation
├── scripts/                       # Build scripts
├── .gitignore
├── README.md
├── LICENSE
└── SkiproAI.sln                   # Solution file
```

## Tech Stack

- **.NET 8** - Target framework
- **WPF** - UI framework
- **MVVM** - Architecture pattern (CommunityToolkit.Mvvm)
- **FFmpeg.AutoGen** - Video decoding
- **System.Drawing.Common** - Image processing

## Getting Started

### Prerequisites

- .NET 8 SDK
- Windows 10/11 (WPF requirement)
- FFmpeg shared libraries (place in output directory or system PATH)

### Build

```bash
dotnet build SkiproAI.sln
```

### Run

```bash
dotnet run --project src/SkiproAI.App/SkiproAI.App.csproj
```

### Keyboard Shortcuts
- `Ctrl + O` - Open video file
- `Space` - Play/Pause
- `←` - Previous frame
- `→` - Next frame

## Version

Current: v0.1.0-mvp (1-day rapid development version)

## License

MIT


## Project Structure

```
skipro_ai/
├── src/
│   ├── SkiproAI.App/              # WPF主应用程序
│   │   ├── App.xaml               # 应用程序入口
│   │   ├── App.xaml.cs
│   │   ├── MainWindow.xaml        # 主窗口
│   │   ├── MainWindow.xaml.cs
│   │   ├── Assets/                # 静态资源（图片、图标、样式）
│   │   │   ├── Icons/
│   │   │   ├── Images/
│   │   │   └── Styles/
│   │   ├── Views/                 # 页面/视图
│   │   ├── ViewModels/            # MVVM ViewModels
│   │   ├── Commands/              # ICommand 实现
│   │   ├── Converters/            # 值转换器
│   │   ├── Behaviors/             # 附加行为
│   │   └── Properties/
│   ├── SkiproAI.Core/             # 核心业务逻辑
│   │   ├── Models/                # 数据模型
│   │   ├── Services/              # 业务服务接口与实现
│   │   ├── Abstractions/          # 抽象接口定义
│   │   ├── Exceptions/            # 自定义异常
│   │   └── Extensions/            # 扩展方法
│   ├── SkiproAI.Infrastructure/   # 基础设施实现
│   │   ├── Configuration/         # 配置管理
│   │   ├── Persistence/           # 数据持久化
│   │   ├── Http/                  # HTTP 客户端
│   │   ├── Logging/               # 日志实现
│   │   └── Services/              # 外部服务集成
│   └── SkiproAI.ChildProcess/     # 子进程模块
│       ├── Program.cs             # 子进程入口
│       ├── ProcessHost.cs         # 进程宿主
│       ├── Ipc/                   # 进程间通信
│       └── Services/              # 子进程服务
├── tests/
│   ├── SkiproAI.Core.Tests/       # 核心逻辑单元测试
│   ├── SkiproAI.App.Tests/        # UI相关测试
│   └── SkiproAI.Infrastructure.Tests/ # 基础设施测试
├── docs/                          # 项目文档
│   ├── Architecture.md
│   ├── Development.md
│   └── API.md
├── scripts/                       # 构建、部署脚本
│   ├── build.ps1
│   ├── publish.ps1
│   └── test.ps1
├── .gitignore
├── README.md
├── LICENSE
└── SkiproAI.sln                   # 解决方案文件
```

## Tech Stack

- **.NET 8** - 目标框架
- **WPF** - UI 框架
- **MVVM** - 架构模式
- **Dependency Injection** - 依赖注入
- **Named Pipes** - 进程间通信
- **xUnit** - 单元测试

## Getting Started

### Prerequisites

- .NET 8 SDK
- Visual Studio 2022 / Rider

### Build

```bash
dotnet build SkiproAI.sln
```

### Run

```bash
dotnet run --project src/SkiproAI.App/SkiproAI.App.csproj
```

## License

MIT
