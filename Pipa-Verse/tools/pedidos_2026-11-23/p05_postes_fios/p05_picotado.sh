#!/bin/bash
# P05 POSTES_FIOS_PICOTADOS (26/11) — comando único da vaga. Quem chama JÁ tem a trava "P05 …" (tools/agentes_12-11/fila_trava.txt).
# Causa: fio = tubo Ø14 mm (tools/energia/cidade/gerar_rede_blender.py:278) < 1 px a partir de ~13 m → traços soltos no céu.
# 1) com o Unity FECHADO: cópia datada dos 11 Cabo_*.mat (+ .meta) em antes/picotado_<hora>/ e o shader em Assets/PipaVerse/Shaders/
# 2) p05_play_postes.sh abre o editor (compila o shader na importação), mata VBCSCompiler/AssetImportWorker, roda p05_fio_material.cs
#    (shader com erro = fecha, desfaz e para), Play por setores, p05_fotos_pic.cs: 4 postes (Vila Poste_33/27, LN 033/025), cada foto
#    _desl × _lig no MESMO Play (global _FioDesligado), perto de lado na altura da cruzeta + vista do jogador, fps 3 janelas por estado
# 3) fecha o editor, QualitySettings, save conferido. NÃO decide sozinho: o P05 abre as 16 fotos e o fps; se não passar,
#    `bash p05_picotado.sh desfazer` devolve as cópias e apaga o shader.  Ensaio a seco: SECO=1 bash p05_picotado.sh
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; U="$R/PipaVerse-Unity63/Assets/PipaVerse"; P="$T/pedidos_2026-11-23/p05_postes_fios"; M="$P/medidas"
SH="$U/Shaders/FioEspessuraMinima.shader"
fechar() { powershell -NoProfile -c "Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' } | %{ \$_.CloseMainWindow() | Out-Null; \$_.WaitForExit(120000) | Out-Null }"; }
nunity() { powershell -NoProfile -c "(Get-Process Unity -EA SilentlyContinue | Measure-Object).Count"; }
desfazer() {
  B=$(ls -d "$P"/antes/picotado_2* 2>/dev/null | tail -1); [ -z "$B" ] && { echo "sem cópia de antes"; return 1; }
  [ "$(nunity)" = "0" ] || { echo "Unity aberto: não desfaço com o editor aberto"; return 1; }
  (cd "$B/Assets" && find . -type f) | while read -r f; do cp -p "$B/Assets/$f" "$R/PipaVerse-Unity63/Assets/$f"; done
  rm -f "$SH" "$SH.meta"; n=0; t=0
  while read -r f; do t=$((t+1)); cmp -s "$B/Assets/$f" "$R/PipaVerse-Unity63/Assets/$f" && n=$((n+1)); done < <(cd "$B/Assets" && find . -type f)
  echo "desfeito: $n de $t arquivos iguais à cópia; shader $( [ -f "$SH" ] && echo FICOU || echo apagado)"; }
[ "$1" = "desfazer" ] && { desfazer; exit $?; }
# ---------- conferências (valem no ensaio)
DONO="$(cat "$T/.trava_unity/dono.txt" 2>/dev/null)"; echo "trava: ${DONO:-livre}"
case "$DONO" in P05*) ;; *) echo "a trava não é do P05"; [ -z "$SECO" ] && exit 3;; esac
[ -f "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA"; exit 3; }
[ "$(nunity)" = "0" ] || { echo "Unity aberto: o shader entra só com o editor fechado"; [ -z "$SECO" ] && exit 3; }
MATS=$(cd "$R/PipaVerse-Unity63/Assets" && find PipaVerse \( -name "Cabo_*.mat" -o -name "CF_Fio*.mat" \) | sort); NM=$(echo "$MATS" | grep -c .)
echo "materiais Cabo_* + CF_Fio*: $NM"; [ "$NM" = "15" ] || echo "ATENÇÃO: esperava 15 (11 Cabo_ + 4 CF_Fio)"
for f in "$P/correcao_picotado/FioEspessuraMinima.shader" "$T/ue/rs/p05_fio_material.cs" "$P/p05_play_postes.sh"; do [ -f "$f" ] || { echo "FALTA $f"; exit 5; }; done
(cd "$P" && PYTHONIOENCODING=utf-8 python gerar_fotos_pic.py) || exit 5
grep -q $'\r' "$T/ue/rs/p05_fotos_pic.cs" "$T/ue/rs/p05_fio_material.cs" && { echo "roteiro com \\r"; exit 5; }
CEL=$(cat "$M/iso_fotos_celulas.txt"); echo "células: $CEL"
if [ -n "$SECO" ]; then SECO=1 PRE=pic FOTOS_CS=p05_fotos_pic.cs bash "$P/p05_play_postes.sh" | tail -3; echo "SECO: ensaio terminado (não copiei nada nem abri o Unity)"; exit 0; fi
# ---------- 1) Unity fechado: cópias e shader
H=$(date +%Y%m%d_%H%M); B="$P/antes/picotado_$H"; mkdir -p "$B/Assets"
echo "$MATS" | while read -r f; do mkdir -p "$B/Assets/$(dirname "$f")"; cp -p "$R/PipaVerse-Unity63/Assets/$f" "$R/PipaVerse-Unity63/Assets/$f.meta" "$B/Assets/$(dirname "$f")/"; done
echo "cópias: $(find "$B" -type f | wc -l) arquivos em $B"
cp "$P/correcao_picotado/FioEspessuraMinima.shader" "$SH"; echo "shader em Assets/PipaVerse/Shaders ($(md5sum "$SH" | cut -c1-8))"
# ---------- 2) editor, materiais, Play, fotos e fps
cd "$T"; PRE=pic FOTOS_CS=p05_fotos_pic.cs CEL="$CEL" PRE_PLAY_CS=p05_fio_material.cs PRE_PLAY_ARG=aplicar \
  MSG="test(pedidos-23-11): P05 fios picotados — fotos desligado × ligado (Vila e Laje Nova) e fps" bash "$P/p05_play_postes.sh"; RC=$?
# ---------- 3) fecha, QualitySettings, resumo
fechar; for i in $(seq 1 24); do [ "$(nunity)" = "0" ] && break; sleep 5; done
git -C "$R" checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset
if [ "$RC" = "6" ] || [ "$RC" = "7" ]; then echo "ERRO antes do Play (rc $RC: 6 = shader/material, 7 = error CS): desfazendo só o meu"; desfazer; exit $RC; fi
echo "materiais trocados (diferentes da cópia): $(echo "$MATS" | while read -r f; do cmp -s "$B/Assets/$f" "$R/PipaVerse-Unity63/Assets/$f" || echo x; done | grep -c x) de $NM"
grep -a "fps \|foto \|fim:" "$M/pic_${CEL}_fotos_log.txt" 2>/dev/null
echo "== fim P05_PICOTADO $(date +%T) — abrir as 20 fotos pic_*_{perto,jogador}_{desl,lig}.png + pic_*_jogador_debug.png antes de decidir; não passou = bash p05_picotado.sh desfazer"
