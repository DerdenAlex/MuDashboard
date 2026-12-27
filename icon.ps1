Add-Type -AssemblyName System.Drawing
$bmp=[Drawing.Bitmap]::new(64,64)
$g=[Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode='AntiAlias'
$g.Clear([Drawing.Color]::FromArgb(13,23,37))
$points=foreach($pair in '2,13 22,19 32,5 42,19 62,13 52,30 43,31 54,21 41,25 32,58 23,25 10,21 21,31 12,30'.Split(' ')){
 $x,$y=$pair.Split(',')
 [Drawing.Point]::new([int]$x,[int]$y)
}
$g.FillPolygon([Drawing.Brushes]::Wheat,[Drawing.Point[]]$points)
$g.FillPolygon([Drawing.Brushes]::DarkSlateGray,[Drawing.Point[]]@([Drawing.Point]::new(32,13),[Drawing.Point]::new(37,23),[Drawing.Point]::new(32,42),[Drawing.Point]::new(27,23)))
$g.FillEllipse([Drawing.Brushes]::Cyan,29,20,6,9)
$g.Dispose()
$png=[IO.MemoryStream]::new()
$bmp.Save($png,[Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
$writer=[IO.BinaryWriter]::new([IO.File]::Create("$PSScriptRoot\dashboard.ico"))
$writer.Write([byte[]]@(0,0,1,0,1,0,64,64,0,0,1,0,32,0))
$writer.Write([int]$png.Length)
$writer.Write([int]22)
$writer.Write($png.ToArray())
$writer.Dispose()
$png.Dispose()
