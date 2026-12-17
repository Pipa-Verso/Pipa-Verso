# PP: na reabertura do editor depois da queda, responde "No" na janela "Recovering Scene Backups" (as cenas já estavam salvas)
Add-Type @"
using System; using System.Runtime.InteropServices; using System.Text;
public class W3 { public delegate bool CB(IntPtr h, IntPtr l);
[DllImport("user32.dll")] public static extern bool EnumWindows(CB cb, IntPtr l);
[DllImport("user32.dll")] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
[DllImport("user32.dll")] public static extern bool EnumChildWindows(IntPtr h, CB cb, IntPtr l);
[DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, uint m, IntPtr w, IntPtr l); }
"@
for ($k = 0; $k -lt 60; $k++) {
  $script:alvo = [IntPtr]::Zero
  [W3]::EnumWindows({ param($h, $l) $sb = New-Object Text.StringBuilder 256; [W3]::GetWindowText($h, $sb, 256) | Out-Null; if ($sb.ToString() -eq 'Recovering Scene Backups') { $script:alvo = $h }; $true }, [IntPtr]::Zero) | Out-Null
  if ($script:alvo -ne [IntPtr]::Zero) {
    [W3]::EnumChildWindows($script:alvo, { param($h, $l) $sb = New-Object Text.StringBuilder 64; [W3]::GetWindowText($h, $sb, 64) | Out-Null; if ($sb.ToString() -eq 'No') { [W3]::SendMessage($h, 0x00F5, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null }; $true }, [IntPtr]::Zero) | Out-Null
    "recuperacao: No"; exit 0 }
  Start-Sleep 5 }
"sem janela de recuperacao"
