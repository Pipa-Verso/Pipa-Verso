#!/bin/bash
# 25/11/2026 (P04_V3, ordem do coordenador). Uso: bash rodada3.sh   (quem chama pega .trava_unity + .trava_codigo; editor aberto, fora do Play)
# Retomada: cada passo deixa medidas/feito/<passo>; rodar de novo pula o que já tem marca.
#  1) reverter (fora do Play): reverter.py devolve PesNoChaoNpc.cs e AssentoNpc.cs à cópia de 00:42 (patches 2 e 4 saem), compila e confere 0 "error CS".
#     Ficam: T-pose (05abbbe7a), patch 3 (deslizar) e patch 5 (Tocar com grafo destruído). md5 esperados: PesNoChaoNpc c1ba7873…, AssentoNpc 33938966….
#  2) campao v3: Biomecanica em todos os quadros (tornozelo: 0 fora por ajuste nosso; o que sobrar é da pose original), banco não pior que 303 vért.
#  3) praca v3 (praça da pista: bancos, cadeira, moradores 11/01/Malandro, NPC rosa e cachorro)  4) vila v3  5) laje v3
set -u
W="D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs"; M="$W/medidas"; F="$M/feito"; T="D:/Pipa Verse/Pipa-Verse/tools"
mkdir -p "$F"; cd "$W"
log() { echo "$(date +%H:%M:%S) [v3] $*" | tee -a "$M/rodada2.log"; }
if [ ! -e "$F/v3_reverter" ]; then
  ( cd "$T" && timeout 60 bash rs.sh p04_ping.cs 20 ) | grep -q "play=False" || { log "editor em Play ou sem resposta: não reverto"; exit 2; }
  PYTHONIOENCODING=utf-8 python -I reverter/reverter.py > "$M/reverter.out" 2>&1; rc=$?; cat "$M/reverter.out" >> "$M/rodada2.log"
  [ $rc -eq 0 ] || { log "FALHA NO REVERTER"; exit 4; }
  ( cd "$T" && timeout 120 bash rs.sh p04_compilar_tudo.cs 90 >/dev/null 2>&1 ); t0=$(date +%s); D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
  until [ "$(stat -c %Y "$D/Library/ScriptAssemblies/Assembly-CSharp.dll")" -gt "$t0" ] || tail -300 "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -q "error CS"; do sleep 10; done
  if tail -300 "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -q "error CS"; then log "ERRO DE COMPILAÇÃO depois do reverter"; exit 5; fi
  log "reverter: compilou 0 erros"; date +%H:%M:%S > "$F/v3_reverter"
  ( cd "D:/Pipa Verse/Pipa-Verse" && git add -- "tools/pedidos_2026-11-23/p04_npcs/medidas" "tools/pedidos_2026-11-23/p04_npcs/reverter" && \
    git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -q -m "revert(p04): patches 2 e 4 (pé no chão e assento) saem — PesNoChaoNpc e AssentoNpc voltam à cópia de 00:42

Ficam T-pose (05abbbe7a), patch 3 e patch 5. Os dois arquivos voltam ao estado de trabalho de 00:21 (não commitado antes desta rodada).

Task: production/pedidos-2026-11-23/p04_npcs (P04)

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- "tools/pedidos_2026-11-23/p04_npcs/medidas" "tools/pedidos_2026-11-23/p04_npcs/reverter" )
fi
passo() {   # $1 setor  $2 fase
  [ -e "$F/${1}_${2}_fotos" ] && { log "$1 $2 já medido (retomada)"; return 0; }
  bash rodada2.sh "$1" "$2" || { log "setor $1 $2 parou (código $?)"; exit 3; }
}
passo campao v3                      # estado revertido (sem patches 2 e 4)
if [ "${APLICAR6:-0}" = 1 ] && [ ! -e "$F/v3_patch6" ]; then   # depois do Campão revertido, medido contra ele   # só com ordem do coordenador: cadência pela velocidade natural na escala 1 + deslocamento real + pé travado no levantar
  PYTHONIOENCODING=utf-8 python -I patch6/aplicar6.py > "$M/aplicar6.out" 2>&1; rc=$?; cat "$M/aplicar6.out" >> "$M/rodada2.log"; [ $rc -eq 0 ] || { log "FALHA NO PATCH 6"; exit 4; }
  ( cd "$T" && timeout 120 bash rs.sh p04_compilar_tudo.cs 90 >/dev/null 2>&1 ); t0=$(date +%s); D="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63"
  until [ "$(stat -c %Y "$D/Library/ScriptAssemblies/Assembly-CSharp.dll")" -gt "$t0" ] || tail -300 "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -q "error CS"; do sleep 10; done
  if tail -300 "$LOCALAPPDATA/Unity/Editor/Editor.log" | grep -q "error CS"; then log "ERRO DE COMPILAÇÃO no patch 6"; exit 5; fi
  log "patch 6: compilou 0 erros"; date +%H:%M:%S > "$F/v3_patch6"
fi
[ "${APLICAR6:-0}" = 1 ] && passo campao v3p6   # o mesmo Campão com o patch 6
for s in praca vila laje; do passo $s v3; done
log "V3 completa"
