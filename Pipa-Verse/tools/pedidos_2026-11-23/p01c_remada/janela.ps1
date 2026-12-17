# P01c: captura a JANELA inteira do Blender (pelo PID) com PrintWindow, sem trazer para a frente nem mexer nela.
param([int]$ProcId, [string]$Saida)
Add-Type -AssemblyName System.Drawing
Add-Type @"
using System; using System.Runtime.InteropServices;
public class W32 {
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, System.Text.StringBuilder s, int n);
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
}
"@
$p = Get-Process -Id $ProcId; $h = $p.MainWindowHandle
$r = New-Object W32+RECT; [void][W32]::GetWindowRect($h, [ref]$r)
$w = $r.R - $r.L; $hh = $r.B - $r.T
$bmp = New-Object System.Drawing.Bitmap $w, $hh; $g = [System.Drawing.Graphics]::FromImage($bmp); $dc = $g.GetHdc()
$ok = [W32]::PrintWindow($h, $dc, 2); $g.ReleaseHdc($dc); $g.Dispose()
$bmp.Save($Saida, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
$sb = New-Object System.Text.StringBuilder 512; [void][W32]::GetWindowText($h, $sb, 512)
Write-Output "janela ${w}x${hh} ok=$ok titulo=$($sb.ToString())"
