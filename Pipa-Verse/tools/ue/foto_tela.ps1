# Fotografa a aba Game do Unity pela tela do Windows (o ScreenCapture do Unity sai preto no Vulkan): recorte do monitor principal.
param([string]$saida, [int]$x = 478, [int]$y = 120, [int]$w = 1476, [int]$h = 725)
Add-Type -AssemblyName System.Drawing
$bmp = New-Object System.Drawing.Bitmap $w, $h
$g = [System.Drawing.Graphics]::FromImage($bmp); $g.CopyFromScreen($x, $y, 0, 0, $bmp.Size)
$bmp.Save($saida, [System.Drawing.Imaging.ImageFormat]::Png); $g.Dispose(); $bmp.Dispose()
