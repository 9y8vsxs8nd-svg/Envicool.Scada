# Envicool SCADA 自动更新（NetSparkle）

## 可以：服务端放 zip + appcast.xml

这是 **推荐方式**，与 Sparkle/NetSparkle 标准一致：

| 服务端文件 | 作用 |
|-----------|------|
| `appcast.xml` | 版本清单：最新版本号、下载地址、更新说明 |
| `EnvicoolScada-x.y.z-win-x64.zip` | 新版本程序包（`dotnet publish` 输出打 zip） |
| `appcast.xml.signature` | 签名校验（生产环境建议启用） |

客户端流程：

1. 启动 → 读取 `appcast.xml` → 对比本机版本
2. 有新版本 → 用户点 **【确认更新】**
3. 下载 zip → 关闭程序 → **解压并覆盖**（保留 `config/`、`data/`、`logs/`、`appsettings.json`）→ 自动重启

> Windows 上 NetSparkle **原生只认 exe/msi**，本项目已通过 `ScadaSparkleUpdater` **扩展支持 zip**。

可选：仍可使用 Inno Setup 的 `.exe`（`PackageFormat: Exe`）。

## 客户端配置

```json
"ScadaUpdate": {
  "Enabled": true,
  "AppCastUrl": "https://intranet.company.com/scada/updates/appcast.xml",
  "PublicKey": "Ed25519公钥",
  "PackageFormat": "Zip",
  "RelaunchAfterUpdate": true,
  "PreserveDirectories": [ "config", "data", "logs" ],
  "PreserveFiles": [ "appsettings.json" ]
}
```

共享目录：

```json
"AppCastUrl": "file://server/Share/ScadaUpdates/appcast.xml"
```

## 发布新版本（zip）

```powershell
# 1. 修改 Envicool.Scada.App.csproj 中的 <Version>1.0.1</Version>

# 2. 发布
dotnet publish Envicool.Scada.App\Envicool.Scada.App.csproj -c Release -o .\publish\app

# 3. 打 zip（根目录直接包含 Envicool.Scada.App.exe 与 dll）
$ver = "1.0.1"
$zip = ".\publish\EnvicoolScada-$ver-win-x64.zip"
if (Test-Path $zip) { Remove-Item $zip }
Compress-Archive -Path ".\publish\app\*" -DestinationPath $zip

# 4. 生成 appcast（需已安装 netsparkle-generate-appcast）
.\deploy\publish-update.ps1 `
  -BinaryFolder ".\publish" `
  -OutputFolder "\\server\share\ScadaUpdates" `
  -BaseUrl "https://intranet.company.com/scada/updates"
```

上传到服务器：

- `appcast.xml` + `appcast.xml.signature`
- `EnvicoolScada-1.0.1-win-x64.zip`

## zip 包结构要求

zip 解压后应能找到 `Envicool.Scada.App.exe`，例如：

```
EnvicoolScada-1.0.1-win-x64.zip
├── Envicool.Scada.App.exe
├── Envicool.Scada.App.dll
├── …（其余 publish 文件）
└── config\（可选，首次安装用；更新时客户端会保留已有 config）
```

也支持 zip 内只有一层子目录（工具会自动识别）。

## 密钥（首次）

```powershell
dotnet tool install --global NetSparkleUpdater.Tools.AppCastGenerator
netsparkle-generate-appcast --generate-keys
netsparkle-generate-appcast --export
```

公钥写入 `ScadaUpdate:PublicKey`。

## 调试

- 本地版本号 **低于** appcast 中版本
- `AppCastUrl` 指向可访问的 xml
- 查看 `logs/system-*.log`
