# 28/11/2026 — build b18b: SÓ os 2 bugs (Digo lança o jogador / cabeça na câmera ao girar o carretel).
# Ordem do Eduardo (28/11): "dessa vez não precisa importar mapa novo nem nada, porque o mapa da última compilação e todo o resto tá bom,
# só precisa corrigir esses dois bugs e relançar a compilação pra ela compilar o mais rápido possível."
# Por isso: NÃO roda o sincronizar.py (ele trocaria a ReeloCity dividida da cópia pela inteira) — copia para a cópia só os .cs do projeto
# que estão diferentes dos da cópia, e compila com WebOtimizar.WindowsSoBuild (registra e compila com os setores da b18, de 27/11).
set -o pipefail
R="D:/Pipa Verse/Pipa-Verse"; W="D:/Pipa Verse/PipaVerse-Web"; B="$W/Build/Windows"
if tasklist | grep -q PipaVerse.exe; then echo "$(date +%T) JOGO ABERTO — feche para compilar"; while tasklist | grep -q PipaVerse.exe; do sleep 10; done; fi
mkdir "$R/tools/.trava_unity_web" 2>/dev/null; echo "pipa-verse-59 build b18b 28/11" > "$R/tools/.trava_unity_web/dono.txt"
C115=$(grep -c "^--- !u!115 " "$R/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"); echo "blocos 115 na cena: $C115"; [ "$C115" = 0 ] || { echo "BUILD FALHOU: bloco 115"; exit 1; }
LIVRE=$(df -BG --output=avail /d | tail -1 | tr -dc 0-9); echo "D: livre ${LIVRE} GB"; [ "$LIVRE" -ge 30 ] || { echo "BUILD FALHOU: disco"; exit 1; }
cmp -s "$R/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity" "$W/Assets/PipaVerse/Cenas/ReeloCity.unity" && { echo "BUILD FALHOU: a ReeloCity da cópia não está dividida (rode a build completa)"; exit 1; }
n=0; cd "$R/PipaVerse-Unity63"
while IFS= read -r f; do
  if ! cmp -s "$f" "$W/$f"; then mkdir -p "$W/$(dirname "$f")"; cp -p "$f" "$W/$f"; [ -f "$f.meta" ] && cp -p "$f.meta" "$W/$f.meta"; echo "copiado: $f"; n=$((n+1)); fi
done < <(find Assets/PipaVerse/Scripts -name "*.cs")
cd "$R"; echo ".cs copiados para a cópia: $n"
LOG="$R/tools/web/unity_WindowsSoBuild.log"; rm -f "$LOG"
echo "$(date +%T) compilando (WindowsSoBuild, setores da b18)"
"C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -batchmode -quit -buildTarget Win64 -projectPath "$W" -executeMethod PipaVerse.Web.WebOtimizar.WindowsSoBuild -logFile "$(cygpath -w "$LOG")"
echo "$(date +%T) build: $(grep -a "resultado" "$R/tools/web/relatorio_build_windows.txt" | tail -1 | cut -c1-160) | erros CS: $(grep -a -c "error CS" "$LOG") | GENIES: $(grep -a -o "GENIES_PACOTE=[A-Za-z]*" "$LOG" | tail -1) | $(grep -a "Build Finished" "$LOG" | tail -1)"
grep -a -q "GENIES_PACOTE=True" "$LOG" && echo "BUILD FALHOU: GENIES_PACOTE=True"
grep -a -q "error CS" "$LOG" && { echo "COMPILAÇÃO FALHOU"; grep -a "error CS" "$LOG" | head -8; }
du -sh "$B" | cut -f1 | sed 's/^/tamanho da build: /'
rm -f "$R/tools/.trava_unity_web/dono.txt"; rmdir "$R/tools/.trava_unity_web"
echo "$(date +%T) FIM"
