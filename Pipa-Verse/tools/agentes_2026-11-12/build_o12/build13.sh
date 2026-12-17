# 18/11/2026 — build b13: pedidos T1–T8 de 18/11 (pipas longe, pipa leve, loja por categoria, carretéis, mouse do quarto, LOD das pipas) sobre a O12. Modelo: build12.sh
set -o pipefail
R="D:/Pipa Verse/Pipa-Verse"; Q="$R/tools/agentes_2026-11-06/QQ_streaming/guarda_roupa_2026-11-10"; N="$R/tools/agentes_2026-11-06/QQ_streaming/npcs_2026-11-10"
W="D:/Pipa Verse/PipaVerse-Web"; B="$W/Build/Windows"; EV="$R/production/qa/evidence/build-o12-2026-11-16/b13"; mkdir -p "$EV"
S="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
if tasklist | grep -q PipaVerse.exe; then echo "$(date +%T) JOGO ABERTO — feche para compilar"; while tasklist | grep -q PipaVerse.exe; do sleep 10; done; fi
mkdir "$R/tools/.trava_unity_web" 2>/dev/null; echo "coordenador 0dc3 build b13 O12 16/11" > "$R/tools/.trava_unity_web/dono.txt"
# conferências antes (LEIS): bloco 115, disco, ProjectSettings
C115=$(grep -c "^--- !u!115 " "$R/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"); echo "blocos 115 na cena: $C115"; [ "$C115" = 0 ] || { echo "BUILD FALHOU: bloco 115"; exit 1; }
LIVRE=$(df -BG --output=avail /d | tail -1 | tr -dc 0-9); echo "D: livre ${LIVRE} GB"; [ "$LIVRE" -ge 30 ] || { echo "BUILD FALHOU: disco"; exit 1; }
( cd "$R"; git status --short PipaVerse-Unity63/ProjectSettings | sed 's/^/ProjectSettings mudado: /' )
echo "$(date +%T) sincronizando"
# as configurações da cópia são próprias dela (WebOtimizar: D3D11 primeiro, mipStripping, PV_OTIMIZADO, cena da build, CorteWeb):
# guardar e devolver; do original só entra NavMeshAreas (áreas Rua/Faixa do item 8)
PSB="$Q/b13_projectsettings_web"; rm -rf "$PSB"; cp -rp "$W/ProjectSettings" "$PSB"
python "$R/tools/web/sincronizar.py" > "$Q/sinc_b13.log" 2>&1 || { echo "SINCRONIZAÇÃO FALHOU"; tail -5 "$Q/sinc_b13.log"; cp -rp "$PSB"/. "$W/ProjectSettings/"; exit 1; }
cp -rp "$PSB"/. "$W/ProjectSettings/"; cp -p "$R/PipaVerse-Unity63/ProjectSettings/NavMeshAreas.asset" "$W/ProjectSettings/NavMeshAreas.asset"
for f in "$R"/PipaVerse-Unity63/ProjectSettings/*; do b=$(basename "$f"); diff -q --strip-trailing-cr "$f" "$W/ProjectSettings/$b" > /dev/null || echo "config própria da cópia mantida: $b"; done
grep -a -E "^(arquivos|copiados)" "$Q/sinc_b13.log"
# prefabs das pipas da Web cujo .glb foi apagado no original (pipa quadrada virou a única comum): guardar e tirar
PR="$W/Assets/PipaVerse/Resources/PipaRealista"; AP="$Q/b13_pipas_web_apagadas"; mkdir -p "$AP"
for p in "$PR"/*_LOD?.prefab "$PR"/*_Montagem.prefab "$PR"/Pipa_LOD?.prefab; do [ -f "$p" ] || continue; n=$(basename "$p" .prefab)
  [ -f "$R/PipaVerse-Unity63/Assets/PipaVerse/Resources/PipaRealista/$n.glb" ] && continue
  mv "$p" "$p.meta" "$AP/" 2>/dev/null; echo "pipa antiga tirada da cópia: $n"; done
LOG="$R/tools/web/unity_WindowsSoBuild.log"; rm -f "$LOG"
echo "$(date +%T) compilando"
"C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -batchmode -quit -buildTarget Win64 -projectPath "$W" -executeMethod PipaVerse.Web.WebOtimizar.WindowsSoBuild -logFile "$(cygpath -w "$LOG")"
echo "$(date +%T) build: $(grep -a "resultado" "$R/tools/web/relatorio_build_windows.txt" | tail -1 | cut -c1-160) | erros CS: $(grep -a -c "error CS" "$LOG") | GENIES: $(grep -a -o "GENIES_PACOTE=[A-Za-z]*" "$LOG" | tail -1)"
grep -a -q "GENIES_PACOTE=True" "$LOG" && { echo "BUILD FALHOU: GENIES_PACOTE=True"; rm -f "$R/tools/.trava_unity_web/dono.txt"; rmdir "$R/tools/.trava_unity_web"; echo "FIM"; exit 1; }
grep -a -q "error CS" "$LOG" && { echo "COMPILAÇÃO FALHOU"; grep -a "error CS" "$LOG" | head -8; rm -f "$R/tools/.trava_unity_web/dono.txt"; rmdir "$R/tools/.trava_unity_web"; echo "FIM"; exit 1; }
du -sh "$B" | cut -f1 | sed 's/^/tamanho da build: /'
cp -p "$S/jogador.json" "$Q/save_antes_b13.json"
# 1) guarda-roupa/caderno/carretel na build (sem gravar o save)
rm -f "$B"/teste_guarda_roupa* "$B"/teste_carretel_*
( cd "$B"; ./PipaVerse.exe -teste-guarda-roupa -screen-fullscreen 0 -screen-width 1600 -screen-height 900 > /dev/null 2>&1 & )
sleep 15; for i in $(seq 1 120); do tasklist | grep -q PipaVerse.exe || break; sleep 5; done; taskkill //F //IM PipaVerse.exe > /dev/null 2>&1; sleep 2
cp "$B"/teste_guarda_roupa* "$B"/teste_carretel_* "$EV/" 2>/dev/null; echo "--- guarda-roupa na build:"; grep -a -E "RESULTADO|FALHA" "$B/teste_guarda_roupa.txt" | cut -c1-160
cp -p "$Q/save_antes_b13.json" "$S/jogador.json"
# 2) cidade: censo e fotos dos moradores (save de teste com o prólogo feito, só durante o teste)
cp -p "$N/save_antes/jogador.json" "$S/jogador.json"; rm -rf "$B/conferir"
( cd "$B"; ./PipaVerse.exe -conferir "$(cygpath -w "$N/roteiro_praca3.txt")" -logFile "$(cygpath -w "$EV/Player_b13.log")" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 > /dev/null 2>&1 & )
sleep 20; for i in $(seq 1 200); do tasklist | grep -q PipaVerse.exe || break; sleep 3; done; taskkill //F //IM PipaVerse.exe > /dev/null 2>&1; sleep 2
cp -p "$Q/save_antes_b13.json" "$S/jogador.json"; cmp "$S/jogador.json" "$Q/save_antes_b13.json" && echo "save do Eduardo devolvido igual"
mkdir -p "$EV/conferir"; cp "$B"/conferir/* "$EV/conferir/" 2>/dev/null
echo "--- NPCs:"; grep -a -E "^\[(Povoar\] (pontos|[0-9]+ moradores)|Trafego\] [0-9]+ veículos)" "$EV/Player_b13.log" | cut -c1-160
echo "--- exceções no log: $(grep -a -c "Exception" "$EV/Player_b13.log")"; grep -a "Exception" "$EV/Player_b13.log" | sort | uniq -c | sort -rn | head -5
echo "--- censo:"; grep -a "|" "$EV/conferir/conferir.txt" | head -20
rm -f "$R/tools/.trava_unity_web/dono.txt"; rmdir "$R/tools/.trava_unity_web"
echo "$(date +%T) FIM"
echo "--- pessoas no alto (malha > 2,5 m acima da raiz) por censo:"
python - "$EV/conferir/conferir.txt" <<'P'
import sys,re
for l in open(sys.argv[1],encoding='utf-8',errors='ignore'):
    if '| moradores no mundo' not in l: continue
    alto=[f"{m.group(1)} raiz {m.group(2)} malha {m.group(3)}" for m in re.finditer(r'\[([^\]]*?) \d+ m montado pos \([-\d.]+, ([-\d.]+), [-\d.]+\) malha \([-\d.]+, ([-\d.]+), [-\d.]+\)',l) if float(m.group(3))-float(m.group(2))>2.5]
    print(l.split('|')[0].strip(), 'ALTO:', alto if alto else 'nenhum')
P
# 16/11 (b13): a b9 caiu embaixo do mapa no início da Vila (lista de dependências velha). Confere a altura do jogador em cada censo.
echo "--- altura do jogador por censo (abaixo de -5 m = caiu do mapa):"
grep -a "^\[Censo\]" "$EV/Player_b13.log" | sed -E 's/^\[Censo\] ([^ ]+) \| jogador \(([^,]+), ([^,]+), ([^)]+)\).*/\1 y=\3/' | sort -u
grep -a "^\[Censo\]" "$EV/Player_b13.log" | grep -q -E "jogador \([^,]+, -([5-9]|[1-9][0-9]+)" && echo "ALERTA: JOGADOR CAIU DO MAPA" || echo "jogador no chão em todos os censos"
echo "--- pipas: $(cat "$R/tools/web/relatorio_pipas.txt" 2>/dev/null | tail -1) | faltas no log: $(grep -a -c "falta Resources/PipaRealista" "$EV/Player_b13.log")"
