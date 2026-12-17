# 10/12/2026 — entrada FÍSICA no jogo compilado (SendInput do Windows: o mesmo caminho do teclado e do mouse de verdade).
# Números negativos com prefixo m (m40 = -40), porque o powershell -File lê "-40" como nome de parâmetro.
# Uso: powershell -File entrada.ps1 <comando> [args]
#   foco [processo]           põe a janela do processo (padrão PipaVerse; Unity para o editor) na frente
#   print <arquivo.png>       print da tela inteira
#   clique <x> <y>            clique esquerdo na posição da tela
#   tecla <VK> [ms]           aperta e solta a tecla (código virtual, ex.: 0x20 Espaço, 0x46 F) segurando ms
#   segura <VK> <ms>          idem, nome mais claro para segurar
#   mouse <dx> <dy> <passos> <msEntre>   move o mouse relativo (dy + = para BAIXO na tela, padrão do Windows)
#   toques <VK> <n> <msEntre> <dx> <dy> [k]  n toques da tecla, movendo o mouse (dx,dy) 5× por toque (só nos k primeiros, se k)
param([string]$cmd, [string]$a1, [string]$a2, [string]$a3, [string]$a4, [string]$a5, [string]$a6)
Add-Type @"
using System; using System.Runtime.InteropServices;
public class E {
  [StructLayout(LayoutKind.Sequential)] public struct MI { public int dx, dy; public uint data, flags, time; public IntPtr extra; }
  [StructLayout(LayoutKind.Sequential)] public struct KI { public ushort vk, scan; public uint flags, time; public IntPtr extra; }
  [StructLayout(LayoutKind.Explicit)] public struct U { [FieldOffset(0)] public MI mi; [FieldOffset(0)] public KI ki; }
  [StructLayout(LayoutKind.Sequential)] public struct IN { public uint type; public U u; }
  [DllImport("user32.dll")] public static extern uint SendInput(uint n, IN[] i, int sz);
  [DllImport("user32.dll")] public static extern uint MapVirtualKey(uint c, uint t);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  public static void Key(ushort vk, bool up) { var i = new IN[1]; i[0].type = 1; i[0].u.ki.vk = vk; i[0].u.ki.scan = (ushort)MapVirtualKey(vk, 0); i[0].u.ki.flags = (uint)(0x0008 | (up ? 0x0002 : 0)); SendInput(1, i, Marshal.SizeOf(typeof(IN))); }
  public static void Move(int dx, int dy) { var i = new IN[1]; i[0].type = 0; i[0].u.mi.dx = dx; i[0].u.mi.dy = dy; i[0].u.mi.flags = 0x0001; SendInput(1, i, Marshal.SizeOf(typeof(IN))); }
  public static void Btn(uint down, uint up) { var i = new IN[2]; i[0].type = 0; i[0].u.mi.flags = down; i[1].type = 0; i[1].u.mi.flags = up; SendInput(2, i, Marshal.SizeOf(typeof(IN))); }
}
"@
function N($v) { [int](($v -replace "^m", "-")) }
function Foco { $nome = if ($a1) { $a1 } else { "PipaVerse" }; $p = Get-Process $nome -ErrorAction SilentlyContinue | Select-Object -First 1; if ($p) { [E]::ShowWindow($p.MainWindowHandle, 9) | Out-Null; [E]::SetForegroundWindow($p.MainWindowHandle) | Out-Null; "foco: $($p.MainWindowTitle)" } else { "sem PipaVerse" } }
switch ($cmd) {
  "foco" { Foco }
  "print" { Add-Type -AssemblyName System.Windows.Forms, System.Drawing; $b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds; $bmp = New-Object Drawing.Bitmap $b.Width, $b.Height; $g = [Drawing.Graphics]::FromImage($bmp); $g.CopyFromScreen($b.Location, [Drawing.Point]::Empty, $b.Size); $bmp.Save($a1, [Drawing.Imaging.ImageFormat]::Png); "print $a1 ($($b.Width)x$($b.Height))" }
  "clique" { [E]::SetCursorPos([int]$a1, [int]$a2) | Out-Null; Start-Sleep -Milliseconds 80; [E]::Btn(0x0002, 0x0004); "clique $a1,$a2" }
  "direito" { $ms = [int]$a1; $i = New-Object 'E+IN[]' 1; [E]::Btn(0x0008, 0); Start-Sleep -Milliseconds $ms; [E]::Btn(0, 0x0010); "direito $ms ms" }
  { $_ -in "tecla", "segura" } { $vk = [Convert]::ToUInt16($a1, 16); $ms = if ($a2) { [int]$a2 } else { 80 }; [E]::Key($vk, $false); Start-Sleep -Milliseconds $ms; [E]::Key($vk, $true); "tecla $a1 $ms ms" }
  "mouse" { $n = [int]$a3; for ($k = 0; $k -lt $n; $k++) { [E]::Move((N $a1), (N $a2)); Start-Sleep -Milliseconds ([int]$a4) }; "mouse $a1,$a2 x$n" }
  "toques" { $vk = [Convert]::ToUInt16($a1, 16); $n = [int]$a2; for ($k = 0; $k -lt $n; $k++) { [E]::Key($vk, $false); Start-Sleep -Milliseconds 70; [E]::Key($vk, $true); for ($m = 0; $m -lt 5; $m++) { if (-not $a6 -or $k -lt [int]$a6) { [E]::Move((N $a4), (N $a5)) }; Start-Sleep -Milliseconds ([int]([int]$a3 / 5)) } }; "toques $a1 x$n" }
}
