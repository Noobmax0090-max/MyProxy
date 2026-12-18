param([string]$Out = "app.ico")
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$colA = [System.Drawing.Color]::FromArgb(125, 240, 200)
$colB = [System.Drawing.Color]::FromArgb(178, 134, 255)
$line = [System.Drawing.Color]::FromArgb(150, 12, 12, 18)
$sizes = @(16, 32, 48, 64, 256)
$pngs = @()

foreach ($s in $sizes) {
    $bmp = [System.Drawing.Bitmap]::new($s, $s)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $m = [single]($s * 0.04)
    $d = [single]($s - 2 * $m)
    $c = [System.Drawing.RectangleF]::new($m, $m, $d, $d)
    $cx = [single]($m + $d / 2)
    $cy = [single]($m + $d / 2)
    $pw = [single][Math]::Max(1.0, $s / 15.0)

    $br = [System.Drawing.Drawing2D.LinearGradientBrush]::new($c, $colA, $colB, [single]45)
    $g.FillEllipse($br, $c)
    $br.Dispose()

    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddEllipse($c)
    $g.SetClip($path)
    $pen = [System.Drawing.Pen]::new($line, $pw)

    $g.DrawLine($pen, [single]$c.Left, $cy, [single]$c.Right, $cy)
    if ($s -ge 24) {
        $off = [single]($c.Height * 0.27)
        $g.DrawLine($pen, [single]$c.Left, [single]($cy - $off), [single]$c.Right, [single]($cy - $off))
        $g.DrawLine($pen, [single]$c.Left, [single]($cy + $off), [single]$c.Right, [single]($cy + $off))
    }
    $g.DrawLine($pen, $cx, [single]$c.Top, $cx, [single]$c.Bottom)
    $mw = [single]($c.Width * 0.46)
    $g.DrawEllipse($pen, [single]($cx - $mw / 2), [single]$c.Top, $mw, [single]$c.Height)
    $g.ResetClip()
    $g.DrawEllipse($pen, $c)

    $pen.Dispose()
    $path.Dispose()
    $g.Dispose()

    $ms = [System.IO.MemoryStream]::new()
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += ,($ms.ToArray())
    $ms.Dispose()
    $bmp.Dispose()
}

# собираем .ico (внутри PNG-картинки)
$fs = [System.IO.File]::Create($Out)
$w = [System.IO.BinaryWriter]::new($fs)
$w.Write([uint16]0)
$w.Write([uint16]1)
$w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]
    $len = $pngs[$i].Length
    $wb = 0
    if ($s -lt 256) { $wb = $s }
    $w.Write([byte]$wb)
    $w.Write([byte]$wb)
    $w.Write([byte]0)
    $w.Write([byte]0)
    $w.Write([uint16]1)
    $w.Write([uint16]32)
    $w.Write([uint32]$len)
    $w.Write([uint32]$offset)
    $offset += $len
}
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $w.Write([byte[]]$pngs[$i])
}
$w.Close()
$fs.Close()
Write-Host "Icon written to $Out"
