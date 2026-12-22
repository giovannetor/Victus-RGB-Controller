# Offline packaging experiment. Never registers, installs, signs or changes Windows settings.
param(
    [Parameter(Mandatory=$true)][string]$MakeAppx,
    [string]$DesktopOutput = (Join-Path $PSScriptRoot '..\Desktop\bin\Release')
)
$ErrorActionPreference = 'Stop'
if ((Get-AuthenticodeSignature -LiteralPath $MakeAppx).Status -ne 'Valid') { throw 'Expected signed Windows SDK MakeAppx.' }
$work = Join-Path $PSScriptRoot ('bin\' + [guid]::NewGuid().ToString('N'))
$stage = Join-Path $work 'stage'
$assets = Join-Path $stage 'Assets'
$public = Join-Path $stage 'Public'
[void](New-Item -ItemType Directory -Path $assets,$public -Force)
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'AppxManifest.xml') -Destination $stage
foreach ($file in 'Victus.Desktop.exe','Victus.Hp.dll','Victus.Core.dll','Victus.Windows.dll') {
    $source = Join-Path $DesktopOutput $file
    if ([Reflection.AssemblyName]::GetAssemblyName($source).Version.ToString() -ne '0.3.2.1') { throw "Wrong version for $file" }
    Copy-Item -LiteralPath $source -Destination $stage
}
'Experimental lighting extension. No public asset API.' | Set-Content -LiteralPath (Join-Path $public 'Readme.txt')
Add-Type -AssemblyName System.Drawing
foreach ($pair in @{StoreLogo=50; Tile=150; Icon=44}.GetEnumerator()) {
    $n = $pair.Value
    $bitmap = [Drawing.Bitmap]::new($n,$n)
    $g = [Drawing.Graphics]::FromImage($bitmap)
    $pen = [Drawing.Pen]::new([Drawing.Color]::FromArgb(115,227,210), [single]($n*0.13))
    try {
        $g.SmoothingMode = 'AntiAlias'
        $g.Clear([Drawing.Color]::FromArgb(12,16,24))
        $g.DrawLines($pen, [Drawing.PointF[]]@(
            [Drawing.PointF]::new($n*.18,$n*.22)
            [Drawing.PointF]::new($n*.50,$n*.79)
            [Drawing.PointF]::new($n*.82,$n*.22)
        ))
        $bitmap.Save((Join-Path $assets ($pair.Key + '.png')), [Drawing.Imaging.ImageFormat]::Png)
    } finally { $pen.Dispose(); $g.Dispose(); $bitmap.Dispose() }
}
$package = Join-Path $work 'Victus.ControllerLab.msix'
& $MakeAppx pack /d $stage /p $package
if ($LASTEXITCODE) { throw 'MSIX validation failed' }
& $MakeAppx unpack /p $package /d (Join-Path $work 'check')
if ($LASTEXITCODE) { throw 'MSIX extraction failed' }
[xml]$xml = Get-Content -LiteralPath (Join-Path $work 'check\AppxManifest.xml') -Raw
$app = $xml.Package.Applications.Application
if ($app.Executable -ne 'Victus.Desktop.exe' -or
    $app.Extensions.Extension.Category -ne 'windows.appExtension' -or
    $app.Extensions.Extension.AppExtension.Name -ne 'com.microsoft.windows.lighting') { throw 'Lighting extension missing' }
"Validated unsigned lab package: $package"
