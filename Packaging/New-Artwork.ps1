Add-Type -AssemblyName System.Drawing
$bitmap = [Drawing.Bitmap]::new(1491,1080)
$g = [Drawing.Graphics]::FromImage($bitmap)
$g.SmoothingMode = 'AntiAlias'
$g.Clear([Drawing.ColorTranslator]::FromHtml('#0B1322'))
$rect=[Drawing.Rectangle]::new(0,0,1491,1080)
$base=[Drawing.Drawing2D.LinearGradientBrush]::new($rect,[Drawing.ColorTranslator]::FromHtml('#0B1322'),[Drawing.ColorTranslator]::FromHtml('#101A31'),35)
$g.FillRectangle($base,$rect); $base.Dispose()
# Original vector artwork: a luminous orbital mark with an audio waveform.
$g.TranslateTransform(1130,520)
$g.RotateTransform(-28)
foreach($i in 1..24){
 $pen=[Drawing.Pen]::new([Drawing.Color]::FromArgb(3,60,219,242),[single](50-$i*2))
 $g.DrawEllipse($pen,-285,-285,570,570);$pen.Dispose()
}
$pen=[Drawing.Pen]::new([Drawing.Color]::FromArgb(150,56,217,231),2)
$g.DrawEllipse($pen,-285,-285,570,570);$pen.Dispose()
$pen=[Drawing.Pen]::new([Drawing.Color]::FromArgb(120,149,93,239),3)
$g.DrawEllipse($pen,-370,-110,740,220);$pen.Dispose()
$pen=[Drawing.Pen]::new([Drawing.Color]::FromArgb(35,160,139,239),1)
$g.DrawEllipse($pen,-340,-340,680,680);$pen.Dispose()
$g.ResetTransform()
$random=[Random]::new(19)
foreach($i in 1..85){
 $x=$random.Next(760,1450);$y=$random.Next(90,920)
 $brush=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb($random.Next(25,85),177,222,241))
 $g.FillEllipse($brush,$x,$y,2,2);$brush.Dispose()
}
foreach($i in 0..66){
 $h=8+[Math]::Pow([Math]::Sin($i*0.23),2)*[Math]::Exp(-[Math]::Pow(($i-33)/22,2))*88
 $pen=[Drawing.Pen]::new([Drawing.Color]::FromArgb(100,([int](68+($i/66)*84)),([int](215-($i/66)*100)),239),3)
 $g.DrawLine($pen,[single](780+$i*9),[single](917-$h/2),[single](780+$i*9),[single](917+$h/2));$pen.Dispose()
}
$bitmap.Save((Join-Path $PSScriptRoot 'Artwork\orbit-background.png'),[Drawing.Imaging.ImageFormat]::Png)
$g.Dispose();$bitmap.Dispose()
