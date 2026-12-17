# PP (06/11/2026): copia a build da cópia (com o Quarto) para D:\Pipa Verse\PP_medir\<rotulo>, roda com -teste-quarto (Começar sozinho,
# sem gravar o save) e mede o processo a cada 2 s (RAM working set, commit, memória de vídeo dedicada/compartilhada).
# uso: medir_build_depois.ps1 -Rotulo depois_alta [-Extra "-pc-fraco"]
param([string]$Rotulo = "depois_alta", [string]$Extra = "-qualidade 2")
$orig = 'D:\Pipa Verse\PipaVerse-Web\Build\Windows'; $dest = "D:\Pipa Verse\PP_medir\$Rotulo"
$med = 'D:\Pipa Verse\Pipa-Verse\tools\agentes_2026-11-06\PP_quarto\medidas'
$save = 'C:\Users\Usuário\AppData\LocalLow\Pipa Verse\Pipa Verse\save\jogador.json'
$h0 = (Get-FileHash $save -Algorithm MD5).Hash
robocopy $orig $dest /E /XD PipaVerse_BackUpThisFolder_ButDontShipItWithYourGame "Pipa Verse_BurstDebugInformation_DoNotShip" conferir /XF desempenho.txt memoria_*.txt teste_quarto.txt percurso*.txt /NFL /NDL /NP /MT:8 | Out-Null
Remove-Item "$dest\desempenho.txt", "$dest\teste_quarto.txt", "$dest\memoria_*.txt" -ErrorAction SilentlyContinue
$args2 = "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -teste-quarto $Extra -logFile `"$med\${Rotulo}_Player.log`""
$p = Start-Process -FilePath "$dest\PipaVerse.exe" -ArgumentList $args2 -WorkingDirectory $dest -PassThru
"pid $($p.Id) $(Get-Date -Format HH:mm:ss)"
$saida = "$med\${Rotulo}_proc.txt"; Remove-Item $saida -ErrorAction SilentlyContinue
& 'D:\Pipa Verse\Pipa-Verse\tools\agentes_2026-11-06\PP_quarto\medir_proc.ps1' -ProcId $p.Id -Segundos 420 -Saida $saida -Rotulo $Rotulo
# a volta ao menu reinicia o processo (processo novo com -direto-menu): espera ele registrar e fechar
Start-Sleep 25
Get-Process PipaVerse -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$dest*" } | Stop-Process -Force -ErrorAction SilentlyContinue
Copy-Item "$dest\teste_quarto.txt" "$med\${Rotulo}_teste_quarto.txt" -ErrorAction SilentlyContinue
Copy-Item "$dest\desempenho.txt" "$med\${Rotulo}_desempenho.txt" -ErrorAction SilentlyContinue
Copy-Item "$dest\memoria_resumo.txt" "$med\${Rotulo}_memoria_resumo.txt" -ErrorAction SilentlyContinue
$h1 = (Get-FileHash $save -Algorithm MD5).Hash
"save antes $h0 depois $h1 igual=$($h0 -eq $h1)"
