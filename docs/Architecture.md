# Skipro AI Architecture

## Overview

Skipro AI采用模块化架构设计，分为四个主要层：

1. **App Layer (WPF UI)** - 表示层，负责用户界面和交互
2. **Core Layer** - 核心业务逻辑层，包含领域模型和服务定义
3. **Infrastructure Layer** - 基础设施层，提供外部依赖的实现
4. **Child Process Module** - 独立子进程，处理重量级计算和敏感操作

## Architecture Diagram

```
┌───────────────────────────────────────────────────────────┐
│                     WPF App (UI)                          │
│  Views ↔ ViewModels ↔ Commands ↔ Converters ↔ Behaviors   │
└─────────────────┬─────────────────────────────────────────┘
                  │
                  ▼
┌───────────────────────────────────────────────────────────┐
│                     Core Layer                            │
│  Models ↔ Services (Interfaces) ↔ Abstractions            │
└─────────────────┬─────────────────────────────────────────┘
                  │
                  ▼
┌───────────────────────────────────────────────────────────┐
│                 Infrastructure Layer                      │
│  Configuration ↔ Persistence ↔ HTTP ↔ Logging             │
└─────────────────┬─────────────────────────────────────────┘
                  │
                  ▼
┌───────────────────────────────────────────────────────────┐
│                Child Process Module                       │
│  Process Host ↔ IPC (Named Pipes) ↔ Isolated Services     │
└───────────────────────────────────────────────────────────┘
```

## Key Design Decisions

### 1. MVVM Pattern
- **View**: 纯XAML，无业务逻辑
- **ViewModel**: 处理视图逻辑，通过数据绑定与View交互
- **Model**: 纯数据结构，与UI无关

### 2. Dependency Injection
- 所有服务通过构造函数注入
- 支持单元测试和模块替换
- 服务生命周期在应用启动时配置

### 3. Child Process Architecture
- 独立进程运行重量级任务
- 主进程崩溃不影响子进程
- 进程间通信使用命名管道和JSON-RPC
- 支持多子进程横向扩展

### 4. Layer Separation
- Core层不依赖任何外部库
- Infrastructure层依赖Core层
- App层依赖Core和Infrastructure层
- 层之间通过接口交互，实现松耦合

## Process Communication

主进程与子进程通信流程：

1. 主进程启动子进程，传递唯一管道名称
2. 子进程启动命名管道服务器，等待连接
3. 主进程作为客户端连接到管道
4. 双方通过JSON-RPC协议进行通信
5. 支持请求/响应模式和事件通知模式
6. 连接断开时自动清理资源

## Security Considerations

- 子进程运行在低权限模式
- IPC通信使用访问控制列表限制访问
- 敏感操作在子进程中隔离执行
- 输入参数在跨进程边界时进行严格验证
