# Amostra a memória do PipaVerse.exe da cópia (Build/Windows) a cada 5 s: commit (privada), working set e vídeo dedicado/compartilhado
# (contadores "GPU Process Memory" do Windows). Uso: powershell -File amostrar_memoria.ps1 <saida.csv>   (sai quando o jogo fecha 2 min seguidos)
param([string]$saida)
"hora;pid;commit_MB;workingset_MB;video_dedicado_MB;video_compartilhado_MB" | Out-File -Encoding utf8 $saida
$vazio = 0
while ($vazio -lt 24) {
    $ps = Get-CimInstance Win32_Process -Filter "Name='PipaVerse.exe'" | Where-Object { $_.ExecutablePath -like '*PipaVerse-Web\Build\Windows*' }
    if (-not $ps) { $vazio++; Start-Sleep 5; continue }
    $vazio = 0
    foreach ($p in $ps) {
        $pr = Get-Process -Id $p.ProcessId -ErrorAction SilentlyContinue; if (-not $pr) { continue }
        $ded = 0; $comp = 0
        try {
            $c = Get-Counter -Counter "\GPU Process Memory(pid_$($p.ProcessId)*)\Dedicated Usage", "\GPU Process Memory(pid_$($p.ProcessId)*)\Shared Usage" -ErrorAction Stop
            foreach ($s in $c.CounterSamples) { if ($s.Path -like '*dedicated*') { $ded += $s.CookedValue } else { $comp += $s.CookedValue } }
        } catch { }
        "{0};{1};{2:F0};{3:F0};{4:F0};{5:F0}" -f (Get-Date -Format 'HH:mm:ss'), $p.ProcessId, ($pr.PrivateMemorySize64 / 1MB), ($pr.WorkingSet64 / 1MB), ($ded / 1MB), ($comp / 1MB) | Out-File -Append -Encoding utf8 $saida
    }
    Start-Sleep 5
}
