# PP (06/11/2026): mede um processo a cada 2 s — RAM (working set, commit = bytes privados) e memória de vídeo (contador do
# Windows "GPU Process Memory": dedicada e compartilhada) — e grava uma linha por amostra.
# uso: medir_proc.ps1 -Pid <pid> -Segundos <n> -Saida <arquivo> -Rotulo <texto>
param([int]$ProcId, [int]$Segundos = 30, [string]$Saida, [string]$Rotulo = "")
$fim = (Get-Date).AddSeconds($Segundos)
while ((Get-Date) -lt $fim) {
  $p = Get-Process -Id $ProcId -ErrorAction SilentlyContinue
  if ($null -eq $p) { Add-Content $Saida "$(Get-Date -Format HH:mm:ss) $Rotulo processo saiu"; break }
  $ded = 0; $comp = 0
  try {
    $c = Get-Counter -Counter "\GPU Process Memory(pid_$($ProcId)_*)\Dedicated Usage", "\GPU Process Memory(pid_$($ProcId)_*)\Shared Usage" -ErrorAction Stop
    foreach ($s in $c.CounterSamples) { if ($s.Path -like '*dedicated usage') { $ded += $s.CookedValue } else { $comp += $s.CookedValue } }
  } catch {}
  $linha = "{0} {1} ws_MB={2:N0} commit_MB={3:N0} pico_ws_MB={4:N0} video_dedicada_MB={5:N0} video_compartilhada_MB={6:N0}" -f (Get-Date -Format HH:mm:ss), $Rotulo, ($p.WorkingSet64/1MB), ($p.PrivateMemorySize64/1MB), ($p.PeakWorkingSet64/1MB), ($ded/1MB), ($comp/1MB)
  Add-Content $Saida $linha
  Start-Sleep -Seconds 2
}
