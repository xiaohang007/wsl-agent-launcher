$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$icons=@()
foreach ($size in 16,24,32,44,48,64,150,256) {
    $bitmap = New-Object Drawing.Bitmap($size,$size)
    $g = [Drawing.Graphics]::FromImage($bitmap)
    $g.ScaleTransform($size/64,$size/64)
    $g.SmoothingMode='AntiAlias'
    $shape=[Drawing.Drawing2D.GraphicsPath]::new()
    $shape.AddArc(2,2,24,24,180,90)
    $shape.AddArc(38,2,24,24,270,90)
    $shape.AddArc(38,38,24,24,0,90)
    $shape.AddArc(2,38,24,24,90,90)
    $shape.CloseFigure()
    $gradient=[Drawing.Drawing2D.LinearGradientBrush]::new([Drawing.Point]::new(2,2),[Drawing.Point]::new(57,60),[Drawing.Color]::FromArgb(23,135,230),[Drawing.Color]::FromArgb(91,48,204))
    $g.FillPath($gradient,$shape)
    $pen=[Drawing.Pen]::new([Drawing.Color]::White,5)
    $pen.StartCap=$pen.EndCap='Round'
    $g.DrawLines($pen,[Drawing.Point[]]@([Drawing.Point]::new(15,25),[Drawing.Point]::new(25,35),[Drawing.Point]::new(15,45)))
    $g.DrawLine($pen,33,45,48,45)
    foreach($x in 14,28,42){$g.FillRectangle([Drawing.Brushes]::Aqua,$x,12,9,4)}
    if($size -in 44,150) {
        $name=if($size -eq 44){'Small'}else{'Logo'}
        $bitmap.Save("$PSScriptRoot\package\$name.png",[Drawing.Imaging.ImageFormat]::Png)
    }else{
        $ms=[IO.MemoryStream]::new()
        $bitmap.Save($ms,[Drawing.Imaging.ImageFormat]::Png)
        $icons+=@{size=$size%256; bytes=$ms.ToArray()}
        $ms.Dispose()
    }
    $pen.Dispose(); $shape.Dispose(); $gradient.Dispose(); $g.Dispose(); $bitmap.Dispose()
}
$writer=[IO.BinaryWriter]::new([IO.File]::Create("$PSScriptRoot\package\Launcher.ico"))
try {
    $writer.Write([int16]0); $writer.Write([int16]1); $writer.Write([int16]$icons.Count)
    $offset=6+16*$icons.Count
    foreach($i in $icons){
        $writer.Write([byte[]]@($i.size,$i.size,0,0,1,0,32,0))
        $writer.Write([int]$i.bytes.Length); $writer.Write([int]$offset)
        $offset+=$i.bytes.Length
    }
    foreach($i in $icons){$writer.Write([byte[]]$i.bytes)}
} finally { $writer.Dispose() }
