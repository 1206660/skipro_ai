# Skipro AI

A .NET WPF-based AI assistant application.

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
