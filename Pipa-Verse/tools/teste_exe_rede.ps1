# 13/10/2026 — abre o PipaVerse.exe e registra TODAS as conexões de rede do processo por 120 s (prova de que os avatares não
# dependem de internet: nenhuma conexão com a Genies). Saída: tools/ue/teste_exe_rede.txt
param([int]$segundos = 120)
$exe = Join-Path (Split-Path $PSScriptRoot) "PipaVerse-Unity63\Build\Windows\PipaVerse.exe"
$saida = Join-Path $PSScriptRoot "ue\teste_exe_rede.txt"
$p = Start-Process -FilePath $exe -PassThru
$vistas = @{}
$fim = (Get-Date).AddSeconds($segundos)
while ((Get-Date) -lt $fim -and -not $p.HasExited) {
  Get-NetTCPConnection -OwningProcess $p.Id -ErrorAction SilentlyContinue | ForEach-Object {
    $k = "TCP $($_.RemoteAddress):$($_.RemotePort) $($_.State)"
    if (-not $vistas.ContainsKey($k)) { $vistas[$k] = (Get-Date).ToString("HH:mm:ss") }
  }
  Get-NetUDPEndpoint -OwningProcess $p.Id -ErrorAction SilentlyContinue | ForEach-Object {
    $k = "UDP local $($_.LocalAddress):$($_.LocalPort)"
    if (-not $vistas.ContainsKey($k)) { $vistas[$k] = (Get-Date).ToString("HH:mm:ss") }
  }
  Start-Sleep -Milliseconds 500
}
$linhas = @("processo $($p.Id), $segundos s, saiu=$($p.HasExited)")
foreach ($k in $vistas.Keys | Sort-Object) {
  $ip = ($k -split ' ')[1] -replace ':\d+$',''
  $nome = ''
  if ($k.StartsWith('TCP') -and $ip -notmatch '^(127\.|0\.0\.0\.0|::)') { try { $nome = [System.Net.Dns]::GetHostEntry($ip).HostName } catch { $nome = '?' } }
  $linhas += "$($vistas[$k])  $k  $nome"
}
$linhas | Out-File -FilePath $saida -Encoding utf8
$linhas
