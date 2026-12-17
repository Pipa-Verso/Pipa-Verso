# 11/12/2026 (1.1.26): sem Prólogo do quarto e sem Cap. 1–2; ficam o tutorial do Digo, as 6 missões do Otávio e o relô do Digo,
# todos marcados no mapa; diárias fora da história. Só os 7 arquivos deste pedido vão para a cópia web (o JogoRodaVila na versão da web).
set -o pipefail
R="D:/Pipa Verse/Pipa-Verse"; P="$R/tools/pedidos_2026-12-11/sem_digo"; W="D:/Pipa Verse/PipaVerse-Web"; B="$W/Build/Windows"; V=1.1.26
if tasklist | grep -q PipaVerse.exe; then echo "JOGO ABERTO — feche para compilar"; exit 1; fi
tasklist | grep -q "^Unity.exe" && { echo "BUILD FALHOU: há Unity aberto"; exit 1; }
mkdir "$R/tools/.trava_unity_web" || { echo "BUILD FALHOU: trava da cópia web ocupada"; exit 1; }
echo "sem missões do Digo, build rápida $V $(date +%d/%m\ %H:%M)" > "$R/tools/.trava_unity_web/dono.txt"
solta() { rm -f "$R/tools/.trava_unity_web/dono.txt"; rmdir "$R/tools/.trava_unity_web"; }
C="$P/cs"; S="$W/Assets/PipaVerse/Scripts"
cp "$C/ModoJogo.cs" "$S/ModoJogo.cs" && cp "$C/JogoDemo.cs" "$S/JogoDemo.cs" && cp "$C/JogoMarcadores.cs" "$S/JogoMarcadores.cs" && cp "$C/JogoDesafioDigo.cs" "$S/JogoDesafioDigo.cs" && cp "$C/JogoRodaVila_web.cs" "$S/JogoRodaVila.cs" && cp "$C/EstadoDemo.cs" "$S/Demo/EstadoDemo.cs" && cp "$C/TelaAbertura.cs" "$S/Demo/TelaAbertura.cs" || { echo "BUILD FALHOU: copiar"; solta; exit 1; }
for f in ModoJogo.cs JogoDemo.cs JogoMarcadores.cs JogoDesafioDigo.cs Demo/EstadoDemo.cs Demo/TelaAbertura.cs; do cmp "$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts/$f" "$S/$f" && echo "$f na cópia, igual" || { echo "BUILD FALHOU: $f diferente"; solta; exit 1; }; done
grep -q "AtualizarMarcasDigo(mundo)" "$S/JogoRodaVila.cs" && echo "JogoRodaVila.cs (versão web) com as marcas do Digo" || { echo "BUILD FALHOU: JogoRodaVila"; solta; exit 1; }
[ -d "$B" ] && { echo "BUILD FALHOU: $B já existe"; solta; exit 1; }
cp -rp "$W/ProjectSettings" "$P/ps_web_antes"
LOG="$R/tools/web/unity_Windows.log"; rm -f "$LOG" "$R/tools/web/relatorio_build_windows.txt"
echo "$(date +%T) compilando (WebOtimizar.WindowsSoBuild: setores reaproveitados)"
"C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -batchmode -quit -buildTarget Win64 -projectPath "$W" -executeMethod PipaVerse.Web.WebOtimizar.WindowsSoBuild -logFile "$(cygpath -w "$LOG")"
UX=$?; echo "$(date +%T) Unity saiu com código $UX"; cp -p "$LOG" "$P/unity_Windows.log" 2>/dev/null
cp -rp "$P/ps_web_antes"/. "$W/ProjectSettings/"
if [ $UX -ne 0 ] || [ ! -f "$R/tools/web/relatorio_build_windows.txt" ] || grep -a -q "^Crash!!!" "$LOG"; then echo "BUILD FALHOU: código $UX"; tail -5 "$R/tools/web/relatorio_build_windows.txt" 2>/dev/null; solta; exit 1; fi
grep -a -q "resultado Succeeded" "$R/tools/web/relatorio_build_windows.txt" || { echo "BUILD FALHOU:"; tail -5 "$R/tools/web/relatorio_build_windows.txt"; solta; exit 1; }
echo "build: $(grep -a "resultado" "$R/tools/web/relatorio_build_windows.txt" | tail -1 | cut -c1-120) | erros CS: $(grep -a -c "error CS" "$LOG") | GENIES: $(grep -a -o "GENIES_PACOTE=[A-Za-z]*" "$LOG" | tail -1)"
grep -a -q "GENIES_PACOTE=True" "$LOG" && { echo "BUILD FALHOU: GENIES_PACOTE=True"; solta; exit 1; }
grep -a -q "error CS" "$LOG" && { echo "COMPILAÇÃO FALHOU"; grep -a "error CS" "$LOG" | head -8; solta; exit 1; }
solta
du -sh "$B" | cut -f1 | sed 's/^/tamanho: /'
bash "$R/tools/pedidos_2026-12-01/10_colisao_fantasma/conferir_colisor_fantasma.sh" || exit 1
python - "$B" <<'PY' || exit 1
import os, re, sys
b = sys.argv[1]; aa = os.path.join(b, 'PipaVerse_Data', 'StreamingAssets', 'aa'); cat = open(os.path.join(aa, 'catalog.bin'), 'rb').read()
d = os.path.join(aa, 'StandaloneWindows64'); fs = os.listdir(d)
orf = [f for f in fs if (m := re.search(r'_([0-9a-f]{32})\.bundle$', f)) and m.group(1).encode() not in cat]
lixo = [f for f in os.listdir(b) if re.match(r'(conferir|teste_|desempenho|memoria_|percurso)', f)]
print(f'bundles: {len(fs)}, fora do catálogo: {len(orf)}; lixo de teste ao lado do .exe: {len(lixo)}')
sys.exit(1 if orf or lixo else 0)
PY
SMK="$P/smoke_player.log"; rm -f "$SMK"
( cd "$B" && ./PipaVerse.exe -logFile "$(cygpath -w "$SMK")" -percurso-curto -screen-fullscreen 0 -screen-width 1600 -screen-height 900 ) &
for i in $(seq 1 180); do sleep 5; tasklist | grep -q PipaVerse.exe || break; done
tasklist | grep -q PipaVerse.exe && { echo "smoke: jogo ainda aberto após 15 min, fechando"; taskkill //IM PipaVerse.exe //F > /dev/null; }
rm -f "$B"/percurso.txt "$B"/desempenho.txt "$B"/memoria_resumo.txt
SH=$(grep -a "not supported on this GPU" "$SMK" | grep -v "DBufferClear" | sort -u)
NAN=$(grep -a -c "Input position is { NaN" "$SMK"); EXC=$(grep -a -E "^[A-Za-z.]*Exception" "$SMK" | sort | uniq -c | sort -rn | head -5)
echo "smoke: shaders sem suporte: $(echo -n "$SH" | grep -c .) | câmera NaN: $NAN | exceções: $(echo -n "$EXC" | grep -c .)"
[ -n "$EXC" ] && echo "$EXC"
grep -a -q "Percurso\] gravado" "$SMK" || { echo "BUILD REPROVADA: percurso não terminou"; exit 1; }
[ -z "$SH" ] && [ "$NAN" = 0 ] || { echo "BUILD REPROVADA: defeito do jogo compilado"; exit 1; }
NOVA="$W/Build/Pipa-verse-$V"; mv "$B" "$NOVA" || { echo "BUILD FALHOU: renomear"; exit 1; }
( cd "$W/Build" && "/c/Program Files/WinRAR/Rar.exe" a -r -m3 -idq "Pipa-verse-$V.rar" "Pipa-verse-$V" ) || { echo "BUILD FALHOU: rar"; exit 1; }
( cd "$W/Build" && "/c/Program Files/WinRAR/Rar.exe" t -idq "Pipa-verse-$V.rar" ) && echo "rar testado: íntegro" || { echo "BUILD FALHOU: rar corrompido"; exit 1; }
ls -la "$W/Build"; echo "$(date +%T) PRONTA $V"
