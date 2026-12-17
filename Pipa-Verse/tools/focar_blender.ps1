# Traz para a frente a janela do Blender cujo título contém o nome do .blend (padrão: varredor_genies).
param([string]$Nome = "varredor_genies")
Add-Type -Namespace W -Name Foco -MemberDefinition '[DllImport("user32.dll")] public static extern bool ShowWindow(System.IntPtr h, int c); [DllImport("user32.dll")] public static extern bool SetForegroundWindow(System.IntPtr h);'
$p = Get-Process blender | Where-Object { $_.MainWindowTitle -like "*$Nome*" } | Select-Object -First 1
if ($p) { $h = $p.MainWindowHandle; [W.Foco]::ShowWindow($h, 6) | Out-Null; Start-Sleep -Milliseconds 300; [W.Foco]::ShowWindow($h, 3) | Out-Null; [W.Foco]::SetForegroundWindow($h) | Out-Null; $p.MainWindowTitle }
