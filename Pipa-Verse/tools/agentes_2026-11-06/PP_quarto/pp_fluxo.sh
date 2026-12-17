#!/bin/bash
# PP (06/11/2026): fluxo completo no editor (Play pela Abertura): Começar → quarto → porta → cidade → pausa/menu → Continuar
# (prólogo feito) → cidade → menu → Continuar com prólogo por fazer (save trocado e devolvido) → quarto. Trava pega antes.
T="/d/Pipa Verse/Pipa-Verse/tools"; D="$T/agentes_2026-11-06/PP_quarto"; cd "$T"
SV="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
r() { bash rs.sh "$1" "${2:-40}" | tail -1 | grep -o '"result":"[^"]*"'; }
pp() { sed "s/@ARG@/$2/" "$D/$1" > "$D/_run_$2.cs"; bash "$D/pp_rs.sh" "_run_$2.cs" "${3:-60}" | grep -o '"result":"[^"]*"\|"error[^}]*' | head -c 500; echo; }
esp() { for i in $(seq 1 $2); do sleep 4; s=$(pp pp_comecar.cs estado); echo "$s" | grep -q "$1" && break; done; echo "[$1] $s $(date +%T)"; }
echo "inicio $(date +%T)"; r so_play.cs; pp pp_cena.cs vazia; r sem_gravar.cs; pp pp_inicio_abertura.cs ligar; r play_on.cs
esp "menu=True" 30; r fundo_on.cs
pp pp_comecar.cs comecar; esp "noquarto=True" 40; sleep 6; pp pp_cap.cs 01_novo_jogo_quarto
pp pp_comecar.cs sair; sleep 3; pp pp_comecar.cs estado; esp "narua=True" 60; r fundo_on.cs; sleep 5; pp pp_cap.cs 02_saiu_do_quarto_calcada; pp pp_comecar.cs estado
pp pp_comecar.cs menu; esp "menu=True" 30; r fundo_on.cs; pp pp_cap.cs 03_pausa_menu_inicial
pp pp_continuar.cs x; esp "ativa=ReeloCity.*jogo=True" 60; sleep 20; r fundo_on.cs; pp pp_cap.cs 04_continuar_prologo_feito_cidade; pp pp_comecar.cs estado
pp pp_comecar.cs menu; esp "menu=True" 30; r fundo_on.cs
python "$D/save_prologo_por_fazer.py" "$SV/jogador.json"
pp pp_continuar.cs y; esp "noquarto=True" 40; sleep 5; pp pp_cap.cs 05_continuar_prologo_por_fazer_quarto
cp -p "$D/save_orig/jogador.json" "$SV/jogador.json"; cp -p "$D/save_orig/jogador.json.bak" "$SV/jogador.json.bak"
cmp "$SV/jogador.json" "$D/save_orig/jogador.json" && cmp "$SV/jogador.json.bak" "$D/save_orig/jogador.json.bak" && echo "save igual ao original"
tasklist | grep -i "^Unity.exe" | head -1
r parar_play.cs; sleep 10; pp pp_inicio_abertura.cs desligar; pp pp_cena.cs cidade 300
cmp "$SV/jogador.json" "$D/save_orig/jogador.json" && echo "save igual ao original (depois do Play)"
echo "fim $(date +%T)"
