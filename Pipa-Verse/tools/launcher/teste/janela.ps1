# Fotografa SÓ a janela pedida (nada do resto da tela) e aperta um botão dela com BM_CLICK.
# Não usa teclado simulado nem muda o foco: nada vai parar na janela que o usuário estiver usando.
#   powershell -File janela.ps1 -Titulo "PipaVerso" [-Texto "Apagar também"] [-Foto saida.png] [-Botao "Desinstalar"] [-Esperar 20]
#   -Texto: só aceita a janela que tiver algum elemento com esse texto (separa a caixa de pergunta da janela principal)
param([string]$Titulo, [string]$Texto = "", [string]$Foto = "", [string]$Botao = "", [int]$Esperar = 20)
Add-Type -AssemblyName System.Drawing
Add-Type @"
using System; using System.Runtime.InteropServices;
public class Jan {
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
  public delegate bool Cb(IntPtr h, IntPtr p);
  [DllImport("user32.dll")] public static extern bool EnumWindows(Cb cb, IntPtr p);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool EnumChildWindows(IntPtr pai, Cb cb, IntPtr p);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, System.Text.StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
}
"@
function TextosFilhos($h) {
  $script:txt = @()
  [void][Jan]::EnumChildWindows($h, { param($c, $p)
    $sb = New-Object System.Text.StringBuilder 1024; [void][Jan]::GetWindowText($c, $sb, 1024); $script:txt += $sb.ToString(); return $true }, [IntPtr]::Zero)
  return $script:txt
}
function Achar {
  # janelas de topo pelo Win32 (a caixa de pergunta é uma janela própria, com o texto num filho Static)
  $script:lista = @()
  [void][Jan]::EnumWindows({ param($h, $p)
    $sb = New-Object System.Text.StringBuilder 512; [void][Jan]::GetWindowText($h, $sb, 512)
    if ([Jan]::IsWindowVisible($h) -and $sb.ToString() -like "*$Titulo*") { $script:lista += $h }
    return $true }, [IntPtr]::Zero)
  foreach ($h in $script:lista) {
    if ($Texto -eq "") { return $h }
    if ((TextosFilhos $h) | Where-Object { $_ -like "*$Texto*" }) { return $h }
  }
  return [IntPtr]::Zero
}
$h = [IntPtr]::Zero
for ($i = 0; $i -lt $Esperar * 4 -and $h -eq [IntPtr]::Zero; $i++) { $h = Achar; if ($h -eq [IntPtr]::Zero) { Start-Sleep -Milliseconds 250 } }
if ($h -eq [IntPtr]::Zero) { Write-Output "JANELA NAO ENCONTRADA: $Titulo $Texto"; exit 1 }
Start-Sleep -Milliseconds 500
if ($Foto -ne "") {
  $r = New-Object Jan+RECT; [void][Jan]::GetWindowRect($h, [ref]$r)
  $bmp = New-Object System.Drawing.Bitmap ($r.R - $r.L), ($r.B - $r.T)
  $g = [System.Drawing.Graphics]::FromImage($bmp); $dc = $g.GetHdc()
  [void][Jan]::PrintWindow($h, $dc, 2); $g.ReleaseHdc($dc); $g.Dispose()
  $bmp.Save($Foto, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
  Write-Output "foto $Foto"
}
if ($Botao -ne "") {
  # BM_CLICK direto no botão (mensagem Win32): não usa teclado nem foco
  $script:alvo = [IntPtr]::Zero
  [void][Jan]::EnumChildWindows($h, { param($c, $p)
    $sb = New-Object System.Text.StringBuilder 256; [void][Jan]::GetWindowText($c, $sb, 256)
    if (($sb.ToString() -replace "&", "") -eq $Botao) { $script:alvo = $c; return $false }
    return $true }, [IntPtr]::Zero)
  if ($script:alvo -eq [IntPtr]::Zero) { Write-Output "BOTAO NAO ENCONTRADO: $Botao"; exit 1 }
  [void][Jan]::PostMessage($script:alvo, 0x00F5, [IntPtr]::Zero, [IntPtr]::Zero)
  Write-Output "botao $Botao"
}
