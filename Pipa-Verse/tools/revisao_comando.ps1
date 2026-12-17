param([Parameter(Mandatory=$true)][string]$Comando)
$saida = Join-Path $PSScriptRoot 'revisao_resultado.txt'
$pedido = Join-Path $PSScriptRoot 'revisao_pedido.txt'
if (Test-Path -LiteralPath $pedido) { throw 'Há um comando pendente no Unity.' }
$anterior = if (Test-Path -LiteralPath $saida) { (Get-Item -LiteralPath $saida).LastWriteTimeUtc } else { [DateTime]::MinValue }
[IO.File]::WriteAllText($pedido, $Comando, [Text.Encoding]::ASCII)
$limite = [DateTime]::UtcNow.AddSeconds(55)
while ([DateTime]::UtcNow -lt $limite) {
    Start-Sleep -Milliseconds 250
    if ((Test-Path -LiteralPath $saida) -and (Get-Item -LiteralPath $saida).LastWriteTimeUtc -gt $anterior) {
        $resposta = [IO.File]::ReadAllText($saida)
        Write-Output $resposta
        if ($resposta.StartsWith('ERRO')) { exit 1 }
        exit 0
    }
}
throw 'Unity não respondeu em 55 segundos; o comando pode continuar pendente.'
