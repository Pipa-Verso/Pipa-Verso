# Vigia da máquina do Eduardo (23/11/2026). Roda sozinha, fora do Claude (tarefa agendada "PipaVerse_VigiaMaquina", no logon).
# A cada 5 s grava RAM livre, memória comprometida (commit), CPU, GPU e os 3 processos que mais usam memória.
#
# Nível 1 (RAM livre < 6 GB ou commit > 85%): cria tools\.PARAR_MEMORIA (os agentes param e não abrem Unity/Blender/Play/build)
#   e avisa na tela.
# Nível 2 (RAM livre < 3 GB ou commit > 92% ou GPU > 88 °C), em degraus, com no mínimo 60 s entre um fechamento e outro:
#   a) fecha o maior processo AUXILIAR DOS AGENTES com mais de 200 MB: python/powershell/node rodando script .py/.ps1/.js de
#      Pipa-Verse\tools (nunca bash, nunca o Claude, nunca a própria vigia);
#   b) sem auxiliar para fechar: SÓ se o dono da trava (tools\.trava_unity\dono.txt) for um agente P01..P09 do lote 23/11
#      (regex ^P0[1-9]), roda vigia_salvar_e_sair_play.cs (sai do Play / grava cópia da cena suja) e fecha pela janela;
#   c) só se, 30 s depois de (b), a memória continuar caindo e ainda crítica: fecha à força ESSE Unity (último recurso).
# NUNCA fecha: o jogo (PipaVerse.exe), o Blender (só avisa: não há como salvar o .blend daqui), o Unity sem trava (pode ser o
#   Play do Eduardo) nem o Unity com trava de OUTRA sessão (RODADA_*, BUILD_*, T*…) — nesses casos só avisa na tela.
# MODO TESTE: -Teste usa limites falsos e um log separado e não roda o Unity (para provar os degraus com processos falsos).
param([switch]$Teste)
$ErrorActionPreference = 'SilentlyContinue'
$raiz  = 'D:\Pipa Verse\Pipa-Verse\tools'
$log   = if ($Teste) { Join-Path $raiz 'vigia_maquina\teste.log' } else { Join-Path $raiz 'vigia_maquina\vigia_maquina.log' }
$parar = if ($Teste) { Join-Path $raiz '.PARAR_MEMORIA_teste' } else { Join-Path $raiz '.PARAR_MEMORIA' }
$trava = if ($Teste) { Join-Path $raiz 'vigia_maquina\dono_teste.txt' } else { Join-Path $raiz '.trava_unity\dono.txt' }
# só os agentes do lote 23/11 desta sessão (P01..P09) podem ter o Unity fechado pela vigia
$donosMeus = '^P0[1-9](\b|_|$)'
$lim1 = if ($Teste) { 1000 } else { 6 }
$lim2 = if ($Teste) { 1000 } else { 3 }
# auxiliar de agente = script .py/.ps1/.js de Pipa-Verse\tools rodando em python/powershell/node, com > 200 MB (nunca bash nem o Claude)
$alvoAux = if ($Teste) { 'falso_agente' } else { 'Pipa-Verse[\\/]+tools[\\/].+\.(py|ps1|js)' }
$minAux  = 200MB
$ok = 0; $ultimoFecho = [datetime]::MinValue; $faseUnity = $null; $livreNoFecho = 0
function L($t) { Add-Content -Path $log -Value ("{0} {1}" -f (Get-Date -Format 'dd/MM HH:mm:ss'), $t) -Encoding UTF8 }
function Avisar($t) { if (-not $Teste) { try { msg.exe * /TIME:60 "VIGIA PIPA VERSE: $t" } catch {} } }
function AuxiliaresDosAgentes {
  Get-CimInstance Win32_Process | Where-Object {
    $_.ProcessId -ne $PID -and $_.Name -match '^(python|pythonw|powershell|pwsh|node)\.exe$' -and
    $_.CommandLine -match $alvoAux -and $_.CommandLine -notmatch 'vigia_maquina' } |
  ForEach-Object { Get-Process -Id $_.ProcessId } | Where-Object { $_.PrivateMemorySize64 -gt $minAux } |
  Sort-Object PrivateMemorySize64 -Descending
}
# uma vigia só: se já houver outra rodando (gatilho de 5 em 5 min, logon, schtasks /run), esta sai na hora
if (-not $Teste) {
  $mutex = New-Object System.Threading.Mutex($false, 'Global\PipaVerse_VigiaMaquina')
  if (-not $mutex.WaitOne(0)) { exit }
}
L ("vigia iniciada{0}" -f ($(if ($Teste) {' (MODO TESTE)'} else {''})))
while ($true) {
  $o = Get-CimInstance Win32_OperatingSystem
  $livre = [math]::Round($o.FreePhysicalMemory / 1MB, 1)
  $commitPct = [math]::Round(100 * ($o.TotalVirtualMemorySize - $o.FreeVirtualMemory) / $o.TotalVirtualMemorySize)
  $cpu = [int](Get-CimInstance Win32_Processor | Measure-Object LoadPercentage -Average).Average
  $g = (& nvidia-smi --query-gpu=memory.used,temperature.gpu,utilization.gpu,power.draw --format=csv,noheader,nounits) -replace ' ', ''
  $temp = [int](($g -split ',')[1])
  $top = (Get-Process | Sort-Object PrivateMemorySize64 -Descending | Select-Object -First 3 |
          ForEach-Object { '{0}:{1:N1}' -f $_.Name, ($_.PrivateMemorySize64 / 1GB) }) -join ' '
  L ('livre={0}GB commit={1}% cpu={2}% gpu(mem,temp,uso,W)={3} top=[{4}]' -f $livre, $commitPct, $cpu, $g, $top)

  $critico = ($livre -lt $lim2 -or $commitPct -gt 92 -or $temp -gt 88)
  if ($critico -or $livre -lt $lim1 -or $commitPct -gt 85) {
    $ok = 0
    if (-not (Test-Path $parar)) {
      Set-Content $parar ("{0} livre={1}GB commit={2}%" -f (Get-Date), $livre, $commitPct) -Encoding UTF8
      L "NIVEL1 .PARAR_MEMORIA criado"; Avisar ("memória alta (livre {0} GB, commit {1}%). Agentes mandados parar." -f $livre, $commitPct)
    }
  } else {
    $ok++; $faseUnity = $null
    if ($ok -ge 24 -and (Test-Path $parar)) { Remove-Item $parar; L "normal de novo: .PARAR_MEMORIA apagado" }
  }

  if ($critico -and ((Get-Date) - $ultimoFecho).TotalSeconds -ge 60) {
    $aux = AuxiliaresDosAgentes | Select-Object -First 1
    if ($aux) {
      L ("NIVEL2a fechando auxiliar de agente {0} pid {1} ({2:N2} GB)" -f $aux.Name, $aux.Id, ($aux.PrivateMemorySize64/1GB))
      Stop-Process -Id $aux.Id -Force; $ultimoFecho = Get-Date
      Avisar ("memória crítica: fechei um processo auxiliar de agente ({0})." -f $aux.Name)
    } else {
      $unity = if ($Teste) { 'unity_falso' } else { Get-Process -Name Unity | Where-Object { $_.MainWindowTitle -match 'PipaVerse-Unity63' } | Select-Object -First 1 }
      $dono = if (Test-Path $trava) { (Get-Content $trava -Raw).Trim() } else { '' }
      $deAgenteMeu = $dono -match $donosMeus
      if ($unity -and $dono -and -not $deAgenteMeu) {
        # trava de OUTRA sessão (RODADA_*, BUILD_*, T*...) ou desconhecida: nunca fecha, só avisa
        if (-not $faseUnity) {
          L ("NIVEL2 Unity com a trava de [{0}] (não é agente P01-P09 do lote 23/11): NÃO fecho; só aviso" -f $dono); $faseUnity = Get-Date
          Avisar ("memória CRÍTICA (livre {0} GB). O Unity está com [{1}], de outra sessão: não fecho. Avise essa sessão ou feche algo." -f $livre, $dono)
        }
      } elseif ($Teste -and $deAgenteMeu) {
        if (-not $faseUnity) { L ("NIVEL2b (teste) Unity do agente [{0}]: no real salvaria cópia da cena, sairia do Play e fecharia pela janela" -f $dono); $faseUnity = Get-Date }
      } elseif ($unity -and $deAgenteMeu) {
        if (-not $faseUnity) {
          L ("NIVEL2b Unity do agente [{0}]: salvando cópia/saindo do Play e fechando pela janela" -f $dono)
          & "C:/Program Files/Git/bin/bash.exe" "$raiz/rs.sh" vigia_salvar_e_sair_play.cs 40 | Out-Null; Start-Sleep 5
          & "C:/Program Files/Git/bin/bash.exe" "$raiz/rs.sh" vigia_salvar_e_sair_play.cs 40 | ForEach-Object { L ("   unity: {0}" -f $_) }
          [void]$unity.CloseMainWindow(); $faseUnity = Get-Date; $livreNoFecho = $livre
          Avisar ("memória crítica: fechei o Unity do agente [{0}] pela janela, com cópia da cena." -f $dono)
        } elseif (((Get-Date) - $faseUnity).TotalSeconds -ge 30 -and $livre -le $livreNoFecho -and -not $unity.HasExited) {
          L ("NIVEL2c Unity do agente [{0}] não fechou e a memória segue caindo: fechando à força (último recurso)" -f $dono)
          Stop-Process -Id $unity.Id -Force; $ultimoFecho = Get-Date
        }
      } else {
        if (-not $faseUnity) { L "NIVEL2 sem auxiliar de agente e sem Unity de agente: só aviso (não fecho Play do Eduardo, jogo, Blender nem Unity de outra sessão)"; $faseUnity = Get-Date
          Avisar ("memória CRÍTICA (livre {0} GB, commit {1}%). Feche algo: não fecho seu Play, o jogo, o Blender nem o Unity de outra sessão." -f $livre, $commitPct) }
      }
    }
  }
  Start-Sleep -Seconds 5
}
