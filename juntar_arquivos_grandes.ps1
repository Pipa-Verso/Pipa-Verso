# Pipa Verse — junta os arquivos maiores que 100 MB que subiram ao GitHub em pedaços (<arquivo>.parte000, .parte001, …).
# Rode JUNTAR_ARQUIVOS_GRANDES.bat (na raiz do repositório clonado) ANTES de abrir o Unity ou o Blender.
# Para cada linha de ARQUIVOS_GRANDES_PARTES.txt (caminho <TAB> nº de pedaços <TAB> md5): junta, confere o md5 e apaga os pedaços.
$ErrorActionPreference = "Stop"
$raiz = Split-Path -Parent $MyInvocation.MyCommand.Path
$ok = 0; $erro = 0
foreach ($linha in Get-Content -LiteralPath (Join-Path $raiz "ARQUIVOS_GRANDES_PARTES.txt") -Encoding UTF8) {
    if (-not $linha.Trim()) { continue }
    $c = $linha -split "`t"; $dest = Join-Path $raiz ($c[0] -replace '/', '\'); $n = [int]$c[1]; $md5 = $c[2]
    $p0 = "{0}.parte000" -f $dest
    if (-not (Test-Path -LiteralPath $p0)) { if (Test-Path -LiteralPath $dest) { $ok++ }; continue }
    $saida = [System.IO.File]::Create($dest)
    try { for ($i = 0; $i -lt $n; $i++) { $e = [System.IO.File]::OpenRead(("{0}.parte{1:D3}" -f $dest, $i)); try { $e.CopyTo($saida) } finally { $e.Close() } } }
    finally { $saida.Close() }
    if ((Get-FileHash -LiteralPath $dest -Algorithm MD5).Hash.ToLower() -eq $md5) {
        for ($i = 0; $i -lt $n; $i++) { Remove-Item -LiteralPath ("{0}.parte{1:D3}" -f $dest, $i) }
        $ok++; Write-Host "ok   $($c[0])"
    } else { $erro++; Remove-Item -LiteralPath $dest; Write-Host "ERRO (md5 diferente, pedaços mantidos): $($c[0])" }
}
Write-Host "Juntados/prontos: $ok   Com erro: $erro"
