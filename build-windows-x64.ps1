[CmdletBinding()]
param(
    [string]$CoreBinDirectory = '',
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$project = Join-Path $root 'Xui-Die\Xui-Die.Desktop\Xui-Die.Desktop.csproj'
$testProject = Join-Path $root 'Xui-Die\ServiceLib.Tests\ServiceLib.Tests.csproj'
$publish = Join-Path $root 'dist\publish'
$stageRoot = Join-Path $root 'dist\package'
$stage = Join-Path $stageRoot 'Xui-Die-windows-64'
$zip = Join-Path $root 'dist\Xui-Die-windows-64-desktop.zip'
$hashFile = "$zip.sha256"

if ([string]::IsNullOrWhiteSpace($CoreBinDirectory)) {
    # Development builds of this workspace unpack the upstream core archive here.
    # For a clean checkout, pass -CoreBinDirectory with the extracted v2rayN core bin folder.
    $CoreBinDirectory = Join-Path $root 'Xui-Die\Xui-Die.Desktop\bin\Debug\net10.0\bin'
}
if (!(Test-Path $CoreBinDirectory)) {
    throw "Core bin directory not found: $CoreBinDirectory. Pass -CoreBinDirectory <path-to-core-bin>."
}

if (!$SkipTests) {
    dotnet test $testProject -c Debug --no-restore -v:q -p:GlobalHotKeysSkipDownload=true
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
}

foreach ($path in @($publish, $stageRoot)) {
    if (Test-Path $path) { Remove-Item $path -Recurse -Force }
}
New-Item -ItemType Directory -Force -Path $publish, $stage | Out-Null

dotnet publish $project -c Release -r win-x64 -p:SelfContained=true -p:GlobalHotKeysSkipDownload=true -o $publish
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

Copy-Item $CoreBinDirectory (Join-Path $publish 'bin') -Recurse -Force
Get-ChildItem $publish -Recurse -Filter '*.pdb' | Remove-Item -Force

@'
Xui-Die V7.25.6 — Avalonia Desktop（Windows x64）
Windows x64 自包含试构建（未签名）

启动：双击 Xui-Die.exe。运行时已包含在单文件中，不需要另装 .NET。
首次启动会生成 guiConfigs / guiLogs / guiTemps；本包不附带个人配置。
bin/ 包含上游 v2rayN-core-bin 的 Xray、sing-box、mihomo、geo/规则文件。

本包未做代码签名，Windows SmartScreen 可能提示未知发布者；请只从可信来源取得后运行。
当前版本使用 Xui-Die 品牌与绿色 X 图标。
原项目：https://github.com/2dust/v2rayN （GPL-3.0）
'@ | Set-Content (Join-Path $publish 'README.txt') -Encoding utf8

Copy-Item (Join-Path $publish '*') $stage -Recurse -Force
if (Test-Path $zip) { Remove-Item $zip -Force }
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::Open($zip, [System.IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in Get-ChildItem $stage -Recurse -File) {
        # Write portable forward-slash paths with Xui-Die-windows-64 as the archive root.
        $entryName = $file.FullName.Substring($stageRoot.Length + 1).Replace('\', '/')
        [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
            $archive, $file.FullName, $entryName,
            [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
    }
}
finally {
    $archive.Dispose()
}
$hash = Get-FileHash $zip -Algorithm SHA256
"$($hash.Hash.ToLower())  $(Split-Path $zip -Leaf)" | Set-Content $hashFile -Encoding ascii

Write-Host "Built $zip"
$hash
