#!/bin/bash
# item 4 (29/10/2026): teste no Play com trava e protocolo do save. Dispara o mandado, mede e fotografa o cão no minimapa/mapa/mundo.
T="D:/Pipa Verse/Pipa-Verse/tools"; cd "$T" || exit 1
D="$T/agentes_29-10/item04_cachorro_mapa"; FOT="$T/historia/cap2/missao/fotos"
SV="C:/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; B="$D/save"
r() { timeout 140 bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"\|error CS[^"]*' | head -3; }
foto() { sed "s#@ARG@#$1#g" ue/rs/cap_tela.cs > ue/rs/cap_item04.cs; r cap_item04.cs 30; sleep 2; cp "$FOT/$1.png" "$D/" 2>/dev/null && echo "foto $D/$1.png"; }
[ "$JA_TRAVA" = 1 ] || for i in $(seq 1 40); do
  if mkdir "$T/.trava_unity" 2>/dev/null; then echo "item04 (29/10) Play teste cachorro no mapa" > "$T/.trava_unity/dono.txt"; break; fi
  echo "trava ocupada ($(cat "$T/.trava_unity/dono.txt" 2>/dev/null)), $i"; sleep 30
done
grep -q item04 "$T/.trava_unity/dono.txt" 2>/dev/null || { echo SEM TRAVA; exit 1; }
solta() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity"; }
for k in $(seq 1 30); do e=$(bash rs.sh so_play.cs 50); [[ "$e" == *"play=False"* && "$e" == *"compilando=False"* ]] && break; sleep 4; done; [[ "$e" == *"play=False"* && "$e" == *"compilando=False"* ]] || { echo "ja em Play/compilando"; solta; exit 1; }
mkdir -p "$B"; cp "$SV/jogador.json" "$SV/jogador.json.bak" "$B/" 2>/dev/null; ls "$B"
r sem_gravar.cs; r play_on.cs 120
for k in $(seq 1 60); do bash rs.sh so_play.cs 30 | grep -q "play=True compilando=False" && break; sleep 5; done
r fundo_on.cs; sleep 3; r continuar_sem_gravar.cs; sleep 3; r fundo_on.cs; sleep 8
r i4_medir.cs
r i4_mandado.cs
for k in $(seq 1 25); do sleep 2; m=$(r i4_medir.cs); echo "$k $m"; [[ "$m" == *"seguindo=True"* ]] && break; done
sleep 1.5; r i4_medir.cs; foto item04_depois_1_minimapa_e_rotulo
sleep 2.5; r i4_medir.cs; foto item04_depois_2_cao_andando
sed "s#@ARG@#1#g" ue/rs/i4_mapa.cs > ue/rs/i4_mapa_t.cs; r i4_mapa_t.cs; sleep 1.5; r i4_medir.cs; foto item04_depois_3_mapa_grande
sed "s#@ARG@#0#g" ue/rs/i4_mapa.cs > ue/rs/i4_mapa_t.cs; r i4_mapa_t.cs; sleep 1
# fim da perseguição: jogador encosta no cão
r i4_pegar.cs; sleep 2; r i4_medir.cs; foto item04_depois_4_fim_perseguicao
r parar_play.cs
for k in $(seq 1 30); do bash rs.sh so_play.cs 30 | grep -q "play=False" && break; sleep 3; done
cp "$B/jogador.json" "$SV/jogador.json"; [ -f "$B/jogador.json.bak" ] && cp "$B/jogador.json.bak" "$SV/jogador.json.bak"
cmp "$B/jogador.json" "$SV/jogador.json" && echo save_ok; [ -f "$B/jogador.json.bak" ] && cmp "$B/jogador.json.bak" "$SV/jogador.json.bak" && echo bak_ok
r com_gravar.cs
solta; echo FIM
