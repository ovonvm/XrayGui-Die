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

Copy-Item (Join-Path $root 'LICENSE') (Join-Path $publish 'LICENSE') -Force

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
