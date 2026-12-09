param(
    [string]$Version = "1.0.0"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot

& (Join-Path $root "build.cmd")
if ($LASTEXITCODE -ne 0) { throw "构建失败" }

$exe = Join-Path $root "swf2exe_rebuild.exe"
$kernels = Join-Path $root "kernels"
if (-not (Test-Path $exe)) { throw "找不到 $exe" }
foreach ($name in @("flash-11.4-sa.exe", "flash-32.0-sa.exe")) {
    if (-not (Test-Path (Join-Path $kernels $name))) { throw "缺少内核 $name" }
}

$name = "swf2exe_rebuild-$Version-win64"
$dist = Join-Path $root "dist"
$stage = Join-Path $dist $name
$zip = Join-Path $dist "$name.zip"

if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Path $stage -Force | Out-Null

Copy-Item $exe $stage
Copy-Item $kernels (Join-Path $stage "kernels") -Recurse
foreach ($doc in @("README.md", "README.zh-CN.md", "README.zh-TW.md", "THIRD-PARTY.md")) {
    Copy-Item (Join-Path $root $doc) $stage
}

if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip -CompressionLevel Optimal

$hash = (Get-FileHash $zip -Algorithm SHA256).Hash
Set-Content -Path "$zip.sha256" -Value "$hash  $name.zip" -Encoding ASCII

$size = [math]::Round((Get-Item $zip).Length / 1MB, 2)
Write-Host "已生成 $zip（${size} MB）"
Write-Host "SHA-256 $hash"
