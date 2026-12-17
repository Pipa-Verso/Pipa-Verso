#!/bin/bash
# P05 — POSTES_ISOLADOR v2 (26/11), comando único. Quem chama já tem a trava "P05 — isolador — hora" e nenhum Unity aberto.
# (26/11 01:50: Vila E Laje Nova na mesma vez; censo por setor antes × depois em medidas/iso_setores_*.txt; fotos de 2 postes de cada bairro)
# 1) p05_isolador.sh com as operações v2 (patch_ops_isolador.txt / plano7_unity.txt: posição DENTRO da cruzeta real, cabo a > 0,6 m de
#    outro poste, chave de malha nova garantida) — cópia datada antes, UM editor, 0 error CS, fonte = setor, marca; fecha o editor.
# 2) censo PELO DISCO do estado aplicado: tem de dar 0 pontas no tronco (Vila), 0 pontas > 5 cm (RE/Vila/LN) e 0 cabos colados;
#    se não der, devolve as 19 cenas, a fonte, a marca e apaga as malhas novas (estado de antes), e para.
# 3) com o editor FECHADO: obstaculos_pipa.bytes ← obstaculos_pipa_ISO.bytes (gerado e conferido com os fios da v2), cópia antes.
# 4) fotos no Play (p05_play_postes.sh, editor recém-aberto, ≥ 9 GB, guarda 6,5 GB): Poste_33 (-1_1) e Poste_27 (0_1), de perto contra
#    o céu e vista do jogador, sem HUD (p05_fotos_p04.cs: try/catch, nulo do Unity tratado).
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; P="$T/pedidos_2026-11-23/p05_postes_fios"; U="$R/PipaVerse-Unity63/Assets/PipaVerse"
case "$(cat "$T/.trava_unity/dono.txt" 2>/dev/null)" in P05*) ;; *) echo "a trava não é do P05"; exit 3;; esac
[ -f "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA"; exit 3; }
[ "$(powershell -NoProfile -c "(Get-Process Unity -EA SilentlyContinue | Measure-Object).Count")" = "0" ] || { echo "há Unity aberto: não começo (nunca 2 editores)"; exit 3; }
cd "$P"; ANTES_MAP=$(md5sum malhas_P05I.txt | cut -c1-8)
# 26/11 02:40: nunca dois ensaios ao mesmo tempo (às 02:10 duas cadeias gravaram o mesmo obstaculos_pipa_ISO.bytes): mata o ensaio avulso vivo
if [ -f "$P/medidas/.ensaio_pid" ]; then EP=$(cat "$P/medidas/.ensaio_pid"); kill -9 "$EP" 2>/dev/null && echo "ensaio avulso $EP parado"; rm -f "$P/medidas/.ensaio_pid"; fi
ps -ef | grep "ensaio_ln_quando_livre" | grep -v grep | awk '{print $2}' | while read p_; do kill -9 "$p_" 2>/dev/null; done
powershell -NoProfile -c "Get-CimInstance Win32_Process -Filter \"Name='python.exe'\" | ?{ \$_.CommandLine -like '*iso_v2*' -or \$_.CommandLine -like '*sim_ops*' -or \$_.CommandLine -like '*obstaculos_disco*' -or \$_.CommandLine -like '*conferir_obstaculos*' } | %{ Stop-Process -Id \$_.ProcessId -Force }"
# 0) ENSAIO A SECO com a trava na mão e nenhum Unity aberto (fora da vaga a máquina quase nunca fica livre — a guarda matou o ensaio às 02:02):
#    gera as operações (Vila + Laje Nova), simula sobre a rede lida do disco e só segue se der 0 abaixo da cruzeta, 0 > 5 cm, 0 colados.
export PYTHONIOENCODING=utf-8
if [ -z "$JA_ENSAIADO" ]; then python iso_v2.py | head -1; python sim_ops.py patch_ops_isolador.txt "ENSAIO_NA_VAGA" | tail -4; fi   # JA_ENSAIADO=1: usa o ensaio já feito (as conferências abaixo valem igual)
SIM=$(tail -3 medidas/sim_ops.txt)
echo "$SIM" | grep -q "Vila 0, Laje Nova 0" && echo "$SIM" | grep -q "RE 0 de .*Vila 0 de .*LajeNova 0 de" && echo "$SIM" | grep -q "colados.*: 0 \[\]" || { echo "ENSAIO NÃO deu 0/0/0: paro antes de abrir o Unity"; exit 10; }
# obstáculo da v2 (gerado e conferido com os fios deformados), antes de abrir o Unity
if [ -z "$JA_ENSAIADO" ]; then OPS=patch_ops_isolador.txt python obstaculos_disco.py | tail -1; OPS=patch_ops_isolador.txt python conferir_obstaculos.py obstaculos_pipa_ISO.bytes > medidas/conf_obst_iso.txt 2>&1
else cp -p medidas/ensaio_obst_conferir.txt medidas/conf_obst_iso.txt; fi
grep -q "cabos > 5 cm: 0 " medidas/conf_obst_iso.txt || { echo "obstáculo da v2 NÃO conferiu (≤ 5 cm): paro antes de abrir o Unity"; head -5 medidas/conf_obst_iso.txt; exit 11; }
head -5 medidas/conf_obst_iso.txt
PYTHONIOENCODING=utf-8 python sim_ops.py medidas/ops_vazio.txt "ANTES_REAL" | tail -4   # censo por setor ANTES (estado do disco)
bash "$P/p05_isolador.sh"; RC=$?; echo "p05_isolador.sh saiu com $RC"
cd "$P" && PYTHONIOENCODING=utf-8 python sim_ops.py medidas/ops_vazio.txt "DEPOIS_REAL" | tail -4   # censo por setor DEPOIS (estado aplicado)
B=$(ls -d "$P"/antes/iso_2* | tail -1); echo "cópia de antes: $B"
cd "$P" && PYTHONIOENCODING=utf-8 python censo_depois.py medidas/censo_iso_v2.json >/dev/null 2>&1
OK=$(PYTHONIOENCODING=utf-8 python - <<'PY'
import json, re
d = json.load(open("medidas/censo_iso_v2.json", encoding="utf-8")); acima = sum(v["acima_5cm"] for v in d["pontas"].values())
t = open("medidas/iso_censo.txt", encoding="utf-8").read().strip().split("\n")[-1]; tr = int(re.search(r"Vila (\d+) de", t).group(1)) + int(re.search(r"LN (\d+) de", t).group(1))   # Vila + Laje Nova
print(f"tronco={tr} acima5={acima} colados={d['colados']}", "PASSOU" if (tr == 0 and acima == 0 and d["colados"] == 0 and "DEPOIS" in t) else "FALHOU")
PY
); echo "censo do aplicado: $OK"
if [ "$RC" != "0" ] || ! echo "$OK" | grep -q PASSOU; then
  echo "== NÃO passou: devolvendo o estado de antes"; powershell -NoProfile -c "Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' } | %{ \$_.CloseMainWindow() | Out-Null; \$_.WaitForExit(90000) | Out-Null }"
  # 26/11 03:48: o editor ainda fechando regravou a cena por cima da cópia — espera NENHUM Unity (força após 120 s) antes de copiar
  for i in $(seq 1 24); do [ "$(powershell -NoProfile -c "(Get-Process Unity -EA SilentlyContinue | Measure-Object).Count")" = "0" ] && break; sleep 5; done
  powershell -NoProfile -c "Get-Process Unity -EA SilentlyContinue | Stop-Process -Force"; sleep 3
  for f in "$B"/*.unity; do n=$(basename "$f"); if [ "$n" = "ReeloCity_fonte.unity" ]; then cp -p "$f" "$U/Cenas/ReeloCity.unity"; else cp -p "$f" "$U/Gerado/Cidade/Setores/$n"; fi; done
  [ -f "$P/antes/geracao_antes_marca_ISO.json" ] && cp -p "$P/antes/geracao_antes_marca_ISO.json" "$U/Gerado/Cidade/geracao.json"
  (cd "$R" && git ls-files --others --exclude-standard -z -- PipaVerse-Unity63/Assets/PipaVerse/Cenario/RedeEletrica/P05 | xargs -0 rm -f; git checkout -- tools/pedidos_2026-11-23/p05_postes_fios/malhas_P05I.txt PipaVerse-Unity63/ProjectSettings/QualitySettings.asset)
  OKC=0; NC=0; for f in "$B"/*.unity; do NC=$((NC+1)); n=$(basename "$f"); [ "$n" = "ReeloCity_fonte.unity" ] && t="$U/Cenas/ReeloCity.unity" || t="$U/Gerado/Cidade/Setores/$n"; cmp -s "$f" "$t" && OKC=$((OKC+1)); done
  echo "devolvido: $OKC de $NC arquivos iguais à cópia (fonte $(md5sum "$U/Cenas/ReeloCity.unity" | cut -c1-8))"; [ "$OKC" = "$NC" ] || echo "ATENÇÃO: devolução incompleta"; exit 8; fi
# editor fechado (o p05_isolador.sh fecha) → obstáculos
[ "$(powershell -NoProfile -c "(Get-Process Unity -EA SilentlyContinue | Measure-Object).Count")" = "0" ] || { echo "Unity ainda aberto: não copio o obstáculo"; exit 9; }
H=$(date +%Y%m%d_%H%M); cp -p "$U/Resources/obstaculos_pipa.bytes" "$P/antes/obstaculos_pipa_${H}.bytes"; cp "$P/obstaculos_pipa_ISO.bytes" "$U/Resources/obstaculos_pipa.bytes"
echo "obstáculos: $(md5sum "$P/antes/obstaculos_pipa_${H}.bytes" | cut -c1-8) → $(md5sum "$U/Resources/obstaculos_pipa.bytes" | cut -c1-8)"
# fotos (o roteiro reabre o editor, guarda de memória, devolve save e QualitySettings, commita as fotos pelo caminho)
PYTHONIOENCODING=utf-8 python gerar_fotos_iso.py | tail -1   # 2 postes da Vila + 2 da Laje Nova, foco na ponta nova
rm -f "$T/.play_p05_fim"; PRE=iso FOTOS_CS=p05_fotos_iso.cs CEL="$(cat "$P/medidas/iso_fotos_celulas.txt")" bash "$P/p05_play_postes.sh"
powershell -NoProfile -c "Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' } | %{ \$_.CloseMainWindow() | Out-Null; \$_.WaitForExit(90000) | Out-Null }"
git -C "$R" checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset; echo "== fim P05_ISOLADOR_V2 $(date +%T)"
