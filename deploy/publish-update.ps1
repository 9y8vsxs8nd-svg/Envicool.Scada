param(
    [Parameter(Mandatory = $true)]
    [string]$BinaryFolder,

    [Parameter(Mandatory = $true)]
    [string]$OutputFolder,

    [Parameter(Mandatory = $true)]
    [string]$BaseUrl,

    [string]$ChangeLogFolder = "",
    [string]$Version = "",
    [switch]$CreateZip,
    [switch]$GenerateKeys
)

$ErrorActionPreference = "Stop"

if ($GenerateKeys) {
    netsparkle-generate-appcast --generate-keys
    netsparkle-generate-appcast --export
    return
}

if (-not (Get-Command netsparkle-generate-appcast -ErrorAction SilentlyContinue)) {
    throw "请先安装: dotnet tool install --global NetSparkleUpdater.Tools.AppCastGenerator"
}

if (-not (Test-Path $BinaryFolder)) {
    throw "BinaryFolder 不存在: $BinaryFolder"
}

New-Item -ItemType Directory -Force -Path $OutputFolder | Out-Null

if ($CreateZip) {
    $appFolder = Join-Path $BinaryFolder "app"
    if (-not (Test-Path $appFolder)) {
        $appFolder = $BinaryFolder
    }

    if ([string]::IsNullOrWhiteSpace($Version)) {
        $exe = Get-ChildItem -Path $appFolder -Filter "Envicool.Scada.App.exe" -Recurse | Select-Object -First 1
        if ($exe) {
            $Version = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($exe.FullName).ProductVersion
        }
    }

    if ([string]::IsNullOrWhiteSpace($Version)) {
        $Version = (Get-Date -Format "yyyyMMdd")
    }

    $zipName = "EnvicoolScada-$Version-win-x64.zip"
    $zipPath = Join-Path $OutputFolder $zipName
    if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
    Compress-Archive -Path (Join-Path $appFolder "*") -DestinationPath $zipPath -Force
    Write-Host "ZIP created: $zipPath"
    $BinaryFolder = $OutputFolder
}

$changelogArg = ""
if ($ChangeLogFolder -and (Test-Path $ChangeLogFolder)) {
    $changelogArg = "-p `"$ChangeLogFolder`""
}

$base = $BaseUrl.TrimEnd('/')
Invoke-Expression "netsparkle-generate-appcast -b `"$BinaryFolder`" -o `"$OutputFolder`" -u `"$base`" $changelogArg"

Write-Host "Appcast 已生成到: $OutputFolder"
Write-Host "请将 appcast.xml、签名文件与安装包一并部署到 HTTP 或共享目录。"
