# Agente H (04/11/2026): roda a build Windows existente com -percurso-curto e amostra a memória do PROCESSO a cada 1 s
# (PrivateMemorySize = commit privado, WorkingSet = residente), marcando a fase pelo Player.log ([MenuLeve], Unloading).
# Uso: powershell -File medir.ps1 -Rotulo A -Extra "-memorysetup-..."
param([string]$Rotulo = "A", [string]$Extra = "")
$ErrorActionPreference = "Stop"
$exe = "D:\Pipa Verse\PipaVerse-Web\Build\Windows\PipaVerse.exe"
$dir = "D:\Pipa Verse\Pipa-Verse\tools\agentes_2026-11-04\menu_ram_reinicio\medidas"
$log = Join-Path $dir "Player_$Rotulo.log"
$csv = Join-Path $dir "processo_$Rotulo.csv"
$args0 = "-percurso-curto -memoria -log-memory-performance-stats -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -qualidade 2 -logFile `"$log`" $Extra"
"t_s;privada_MB;workingset_MB;menus;unloads;fase" | Out-File $csv -Encoding utf8
$p = Start-Process -FilePath $exe -ArgumentList $args0 -PassThru
$t0 = Get-Date
while (-not $p.HasExited) {
    Start-Sleep -Milliseconds 1000
    try { $p.Refresh() } catch { break }
    if ($p.HasExited) { break }
    $m = 0; $u = 0
    if (Test-Path $log) {
        $txt = Get-Content $log -Raw -ErrorAction SilentlyContinue
        if ($txt) { $m = ([regex]::Matches($txt, "\[MenuLeve\]")).Count; $u = ([regex]::Matches($txt, "Unloading \d+ unused Assets")).Count }
    }
    $f = if ($m -ge 2) { "menu_depois" } elseif ($u -ge 1) { "cidade" } else { "menu_1" }
    $t = [int]((Get-Date) - $t0).TotalSeconds
    "$t;$([int]($p.PrivateMemorySize64/1MB));$([int]($p.WorkingSet64/1MB));$m;$u;$f" | Out-File $csv -Append -Encoding utf8
    if ($t -gt 900) { Stop-Process -Id $p.Id -Force; break }
}
"fim" | Out-File $csv -Append -Encoding utf8
