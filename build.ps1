param(
    [switch]$Package,
    [string]$Version = "v1.0.0"
)

$ErrorActionPreference = "Stop"
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path

Add-Type -AssemblyName System.Drawing

function New-SpeakerIcon {
    param([string]$Path, [bool]$IsMuted)

    $bmp = New-Object System.Drawing.Bitmap(64, 64)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    $bgBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 30, 35, 48))
    $g.FillEllipse($bgBrush, 2, 2, 60, 60)

    $ringColor = if ($IsMuted) { [System.Drawing.Color]::FromArgb(255, 235, 85, 85) } else { [System.Drawing.Color]::FromArgb(255, 62, 200, 130) }
    $borderPen = New-Object System.Drawing.Pen($ringColor, 3.5)
    $g.DrawEllipse($borderPen, 3, 3, 58, 58)

    $spkBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
    $g.FillRectangle($spkBrush, 14, 25, 10, 14)
    $pts = [System.Drawing.Point[]]@(
        (New-Object System.Drawing.Point(23, 25)),
        (New-Object System.Drawing.Point(35, 16)),
        (New-Object System.Drawing.Point(35, 48)),
        (New-Object System.Drawing.Point(23, 39))
    )
    $g.FillPolygon($spkBrush, $pts)

    if ($IsMuted) {
        $xPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 245, 88, 88), 4.5)
        $xPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $xPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $g.DrawLine($xPen, 40, 24, 50, 40)
        $g.DrawLine($xPen, 50, 24, 40, 40)
    } else {
        $wPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 72, 220, 145), 3.5)
        $wPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $wPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $g.DrawArc($wPen, 36, 22, 10, 20, -60, 120)
        $g.DrawArc($wPen, 40, 16, 14, 32, -60, 120)
    }

    $g.Dispose()

    $msPng = New-Object System.IO.MemoryStream
    $bmp.Save($msPng, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngBytes = $msPng.ToArray()
    $msPng.Dispose()
    $bmp.Dispose()

    $fs = [System.IO.File]::Create($Path)
    $bw = New-Object System.IO.BinaryWriter($fs)
    $bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]1)
    $bw.Write([byte]64); $bw.Write([byte]64); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32)
    $bw.Write([uint32]$pngBytes.Length); $bw.Write([uint32]22)
    $bw.Write($pngBytes)
    $bw.Close(); $fs.Close()
}

Write-Host "Generating icons..."
New-SpeakerIcon -Path (Join-Path $dir "icon_muted.ico") -IsMuted $true
New-SpeakerIcon -Path (Join-Path $dir "icon_unmuted.ico") -IsMuted $false

$csc = Get-ChildItem "C:\Windows\Microsoft.NET\Framework64\v4*\csc.exe" | Select-Object -First 1 -ExpandProperty FullName
if (-not $csc) { throw "csc.exe (.NET Framework 4.x) not found." }

Write-Host "Compiling SystemSoundsToggle.exe..."
& $csc /nologo /target:winexe /optimize+ `
    "/win32icon:$(Join-Path $dir 'icon_muted.ico')" `
    "/out:$(Join-Path $dir 'SystemSoundsToggle.exe')" `
    /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll `
    (Join-Path $dir "Program.cs") `
    (Join-Path $dir "MainForm.cs") `
    (Join-Path $dir "AudioCore.cs")

if ($LASTEXITCODE -ne 0) { throw "Compilation failed with exit code $LASTEXITCODE" }
Write-Host "Build succeeded: $(Join-Path $dir 'SystemSoundsToggle.exe')"

$distDir = Join-Path $dir "dist"
if (-not (Test-Path $distDir)) { New-Item -ItemType Directory -Path $distDir | Out-Null }
$setupExe = Join-Path $distDir "SystemSoundsToggle-Setup.exe"

Write-Host "Compiling SystemSoundsToggle-Setup.exe..."
& $csc /nologo /target:winexe /optimize+ `
    "/win32icon:$(Join-Path $dir 'icon_muted.ico')" `
    "/out:$setupExe" `
    "/resource:$(Join-Path $dir 'SystemSoundsToggle.exe'),SystemSoundsToggle.exe" `
    "/resource:$(Join-Path $dir 'icon_muted.ico'),icon_muted.ico" `
    "/resource:$(Join-Path $dir 'icon_unmuted.ico'),icon_unmuted.ico" `
    /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll `
    (Join-Path $dir "Installer.cs")

if ($LASTEXITCODE -ne 0) { throw "Setup compilation failed with exit code $LASTEXITCODE" }
Write-Host "Setup build succeeded: $setupExe"

if ($Package) {
    $zipPath = Join-Path $distDir "SystemSoundsToggle-$Version-win.zip"
    if (Test-Path $zipPath) { Remove-Item $zipPath -Force }

    $stage = Join-Path $distDir "stage"
    if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
    New-Item -ItemType Directory -Path $stage | Out-Null

    Copy-Item @(
        (Join-Path $dir "SystemSoundsToggle.exe"),
        (Join-Path $dir "icon_muted.ico"),
        (Join-Path $dir "icon_unmuted.ico"),
        (Join-Path $dir "install_shortcut.bat"),
        (Join-Path $dir "README.md"),
        (Join-Path $dir "LICENSE")
    ) -Destination $stage

    Compress-Archive -Path "$stage\*" -DestinationPath $zipPath -CompressionLevel Optimal
    Remove-Item $stage -Recurse -Force
    Write-Host "Packaged release archive: $zipPath"
}
