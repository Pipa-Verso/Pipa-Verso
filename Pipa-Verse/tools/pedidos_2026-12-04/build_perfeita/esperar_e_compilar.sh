# 04/12 22:30 — espera o Unity63 ficar livre (o DESKTOP-BQJ15K6 está com ele aberto pela rede), aplica metros_fix/MetrosPipa.cs
# com a trava, abre o editor AQUI, confere 0 'error CS', refaz a lista de arquivos com a cidade de hoje (web_medir, N>0),
# fecha o editor, guarda a compilação das 17:34 e roda build_limpa.sh (WebOtimizar.Windows completo + conferências + smoke).
R="D:/Pipa Verse/Pipa-Verse"; cd "$R" || exit 1; P="$R/tools/pedidos_2026-12-04/build_perfeita"; D="$R/tools/agentes_2026-11-12/build_o12"
U="C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe"; ELOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
solta() { rm -f tools/.trava_unity/dono.txt; rmdir tools/.trava_unity 2>/dev/null; }
para() { echo "PARADO: $1"; solta; echo "$(date +%T) TUDO FIM"; exit 1; }
echo "$(date '+%d/%m %T') === esperando o Unity63 ficar livre (trava, UnityLockfile, Library parada 3 min) ==="
while :; do
  [ -f tools/.PARAR_MEMORIA ] && { echo "ALERTA DE MEMÓRIA — parado"; echo "TUDO FIM"; exit 1; }
  if ! tasklist | grep -q "^Unity.exe" && [ ! -e PipaVerse-Unity63/Temp/UnityLockfile ] \
     && [ -z "$(find PipaVerse-Unity63/Library -maxdepth 1 -newermt '-3 minutes' 2>/dev/null | head -1)" ] \
     && mkdir tools/.trava_unity 2>/dev/null; then break; fi
  sleep 30
done
echo "build perfeita 04/12 (2ª, MetrosPipa) DESKTOP-NSEI3JI $(date +%H:%M)" > tools/.trava_unity/dono.txt
echo "$(date +%T) trava pega; aplicando MetrosPipa.cs"
cp "$P/metros_fix/MetrosPipa.cs" PipaVerse-Unity63/Assets/PipaVerse/Scripts/UI/MetrosPipa.cs || para "não copiei o MetrosPipa.cs"
# 1) abrir o editor aqui e esperar compilar
powershell -NoProfile "Start-Process '$U' -ArgumentList '-projectPath','\"$R/PipaVerse-Unity63\"'"
ok=""; for i in $(seq 1 80); do sleep 15; r=$(timeout 60 bash tools/rs.sh so_play.cs 30 2>&1); echo "$r" | grep -q "compilando=False" && { ok=1; break; }; done
[ -n "$ok" ] || para "o editor não ficou pronto em 20 min"
echo "$(date +%T) editor pronto: $(echo "$r" | grep -o 'play=[A-Za-z]*' | head -1)"
echo "$r" | grep -q "play=True" && para "editor em Play"
ERR=$(grep -a -c "error CS" "$ELOG" 2>/dev/null); echo "erros CS no Editor.log: $ERR"
[ "${ERR:-0}" = 0 ] || { grep -a "error CS" "$ELOG" | head -5; para "FALHOU: erro de compilação"; }
# 2) lista de arquivos de HOJE com o editor aberto (LEI feedback-build-cidade-atual)
cp tools/web/dependencias.txt tools/web/dependencias_anterior.txt
DEP=$(timeout 900 bash tools/rs.sh web_medir.cs 840 | grep -o "arquivos dependentes: [0-9]*"); echo "$(date +%T) $DEP"
N=$(echo "$DEP" | tr -dc 0-9); [ -n "$N" ] && [ "$N" -gt 0 ] || para "FALHOU: web_medir não deu a lista (arquivos dependentes: ${N:-0})"
python tools/web/unir_dependencias.py
# 3) fechar o editor (só se nenhuma cena estiver suja)
echo "$(date +%T) fechando editor: $(timeout 60 bash tools/rs.sh o12c_sair_se_limpo.cs 30 | grep -o '"result":"[^"]*"')"
for i in $(seq 1 40); do tasklist | grep -q "^Unity.exe" || break; sleep 3; done
tasklist | grep -q "^Unity.exe" && para "o editor não fechou (cena suja?)"
# 4) guardar a compilação das 17:34 (renomear, sem apagar)
W="D:/Pipa Verse/PipaVerse-Web/Build"
if [ -d "$W/Windows" ]; then [ -e "$W/Windows_1734_2026-12-04" ] && para "Build/Windows_1734_2026-12-04 já existe"
  mv "$W/Windows" "$W/Windows_1734_2026-12-04" && echo "compilação das 17:34 guardada em Build/Windows_1734_2026-12-04"; fi
# 5) ProjectSettings limpas + sincronizar + compilar + conferências
python "$D/limpar_ps_b19.py"
bash "$P/build_limpa.sh"; echo "build_limpa saiu com código $?"
solta; echo "$(date +%T) TUDO FIM"
