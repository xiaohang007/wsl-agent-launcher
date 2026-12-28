$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
foreach ($size in 44,150) {
    $bitmap = New-Object Drawing.Bitmap($size,$size)
    $g = [Drawing.Graphics]::FromImage($bitmap)
    $g.Clear([Drawing.Color]::FromArgb(20,32,55))
    $g.ScaleTransform($size/44,$size/44)
    $g.SmoothingMode = 'AntiAlias'
    $g.DrawLines([Drawing.Pen]::new([Drawing.Color]::White,3), [Drawing.Point[]]@(
        [Drawing.Point]::new(8,14),[Drawing.Point]::new(16,22),[Drawing.Point]::new(8,30)))
    foreach ($x in 21,27,33) { $g.FillRectangle([Drawing.Brushes]::Turquoise,$x,24,4,7) }
    $name = if ($size -eq 44) {'Small'} else {'Logo'}
    $bitmap.Save("$PSScriptRoot\package\$name.png",[Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose()
    $bitmap.Dispose()
}
