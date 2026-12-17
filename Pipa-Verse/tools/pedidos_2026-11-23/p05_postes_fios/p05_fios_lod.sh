#!/bin/bash
# P05 POSTES_FIOS_LOD (26/11) — comando único da vaga. Quem chama JÁ tem a trava "P05 …" (tools/agentes_12-11/fila_trava.txt).
# Por ordem do coordenador (shader de espessura mínima reprovado pelo fps, Poste_33 20,2 → 17,2): cabo mais grosso por LOD de MALHA em faixas: 25–50 m 4 cm, 50–100 m 8 cm, 100–200 m 15 cm, some além de 200 m.
# 1) Unity FECHADO: copia correcao_lod/FiosLod.cs → Assets/PipaVerse/Scripts/FiosLod.cs (arquivo novo; nada de cena, nada de material)
# 2) p05_play_postes.sh: abre o editor, para em error CS (rc 7 → desfaz), mata VBCSCompiler/AssetImportWorker, Play por setores,
#    p05_fotos_lod.cs: 4 postes (foco = ponta real, medidas/focos_fotos.json), perto de lado + vista do jogador em 2212×1004,
#    cada foto _desl (FiosLod.Ligar(false) = malha de hoje) × _lig, fps: 6 janelas por estado em todos os postes; o log conta os cabos desenhados por faixa (fino, 4, 8, 15 cm) com a chave desligada e ligada
# 3) fecha, QualitySettings, save conferido. O P05 abre as fotos e o fps antes de decidir; não passou = `bash p05_fios_lod.sh desfazer`.
# Ensaio a seco: SECO=1 bash p05_fios_lod.sh
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; U="$R/PipaVerse-Unity63/Assets/PipaVerse"; P="$T/pedidos_2026-11-23/p05_postes_fios"; M="$P/medidas"
CS="$U/Scripts/FiosLod.cs"
fechar() { powershell -NoProfile -c "Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' } | %{ \$_.CloseMainWindow() | Out-Null; \$_.WaitForExit(120000) | Out-Null }"; }
nunity() { powershell -NoProfile -c "(Get-Process Unity -EA SilentlyContinue | Measure-Object).Count"; }
desfazer() {
  [ "$(nunity)" = "0" ] || { echo "Unity aberto: não desfaço com o editor aberto"; return 1; }
  rm -f "$CS" "$CS.meta"; echo "desfeito: FiosLod.cs $( [ -f "$CS" ] && echo FICOU || echo apagado) | git status do arquivo: $(git -C "$R" status --porcelain -- "PipaVerse-Unity63/Assets/PipaVerse/Scripts/FiosLod.cs" | wc -l) linha(s)"; }
[ "$1" = "desfazer" ] && { desfazer; exit $?; }
# ---------- conferências (valem no ensaio)
DONO="$(cat "$T/.trava_unity/dono.txt" 2>/dev/null)"; echo "trava: ${DONO:-livre}"
case "$DONO" in P05*) ;; *) echo "a trava não é do P05"; [ -z "$SECO" ] && exit 3;; esac
[ -f "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA"; exit 3; }
[ "$(nunity)" = "0" ] || { echo "Unity aberto: o .cs entra só com o editor fechado"; [ -z "$SECO" ] && exit 3; }
[ -f "$CS" ] && { echo "JÁ EXISTE $CS: paro"; exit 5; }
[ -f "$P/correcao_lod/FiosLod.cs" ] || { echo "FALTA correcao_lod/FiosLod.cs"; exit 5; }
grep -c "MonoBehaviour" "$P/correcao_lod/FiosLod.cs" | grep -q "^0$" || { echo "FiosLod.cs não pode ter MonoBehaviour (lei: um por arquivo; aqui é classe estática)"; exit 5; }
(cd "$P" && PYTHONIOENCODING=utf-8 python medir_postes_leve.py Poste_33 Poste_27 PosteEnergia_LN_033 PosteEnergia_LN_025 > /dev/null && PYTHONIOENCODING=utf-8 python gerar_fotos_pic.py lod) || exit 5
grep -q $'\r' "$T/ue/rs/p05_fotos_lod.cs" "$P/correcao_lod/FiosLod.cs" && { echo "arquivo com \\r"; exit 5; }
CEL=$(cat "$M/iso_fotos_celulas.txt"); echo "células: $CEL"
if [ -n "$SECO" ]; then SECO=1 PRE=lod FOTOS_CS=p05_fotos_lod.cs bash "$P/p05_play_postes.sh" | tail -3; echo "SECO: ensaio terminado (não copiei nada nem abri o Unity)"; exit 0; fi
# ---------- 1) Unity fechado: o .cs novo
cp "$P/correcao_lod/FiosLod.cs" "$CS"; echo "FiosLod.cs em Assets/PipaVerse/Scripts ($(md5sum "$CS" | cut -c1-8))"
# ---------- 2) editor, Play, fotos e fps
cd "$T"; PRE=lod FOTOS_CS=p05_fotos_lod.cs CEL="$CEL" \
  MSG="test(pedidos-23-11): P05 fios por LOD de malha — fotos desligado × ligado (Vila e Laje Nova) e fps" bash "$P/p05_play_postes.sh"; RC=$?
# ---------- 3) fecha, QualitySettings, resumo
fechar; for i in $(seq 1 24); do [ "$(nunity)" = "0" ] && break; sleep 5; done
git -C "$R" checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset
if [ "$RC" = "7" ]; then echo "error CS antes do Play: desfazendo só o meu"; desfazer; exit 7; fi
grep -a "FiosLod\|fps \|foto \|fim:" "$M/lod_${CEL}_fotos_log.txt" 2>/dev/null
echo "== fim P05_FIOS_LOD $(date +%T) — abrir lod_*_{perto,jogador}_{desl,lig}.png antes de decidir; não passou = bash p05_fios_lod.sh desfazer"
