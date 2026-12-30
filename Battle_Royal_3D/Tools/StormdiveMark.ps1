# Tracés originaux pour les textures de l'interface et l'icône Windows.
# Depuis le projet Unity, invoquer Tools/StormdiveMark.ps1.
Add-Type -AssemblyName System.Drawing
$target = Join-Path (Split-Path -Parent $PSScriptRoot) 'Assets/Sillage'
$night = [Drawing.ColorTranslator]::FromHtml('#0B1929')
$paper = [Drawing.ColorTranslator]::FromHtml('#F5F7FA')
$gold = [Drawing.ColorTranslator]::FromHtml('#FFB32C')
$ice = [Drawing.ColorTranslator]::FromHtml('#42DFCF')

function New-StormCanvas([int]$width,[int]$height) {
    $script:bitmap = [Drawing.Bitmap]::new($width*4,$height*4)
    $script:canvas = [Drawing.Graphics]::FromImage($bitmap)
    $canvas.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $canvas.ScaleTransform(4,4)
}

function Write-StormCanvas([string]$name) {
    $bitmap.Save((Join-Path $target $name),[Drawing.Imaging.ImageFormat]::Png)
    $canvas.Dispose()
    $bitmap.Dispose()
}

function Add-StormFace($color,[float[]]$coords,[float]$x=0,[float]$slant=0) {
    $pts = [Collections.Generic.List[Drawing.PointF]]::new()
    for ($i=0; $i -lt $coords.Length; $i+=2) {
        $px = $x + $coords[$i] + (50-$coords[$i+1])*$slant
        $pts.Add([Drawing.PointF]::new($px,$coords[$i+1]))
    }
    $brush = [Drawing.SolidBrush]::new($color)
    $canvas.FillPolygon($brush,$pts.ToArray())
    $brush.Dispose()
}

function Add-StormV {
    Add-StormFace $paper @(8,20,43,30,58,66,47,83)
    Add-StormFace $gold @(50,88,60,68,84,24,124,10,61,119)
    Add-StormFace $ice @(9,89,85,51,109,48,50,78)
    Add-StormFace $paper @(22,96,60,79,51,90)
}
New-StormCanvas 128 128
$frame = [Drawing.Drawing2D.GraphicsPath]::new()
$frame.AddArc(0,0,45,45,180,90)
$frame.AddArc(83,0,45,45,270,90)
$frame.AddArc(83,83,45,45,0,90)
$frame.AddArc(0,83,45,45,90,90)
$frame.CloseFigure()
$back = [Drawing.SolidBrush]::new($night)
$canvas.FillPath($back,$frame)
$back.Dispose()
$frame.Dispose()
$canvas.TranslateTransform(3,3)
$canvas.ScaleTransform(.94,.94)
Add-StormV
Write-StormCanvas 'Stormdive.png'

New-StormCanvas 128 128
Add-StormV
Write-StormCanvas 'Resources/DiveV.png'

# Lettrage STORMDIVE incliné avec ouvertures découpées dans les fûts.
function Add-StormGlyph($x,$coords,$color=$paper) {
    Add-StormFace $color $coords $x .17
}
New-StormCanvas 332 56
$canvas.TranslateTransform(2,2)
Add-StormGlyph 0 @(0,50,0,40,21,40,21,32,5,28,0,23,0,8,7,1,32,1,32,11,11,11,11,19,27,23,32,28,32,43,25,50)
Add-StormGlyph 35 @(0,1,33,1,33,11,22,11,22,50,11,50,11,11,0,11)
Add-StormGlyph 71 @(8,1,27,1,34,8,34,43,27,50,7,50,0,43,0,8,8,1,11,11,11,40,23,40,23,11,11,11)
Add-StormGlyph 109 @(0,1,28,1,35,8,35,25,29,31,37,50,25,50,18,33,11,33,11,50,0,50,0,1,11,11,11,23,24,23,24,11,11,11)
Add-StormGlyph 149 @(0,1,12,1,20,20,28,1,40,1,40,50,29,50,29,23,22,39,18,39,11,23,11,50,0,50)
Add-StormGlyph 194 @(0,1,26,1,35,10,35,41,26,50,0,50,0,1,11,11,11,40,21,40,24,37,24,14,21,11,11,11)
Add-StormGlyph 234 @(0,1,11,1,11,50,0,50)
Add-StormGlyph 248 @(0,1,12,1,19,31,26,1,38,1,25,50,13,50) $gold
Add-StormGlyph 289 @(0,1,31,1,31,11,11,11,11,20,28,20,28,30,11,30,11,40,31,40,31,50,0,50)
Write-StormCanvas 'Resources/DiveType.png'
