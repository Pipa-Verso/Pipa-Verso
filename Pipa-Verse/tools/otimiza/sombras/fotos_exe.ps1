# 31/10/2026: fotos da tela durante o "-medir" do .exe, sempre nos mesmos segundos depois que a cidade carrega
# (a câmera gira em velocidade fixa, então os quadros das duas versões ficam comparáveis). Uso: fotos_exe.ps1 <prefixo>
param([string]$prefixo)
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$pasta = Split-Path -Parent $MyInvocation.MyCommand.Path
$log = Join-Path $env:USERPROFILE 'AppData\LocalLow\Pipa Verse\Pipa Verse\Player.log'
$t0 = Get-Date
while (((Get-Date) - $t0).TotalSeconds -lt 300) {
  if ((Test-Path $log) -and (Select-String -Path $log -Pattern '\[Povoar\] [0-9]+ moradores' -Quiet)) { break }
  Start-Sleep -Milliseconds 500
}
$ini = Get-Date
foreach ($s in 20, 35, 50, 65, 80) {
  while (((Get-Date) - $ini).TotalSeconds -lt $s) { Start-Sleep -Milliseconds 100 }
  $b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
  $bmp = New-Object System.Drawing.Bitmap $b.Width, $b.Height
  $g = [System.Drawing.Graphics]::FromImage($bmp); $g.CopyFromScreen($b.Location, [System.Drawing.Point]::Empty, $b.Size)
  $bmp.Save((Join-Path $pasta ("{0}_{1:D2}s.png" -f $prefixo, $s)), [System.Drawing.Imaging.ImageFormat]::Png); $g.Dispose(); $bmp.Dispose()
}
