#!/bin/bash
# PP: Play pela Abertura com o save de TESTE com o prólogo por fazer → Continuar → tem que abrir só o Quarto. Save devolvido e conferido.
T="/d/Pipa Verse/Pipa-Verse/tools"; D="$T/agentes_2026-11-06/PP_quarto"; cd "$T"
SV="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
r() { bash rs.sh "$1" "${2:-40}" | tail -1 | grep -o '"result":"[^"]*"'; }
pp() { sed "s/@ARG@/$2/g" "$D/$1" > "$D/_run_$2.cs"; bash "$D/pp_rs.sh" "_run_$2.cs" "${3:-60}" | grep -o '"result":"[^"]*"\|"error[^}]*' | head -c 400; echo; }
esp() { for i in $(seq 1 $2); do sleep 4; s=$(pp pp_comecar.cs estado); echo "$s" | grep -q "$1" && break; done; echo "[$1] $s $(date +%T)"; }
echo "inicio $(date +%T)"; r so_play.cs; pp pp_cena.cs vazia
python "$D/save_prologo_por_fazer.py" "$SV/jogador.json"
r sem_gravar.cs; pp pp_inicio_abertura.cs ligar; r play_on.cs
esp "menu=True" 30; r fundo_on.cs
pp pp_continuar.cs y; esp "noquarto=True" 40; sleep 6; pp pp_cap.cs 05_continuar_prologo_por_fazer_quarto; pp pp_comecar.cs estado
r parar_play.cs; sleep 8
cp -p "$D/save_orig/jogador.json" "$SV/jogador.json"; cp -p "$D/save_orig/jogador.json.bak" "$SV/jogador.json.bak"
cmp "$SV/jogador.json" "$D/save_orig/jogador.json" && cmp "$SV/jogador.json.bak" "$D/save_orig/jogador.json.bak" && echo "save igual ao original"
pp pp_inicio_abertura.cs desligar; pp pp_cena.cs cidade 400
echo "fim $(date +%T)"
