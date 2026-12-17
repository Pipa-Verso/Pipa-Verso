#!/bin/bash
# T1: uma rodada no Unity com a trava (≤10 min). Uso: rodada.sh aplicar | entrar | lote | sair | reverter
# aplicar  = trava + cópia de novo/{CombateLinha,Pipa,TrechoLinha}.cs + compilar + conferir error CS
# entrar   = save conferido, sem gravar, Play, cidade, pipa consertada em memória
# lote     = vigia + lote de 6 (espera FIM ou 6 min)
# sair     = foto, parar Play, devolver save (cmp), gravar normal, ProjectSettings
# reverter = os 3 arquivos voltam à cópia do disco feita no aplicar (antes/disco_ultima), compila e confere
set -u
T="/d/Pipa Verse/Pipa-Verse/tools"; P="/d/Pipa Verse/Pipa-Verse"; D="$T/pedidos_2026-12-12b/t1_linha_fatear"; R="$D/r.sh"
SC="$P/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; S="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
res(){ "$R" "$@" | grep -o '"result":"[^"]*"'; }
compilar(){ res compilar_agora.cs 300; for i in $(seq 1 40); do sleep 5; res so_play.cs | grep -q "compilando=False" && break; done
  ls -l --time-style=+%T "$P/PipaVerse-Unity63/Library/ScriptAssemblies/Assembly-CSharp.dll"; echo "error CS no log: $(tail -c 300000 "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -a -c 'error CS')"; }
case "$1" in
 aplicar) cd "$T"; mkdir .trava_unity || exit 1; echo "t1 linha/fatear (pedidos_2026-12-12b) $(date '+%F %T') linha da mão na tela + lote ≤10 min" > .trava_unity/dono.txt
   sed -i '1{/^t1/d}' pedidos_2026-12-12b/fila_trava.txt; mkdir -p pedidos_2026-12-12b/travas/CombateLinha pedidos_2026-12-12b/travas/Pipa pedidos_2026-12-12b/travas/TrechoLinha
   res so_play.cs
   # cópia dos 3 arquivos como estão no DISCO (com o que outros possam ter mudado) e o diff deles contra o HEAD; o revert volta a ESTA cópia
   mkdir -p "$D/antes/disco_ultima"; for f in CombateLinha Pipa TrechoLinha; do cp "$SC/$f.cs" "$D/antes/disco_ultima/$f.cs"; done
   (cd "$P"; for f in CombateLinha Pipa TrechoLinha; do echo "$f: diff do disco contra o HEAD = $(git diff HEAD -- PipaVerse-Unity63/Assets/PipaVerse/Scripts/$f.cs | wc -l) linhas"; done)
   for f in CombateLinha Pipa TrechoLinha; do cp "$D/novo/$f.cs" "$SC/$f.cs"; done; compilar ;;
 entrar) cmp "$S/jogador.json" "$D/save/jogador.json" && cmp "$S/jogador.json.bak" "$D/save/jogador.json.bak" && echo SAVE_IGUAL_AO_BACKUP
   # 13/12: o jogo começa na cena Abertura (sem o objeto Jogo): sem_gravar → play_on → TelaAbertura.PercursoContinuar() → cidade
   res sem_gravar.cs; res play_on.cs; res fundo_on.cs
   for i in $(seq 1 24); do sleep 5; e=$(res t1_entrar_abertura.cs estado); echo "$e" | grep -q "menuAbertura=True\|noJogo=True" && break; done; echo "$e"
   res t1_entrar_abertura.cs
   for i in $(seq 1 30); do sleep 5; e=$(res t1_entrar_abertura.cs estado); echo "$e" | grep -q "noJogo=True" && break; done; echo "$e"
   # Continuar abre o Quarto (TelaAbertura.CenaDaEscolha): sai pela porta (t06) e espera a ReeloCity na tela de jogo
   if echo "$e" | grep -q "cena=Quarto"; then res t06_sair_quarto.cs; for i in $(seq 1 30); do sleep 5; e=$(res t1_entrar_abertura.cs estado); echo "$e" | grep -q "cena=ReeloCity.*noJogo=True" && break; done; echo "$e"; fi
   res t1_pode_empinar.cs consertar; date +%T ;;
 lote) rm -f "$D/vigia/lote.txt"; res t1_vigia.cs "400 ${2:-lote6}"; res t1_lote.cs 6; for i in $(seq 1 36); do grep -q FIM "$D/vigia/lote.txt" 2>/dev/null && break; sleep 10; done; cat "$D/vigia/lote.txt"; grep -a "# CORTE" "$D/vigia/vigia_${2:-lote6}.txt" ;;
 sair) res cap_tela.cs t1_rodada5_fim; res parar_play.cs; sleep 10; res so_play.cs; cp "$D/save/jogador.json" "$S/jogador.json"; cp "$D/save/jogador.json.bak" "$S/jogador.json.bak"
   cmp "$D/save/jogador.json" "$S/jogador.json" && cmp "$D/save/jogador.json.bak" "$S/jogador.json.bak" && echo SAVE_OK; res com_gravar.cs; cd "$P"; git status --short PipaVerse-Unity63/ProjectSettings ;;
 reverter) for f in CombateLinha Pipa TrechoLinha; do cp "$D/antes/disco_ultima/$f.cs" "$SC/$f.cs" && cmp "$D/antes/disco_ultima/$f.cs" "$SC/$f.cs" && echo "$f = cópia do disco de antes"; done; compilar ;;
 soltar) cd "$T"; rmdir pedidos_2026-12-12b/travas/CombateLinha pedidos_2026-12-12b/travas/Pipa pedidos_2026-12-12b/travas/TrechoLinha 2>/dev/null; rm -f .trava_unity/dono.txt; rmdir .trava_unity && echo "TRAVA_SOLTA $(date +%T)" ;;
esac
