#!/bin/bash
# 09/12/2026 — Eduardo: "compila o jogo de novo e depois apaga a build antiga". Pulo duplo (6dcec50b2), câmera item 3 (22ae41dfe),
# rede elétrica 0812 (cfba6c280, cidade regerada pela pipa-verse-86 às 12:57). Editor aberto só para refazer a lista de dependências
# (LEI 26/11), depois compilação completa WebOtimizar.Windows (setores refeitos da ReeloCity de hoje).
R="D:/Pipa Verse/Pipa-Verse"; cd "$R" || exit 1; C="$R/tools/pedidos_2026-12-09/compilar"; D="$R/tools/agentes_2026-11-12/build_o12"
U="C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe"; ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
solta() { [ -d tools/.trava_unity ] && mv tools/.trava_unity "$C/trava_solta_$(date +%H%M%S)"; }
para() { echo "PARADO: $1"; solta; echo "$(date +%T) TUDO FIM"; exit 1; }
echo "$(date '+%d/%m %T') === compilação 09/12 (1.1.19) ==="
[ -f tools/.PARAR_MEMORIA ] && { echo "ALERTA DE MEMÓRIA — parado"; echo "TUDO FIM"; exit 1; }
tasklist | grep -q "^Unity.exe" && { echo "PARADO: há Unity aberto"; echo "TUDO FIM"; exit 1; }
mkdir tools/.trava_unity || { echo "PARADO: trava ocupada"; echo "TUDO FIM"; exit 1; }
echo "Claude (DESKTOP-NSEI3JI) compilação 09/12 1.1.19 $(date +%T)" > tools/.trava_unity/dono.txt
echo "09/12 $(date +%H:%M) DESKTOP-NSEI3JI — trava: compilação 1.1.19 (lista de dependências no editor)" >> tools/fila_trava.txt
rm -f PipaVerse-Unity63/Library/.unity-pipeline-port
powershell -NoProfile "Start-Process '$U' -ArgumentList '-projectPath','\"$R/PipaVerse-Unity63\"'"
ok=""; for i in $(seq 1 80); do sleep 15; r=$(timeout 60 bash tools/rs.sh so_play.cs 30 2>&1); echo "$r" | grep -q "compilando=False" && { ok=1; break; }; done
[ -n "$ok" ] || para "o editor não ficou pronto em 20 min"
echo "$r" | grep -q "play=True" && para "editor em Play"
ERR=$(grep -a -c "error CS" "$ELOG" 2>/dev/null); echo "$(date +%T) editor pronto; erros CS: $ERR"
[ "${ERR:-0}" = 0 ] || { grep -a "error CS" "$ELOG" | head -5; para "FALHOU: erro de compilação"; }
cp tools/web/dependencias.txt tools/web/dependencias_anterior.txt
DEP=$(timeout 900 bash tools/rs.sh web_medir.cs 840 | grep -o "arquivos dependentes: [0-9]*"); echo "$(date +%T) $DEP"
NN=$(echo "$DEP" | tr -dc 0-9); [ -n "$NN" ] && [ "$NN" -gt 0 ] || para "FALHOU: web_medir não deu a lista"
python tools/web/unir_dependencias.py
grep -c "RedeEletrica" tools/web/dependencias.txt | sed 's/^/arquivos da rede elétrica na lista: /'
echo "$(date +%T) fechando editor: $(timeout 60 bash tools/rs.sh o12c_sair_se_limpo.cs 30 | grep -o '"result":"[^"]*"')"
for i in $(seq 1 40); do tasklist | grep -q "^Unity.exe" || break; sleep 3; done
tasklist | grep -q "^Unity.exe" && para "o editor não fechou (cena suja?)"
for f in ProjectSettings.asset QualitySettings.asset VersionControlSettings.asset; do git show HEAD:PipaVerse-Unity63/ProjectSettings/$f > PipaVerse-Unity63/ProjectSettings/$f; done
solta; echo "$(date +%T) trava solta"
python "$D/limpar_ps_b19.py"
bash "$C/build_0912.sh"; echo "build_0912 saiu com código $?"
echo "$(date +%T) TUDO FIM"
