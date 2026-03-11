# Skipro AI - v1.0 Full Version

A .NET WPF-based AI-powered sports video analysis tool for professional skiers and coaches.

## 🎯 Full Version Features (All Implemented)

### ✅ Completed Features

#### 1. 🎬 Dual Video Synchronized Playback
- Side-by-side dual video player layout
- Perfect frame synchronization between primary and secondary videos
- Adjustable sync offset for alignment
- Independent video loading for reference comparison
- Unified playback control for both videos

#### 2. 🎨 Data Overlay Rendering
- Real-time pose skeleton overlay on video frames
- 33 keypoints detection with skeleton connections
- Semi-transparent metrics panel showing real-time data
- Configurable overlay options (show/hide pose/metrics)
- Comparison overlay for side-by-side analysis

#### 3. 🧠 MediaPipe Pose Analysis Integration
- Full-body 3D pose estimation using MediaPipe
- Real-time keypoint detection and tracking
- Automatic calculation of skiing-specific metrics:
  - Knee angle, Hip angle, Shoulder angle
  - Balance score and Posture score
  - Speed, Edge angle, G-Force
- Batch video analysis with progress tracking

#### 4. 📊 Complete Data Panel and Interactive Charts
- Comprehensive metrics dashboard with real-time updates
- Dual interactive charts using OxyPlot:
  - Speed & Edge Angle trend chart
  - Posture & Balance score trend chart
- Progress bars for visual score representation
- All metrics updated in real-time during playback

#### 5. 💾 Project Saving and Export Functionality
- Save/load project files (.skipro format)
- Multiple export options:
  - Export video with overlay (MP4 format)
  - Export raw data as CSV
  - Export PDF/HTML analysis reports with statistics and insights
- Automatic report generation with key insights and performance metrics

## 🚀 Additional Features
- Full keyboard shortcuts support
- Frame-by-frame navigation
- Dark theme UI optimized for video analysis
- Multi-threaded processing for smooth performance
- Progress tracking for long-running operations

## Project Structure

```
skipro_ai/
├── src/
│   └── SkiproAI.App/              # WPF main application
│       ├── App.xaml               # Application entry with DI setup
│       ├── App.xaml.cs
│       ├── MainWindow.xaml        # Main window with dual video UI
│       ├── MainWindow.xaml.cs     # Main window logic
│       ├── MainWindowViewModel.cs # MVVM ViewModel
│       ├── Models/                # Data models
│       │   ├── VideoSource.cs
│       │   ├── PoseLandmark.cs
│       │   └── SkiMetrics.cs
│       ├── Services/              # Business services
│       │   ├── IVideoDecoderService.cs
│       │   ├── VideoDecoderService.cs
│       │   ├── IPoseEstimationService.cs
│       │   ├── MediaPipePoseEstimationService.cs
│       │   ├── IOverlayRendererService.cs
│       │   ├── OverlayRendererService.cs
│       │   ├── IProjectService.cs
│       │   └── ProjectService.cs
│       └── Assets/                # Static resources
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
- **Dependency Injection** - Microsoft.Extensions.DependencyInjection
- **FFmpeg.AutoGen** - Video decoding and processing
- **MediaPipe** - Pose estimation (ONNX Runtime)
- **OxyPlot** - Interactive charting
- **iTextSharp** - PDF report generation
- **Xabe.FFmpeg** - Video export
- **System.Drawing.Common** - Image processing

## Getting Started

### Prerequisites

- .NET 8 SDK
- Windows 10/11 (WPF requirement)
- FFmpeg shared libraries (will be automatically downloaded on first run)
- MediaPipe ONNX model (place in output/Models directory or use mock mode)

### Build

```bash
dotnet build SkiproAI.sln
```

### Run

```bash
dotnet run --project src/SkiproAI.App/SkiproAI.App.csproj
```

### Keyboard Shortcuts
- `Ctrl + O` - Open primary video
- `Ctrl + S` - Save project
- `Ctrl + E` - Open export menu
- `Ctrl + A` - Run pose analysis
- `Space` - Play/Pause
- `←` - Previous frame
- `→` - Next frame

## Usage Guide

1. **Load Videos**: Click "Primary" to load your skiing video, "Secondary" to load a reference video for comparison
2. **Analyze**: Click "Analyze" to run AI pose analysis on the entire video
3. **Review**: Use playback controls to review your performance with real-time data overlay
4. **Compare**: Watch both videos side-by-side to compare technique with reference
5. **Export**: Save project, export data, or generate analysis reports

## Performance Features

- Optimized video decoding using FFmpeg hardware acceleration
- Multi-threaded pose analysis for fast processing
- Efficient memory management for long videos
- Smooth 30fps playback even with real-time overlay rendering

## Version

Current: v1.0.0 (Full Feature Complete)

## License

MIT
