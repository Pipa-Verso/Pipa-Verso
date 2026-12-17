# Desliga o estrangulamento de energia (EcoQoS) do Blender do TODAS e sobe a prioridade. Uso: powershell -File sem_throttle.ps1
Add-Type @"
using System; using System.Runtime.InteropServices;
public class PT { [StructLayout(LayoutKind.Sequential)] public struct PPTS { public uint Version; public uint ControlMask; public uint StateMask; }
  [DllImport("kernel32.dll", SetLastError=true)] public static extern bool SetProcessInformation(IntPtr h, int cls, ref PPTS info, int size); }
"@
foreach ($p in Get-Process blender -EA SilentlyContinue | Where-Object { $_.MainWindowTitle -like "*golpes_genies_TODAS*" }) {
  $s = New-Object PT+PPTS; $s.Version = 1; $s.ControlMask = 1; $s.StateMask = 0
  $ok = [PT]::SetProcessInformation($p.Handle, 4, [ref]$s, 12); $p.PriorityClass = 'AboveNormal'
  "PID $($p.Id): estrangulamento desligado=$ok, prioridade=$($p.PriorityClass)" }
