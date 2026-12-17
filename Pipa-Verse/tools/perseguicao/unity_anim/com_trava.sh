#!/bin/bash
# 12/11/2026 (agente anim-perseguicao): com_trava.sh "descrição" comando... — pega a trava do Unity (espera até 20 min, tentando a
# cada 20 s), confere play=False compilando=False, roda o comando e SEMPRE solta a trava no fim.
T="D:/Pipa Verse/Pipa-Verse/tools"; TRAVA="$T/.trava_unity"; DESC="$1"; shift
for i in $(seq 1 60); do mkdir "$TRAVA" 2>/dev/null && break; sleep 20; done
[ -d "$TRAVA" ] && [ ! -f "$TRAVA/dono.txt" ] || { echo "TRAVA OCUPADA: $(cat "$TRAVA/dono.txt" 2>/dev/null)"; exit 9; }
echo "anim-perseguicao (galope/pipa na boca/morador): $DESC $(date '+%F %T')" > "$TRAVA/dono.txt"
soltar() { rm -f "$TRAVA/dono.txt"; rmdir "$TRAVA" 2>/dev/null; echo "trava solta $(date '+%T')"; }
trap soltar EXIT
cd "$T"
E=$(bash rs.sh so_play.cs 50); echo "$E" | grep -q "play=False compilando=False" || { echo "Unity em Play/compilando ($E) — nada feito"; exit 2; }
"$@"
