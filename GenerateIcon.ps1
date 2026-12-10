$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=$PSScriptRoot
$assets=Join-Path $root 'Assets'
[void][IO.Directory]::CreateDirectory($assets)
$sizes=@(256,128,64,48,32,24,16)
$frames=@()
foreach($n in $sizes){
 $bmp=[Drawing.Bitmap]::new($n,$n,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
 $g=[Drawing.Graphics]::FromImage($bmp)
 $g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
 $g.Clear([Drawing.Color]::Transparent)
 $g.ScaleTransform($n/256.0,$n/256.0)
 $path=[Drawing.Drawing2D.GraphicsPath]::new()
 $path.AddArc(12,12,100,100,180,90);$path.AddArc(144,12,100,100,270,90);$path.AddArc(144,144,100,100,0,90);$path.AddArc(12,144,100,100,90,90);$path.CloseFigure()
 $bg=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(32,30,39))
 $gold=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(255,222,190))
 $lav=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(203,189,231))
 $pen=[Drawing.Pen]::new([Drawing.Color]::FromArgb(117,105,143),7)
 $g.FillPath($bg,$path);$g.DrawPath($pen,$path)
 $g.FillEllipse($gold,53,50,144,144)
 $g.FillEllipse($bg,102,34,127,127)
 $star=[Drawing.PointF[]]@([Drawing.PointF]::new(182,107),[Drawing.PointF]::new(190,128),[Drawing.PointF]::new(212,136),[Drawing.PointF]::new(190,144),[Drawing.PointF]::new(182,165),[Drawing.PointF]::new(174,144),[Drawing.PointF]::new(152,136),[Drawing.PointF]::new(174,128))
 $g.FillPolygon($lav,$star)
 $ms=[IO.MemoryStream]::new();$bmp.Save($ms,[Drawing.Imaging.ImageFormat]::Png)
 $frames+=,[byte[]]$ms.ToArray()
 if($n -eq 256){$bmp.Save((Join-Path $assets 'Aura.png'),[Drawing.Imaging.ImageFormat]::Png)}
 $ms.Dispose();$g.Dispose();$bmp.Dispose();$path.Dispose();$bg.Dispose();$gold.Dispose();$lav.Dispose();$pen.Dispose()
}
$f=[IO.File]::Create((Join-Path $assets 'Aura.ico'))
$bw=[IO.BinaryWriter]::new($f)
$bw.Write([uint16]0);$bw.Write([uint16]1);$bw.Write([uint16]$sizes.Count)
$offset=6+16*$sizes.Count
for($i=0;$i -lt $sizes.Count;$i++){
 $v=if($sizes[$i] -eq 256){0}else{$sizes[$i]}
 $bw.Write([byte]$v);$bw.Write([byte]$v);$bw.Write([byte]0);$bw.Write([byte]0);$bw.Write([uint16]1);$bw.Write([uint16]32);$bw.Write([uint32]$frames[$i].Length);$bw.Write([uint32]$offset);$offset+=$frames[$i].Length
}
foreach($frame in $frames){$bw.Write([byte[]]$frame)}
$bw.Dispose()
Get-Item -LiteralPath (Join-Path $assets 'Aura.ico') | Select-Object Name,Length
