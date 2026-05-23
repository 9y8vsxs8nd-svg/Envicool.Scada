# Envicool.Scada

简易 WPF SCADA 客户端：Modbus TCP / Modbus RTU 采集、本地工程配置、HTTP API 上传。

## 技术栈

- WPF + Prism + HandyControl
- HslCommunication（Modbus）
- SqlSugar + SQLite
- Serilog + Microsoft.Extensions.Logging

## 工程配置

机台业务配置：`Envicool.Scada.App/config/scada.project.json`（设备、点位、HTTP 上传）。

程序级配置：`Envicool.Scada.App/appsettings.json`（数据库连接串、日志等）。

## 运行

1. 用 Visual Studio 打开 `Envicool.Scada.sln`
2. 将启动项目设为 `Envicool.Scada.App`
3. 还原 NuGet 包并运行

## 架构说明

- [docs/架构模块说明.md](docs/架构模块说明.md) — 按运行流程逐模块说明
- [docs/系统运行逻辑说明-V1.0.1.md](docs/系统运行逻辑说明-V1.0.1.md) — 启动、采集、MES、存储、自动更新
