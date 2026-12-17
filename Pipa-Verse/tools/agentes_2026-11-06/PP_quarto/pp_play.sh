#!/bin/bash
# PP (06/11/2026): Play no editor principal + fotos do quarto. Uso: pp_play.sh <modo: cidade|quarto> <rotulo das fotos>
# cidade = fluxo antigo (Play com a ReeloCity aberta, IniciarPrologo direto); quarto = Play a partir da Abertura → Começar.
# A trava (tools/.trava_unity) tem que estar pega pelo PP antes. Save: sem_gravar.cs antes do Play.
T="/d/Pipa Verse/Pipa-Verse/tools"; D="$T/agentes_2026-11-06/PP_quarto"; cd "$T"
MODO="$1"; ROT="$2"
r() { bash rs.sh "$1" "${2:-40}" | tail -1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|"errorDetails":"[^"]\{0,300\}'; }
pp() { sed "s/@ARG@/$2/" "$D/$1" > "$D/_run_$2.cs"; bash "$D/pp_rs.sh" "_run_$2.cs" "${3:-60}" | head -c 600; echo; }
st() { bash ue.sh c/estado.cs 30 | tail -1 | grep -o '"result":"[^"]*"'; }
echo "inicio $(date +%T)"; r so_play.cs
r sem_gravar.cs
if [ "$MODO" = "quarto" ]; then pp pp_inicio_abertura.cs ligar; fi
r play_on.cs
if [ "$MODO" = "cidade" ]; then for i in $(seq 1 50); do sleep 6; s=$(st); echo "$s" | grep -q "avatar=True" && break; done
else for i in $(seq 1 30); do sleep 4; s=$(pp pp_comecar.cs estado); echo "$s" | grep -q "menu=True" && break; done; fi; echo "play: $s $(date +%T)"
r fundo_on.cs
if [ "$MODO" = "cidade" ]; then
  pp pp_fotos.cs cidade_ini
else
  pp pp_comecar.cs comecar
  for i in $(seq 1 40); do sleep 5; s=$(pp pp_comecar.cs estado); echo "$s" | grep -q "noquarto=True" && break; done; echo "quarto: $s $(date +%T)"
fi
sleep 8; r fundo_on.cs
pp pp_fotos.cs "$ROT"
sleep 150
r fundo_on.cs
if [ -n "$3" ]; then bash "$3"; fi
tasklist | grep -i "^Unity.exe" | head -1
r parar_play.cs; sleep 10; st
if [ "$MODO" = "quarto" ]; then pp pp_inicio_abertura.cs desligar; fi
echo "fim $(date +%T)"
