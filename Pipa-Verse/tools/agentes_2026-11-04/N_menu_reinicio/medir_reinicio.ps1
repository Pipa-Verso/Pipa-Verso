# Agente N (05/11/2026): mede a RAM do menu DEPOIS da volta da cidade com o reinício do processo (Demo/ReinicioMenu.cs).
# Igual ao medir.ps1 do agente H (menu_ram_reinicio), mas segue a troca de processo: amostra a cada 1 s o PipaVerse.exe vivo
# (PrivateMemorySize = commit privado, WorkingSet = residente), anota o PID e a fase pelos logs
# (processo 1 = $log, processo 2 = $log com "-reinicio": o ReinicioMenu alterna o -logFile).
# Uso: powershell -File medir_reinicio.ps1 -Rotulo A [-Extra "-sem-reinicio"]   (com -sem-reinicio = caminho antigo, p/ comparar)
param([string]$Rotulo = "A", [string]$Extra = "")
$ErrorActionPreference = "Stop"
$exe = "D:\Pipa Verse\PipaVerse-Web\Build\Windows\PipaVerse.exe"
$dir = "D:\Pipa Verse\Pipa-Verse\tools\agentes_2026-11-04\N_menu_reinicio\medidas"
New-Item -ItemType Directory -Force $dir | Out-Null
$log = Join-Path $dir "Player_$Rotulo.log"
$log2 = Join-Path $dir "Player_$Rotulo-reinicio.log"
Remove-Item $log, $log2 -ErrorAction SilentlyContinue
$csv = Join-Path $dir "processo_$Rotulo.csv"
$args0 = "-percurso-curto -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -qualidade 2 -logFile `"$log`" $Extra"
"t_s;pid;privada_MB;workingset_MB;fase" | Out-File $csv -Encoding utf8
$p1 = Start-Process -FilePath $exe -ArgumentList $args0 -PassThru
$t0 = Get-Date
$semProcesso = 0
while ($true) {
    Start-Sleep -Milliseconds 1000
    $t = [int]((Get-Date) - $t0).TotalSeconds
    if ($t -gt 1200) { Get-Process PipaVerse -ErrorAction SilentlyContinue | Stop-Process -Force; break }
    $ps = @(Get-Process PipaVerse -ErrorAction SilentlyContinue)
    if ($ps.Count -eq 0) { $semProcesso++; if ($semProcesso -ge 15) { break } else { continue } }   # até 15 s sem processo (troca)
    $semProcesso = 0
    foreach ($p in $ps) {
        $f = "cidade_ou_menu_1"
        if ($p.Id -ne $p1.Id) {
            $txt = if (Test-Path $log2) { Get-Content $log2 -Raw -ErrorAction SilentlyContinue } else { "" }
            $f = if ($txt -match "\[Ativacao\]") { "processo2_cidade" } elseif ($txt -match "\[MenuLeve\]") { "processo2_MENU" } else { "processo2_abrindo" }
        } else {
            $txt = if (Test-Path $log) { Get-Content $log -Raw -ErrorAction SilentlyContinue } else { "" }
            if ($txt -match "\[Reinicio\] processo novo") { $f = "processo1_fechando" }
            elseif ($txt -match "\[Ativacao\]") { $f = "processo1_cidade" } else { $f = "processo1_menu" }
        }
        "$t;$($p.Id);$([int]($p.PrivateMemorySize64/1MB));$([int]($p.WorkingSet64/1MB));$f" | Out-File $csv -Append -Encoding utf8
    }
}
"fim" | Out-File $csv -Append -Encoding utf8
Copy-Item "D:\Pipa Verse\PipaVerse-Web\Build\Windows\percurso.txt" (Join-Path $dir "percurso_$Rotulo.txt") -ErrorAction SilentlyContinue
