# 01/12/2026 — build b20: correções 29/11 (itens 1–13, 7c sem remendo), cidade de hoje (WebOtimizar.Windows refaz os setores).
# 26/11 12:40: troca para WebOtimizar.Windows (pipeline completo): o WindowsSoBuild usava as cenas de setor da cópia de 10/11 junto da ReeloCity inteira de hoje (cidade duplicada/velha). Windows() restaura a ReeloCity, otimiza, refaz a divisão em setores e compila.
set -o pipefail
R="D:/Pipa Verse/Pipa-Verse"; Q="$R/tools/agentes_2026-11-06/QQ_streaming/guarda_roupa_2026-11-10"; N="$R/tools/agentes_2026-11-06/QQ_streaming/npcs_2026-11-10"
W="D:/Pipa Verse/PipaVerse-Web"; B="$W/Build/Windows"; EV="$R/production/qa/evidence/build-o12-2026-11-16/b20"; mkdir -p "$EV"
S="/c/Users/Usuário/AppData/LocalLow/Pipa Verse/Pipa Verse/save"
if tasklist | grep -q PipaVerse.exe; then echo "$(date +%T) JOGO ABERTO — feche para compilar"; while tasklist | grep -q PipaVerse.exe; do sleep 10; done; fi
mkdir "$R/tools/.trava_unity_web" 2>/dev/null; echo "coordenador 0dc3 build b20 30/11" > "$R/tools/.trava_unity_web/dono.txt"
# conferências antes (LEIS): bloco 115, disco, ProjectSettings
C115=$(grep -c "^--- !u!115 " "$R/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"); echo "blocos 115 na cena: $C115"; [ "$C115" = 0 ] || { echo "BUILD FALHOU: bloco 115"; exit 1; }
LIVRE=$(df -BG --output=avail /d | tail -1 | tr -dc 0-9); echo "D: livre ${LIVRE} GB"; [ "$LIVRE" -ge 30 ] || { echo "BUILD FALHOU: disco"; exit 1; }
( cd "$R"; git status --short PipaVerse-Unity63/ProjectSettings | sed 's/^/ProjectSettings mudado: /' )
echo "$(date +%T) sincronizando"
# as configurações da cópia são próprias dela (WebOtimizar: D3D11 primeiro, mipStripping, PV_OTIMIZADO, cena da build, CorteWeb):
# guardar e devolver; do original só entra NavMeshAreas (áreas Rua/Faixa do item 8)
PSB="$Q/b20_projectsettings_web"; rm -rf "$PSB"; cp -rp "$W/ProjectSettings" "$PSB"
python "$R/tools/web/sincronizar.py" > "$Q/sinc_b20.log" 2>&1 || { echo "SINCRONIZAÇÃO FALHOU"; tail -5 "$Q/sinc_b20.log"; cp -rp "$PSB"/. "$W/ProjectSettings/"; exit 1; }
cp -rp "$PSB"/. "$W/ProjectSettings/"; cp -p "$R/PipaVerse-Unity63/ProjectSettings/NavMeshAreas.asset" "$W/ProjectSettings/NavMeshAreas.asset"
for f in "$R"/PipaVerse-Unity63/ProjectSettings/*; do b=$(basename "$f"); diff -q --strip-trailing-cr "$f" "$W/ProjectSettings/$b" > /dev/null || echo "config própria da cópia mantida: $b"; done
grep -a -E "^(arquivos|copiados)" "$Q/sinc_b20.log"
# item 4: ícone no ProjectSettings da cópia (só o bloco m_BuildTargetIcons) + textura; 2ª vez = recusa inofensiva
( cd "$R/tools/pedidos_2026-11-29/i04_icone"; grep -q "083c5a1e6fcf41e7ad798ceb33cca296" "$W/ProjectSettings/ProjectSettings.asset" && echo "ícone já na cópia" || python aplicar.py --web ) || { echo "BUILD FALHOU: ícone na cópia"; exit 1; }
grep -c "083c5a1e6fcf41e7ad798ceb33cca296" "$W/ProjectSettings/ProjectSettings.asset" | sed "s/^/ícone: guid citado na cópia /"
# prefabs das pipas da Web cujo .glb foi apagado no original (pipa quadrada virou a única comum): guardar e tirar
PR="$W/Assets/PipaVerse/Resources/PipaRealista"; AP="$Q/b20_pipas_web_apagadas"; mkdir -p "$AP"
for p in "$PR"/*_LOD?.prefab "$PR"/*_Montagem.prefab "$PR"/Pipa_LOD?.prefab; do [ -f "$p" ] || continue; n=$(basename "$p" .prefab)
  [ -f "$R/PipaVerse-Unity63/Assets/PipaVerse/Resources/PipaRealista/$n.glb" ] && continue
  mv "$p" "$p.meta" "$AP/" 2>/dev/null; echo "pipa antiga tirada da cópia: $n"; done
LOG="$R/tools/web/unity_Windows.log"; rm -f "$LOG"; rm -f "$R/tools/web/relatorio_build_windows.txt"   # 01/12: nunca ler relatório velho
echo "$(date +%T) compilando"
"C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -batchmode -quit -buildTarget Win64 -projectPath "$W" -executeMethod PipaVerse.Web.WebOtimizar.Windows -logFile "$(cygpath -w "$LOG")"
UX=$?; echo "$(date +%T) Unity saiu com código $UX"
if [ $UX -ne 0 ] || [ ! -f "$R/tools/web/relatorio_build_windows.txt" ] || grep -a -q "^Crash!!!" "$LOG"; then echo "BUILD FALHOU: Unity caiu ou não gerou relatório (código $UX)"; grep -a -m1 -A3 "OUTPUTTING STACK TRACE" "$LOG" | tail -3; rm -f "$R/tools/.trava_unity_web/dono.txt"; rmdir "$R/tools/.trava_unity_web"; echo "FIM"; exit 1; fi
echo "$(date +%T) build: $(grep -a "resultado" "$R/tools/web/relatorio_build_windows.txt" | tail -1 | cut -c1-160) | erros CS: $(grep -a -c "error CS" "$LOG") | GENIES: $(grep -a -o "GENIES_PACOTE=[A-Za-z]*" "$LOG" | tail -1)"
grep -a -q "GENIES_PACOTE=True" "$LOG" && { echo "BUILD FALHOU: GENIES_PACOTE=True"; rm -f "$R/tools/.trava_unity_web/dono.txt"; rmdir "$R/tools/.trava_unity_web"; echo "FIM"; exit 1; }
grep -a -q "error CS" "$LOG" && { echo "COMPILAÇÃO FALHOU"; grep -a "error CS" "$LOG" | head -8; rm -f "$R/tools/.trava_unity_web/dono.txt"; rmdir "$R/tools/.trava_unity_web"; echo "FIM"; exit 1; }
du -sh "$B" | cut -f1 | sed 's/^/tamanho da build: /'
grep -a -E "resultado|tamanho|cenas|Windows: alvo" "$R/tools/web/relatorio_build_windows.txt" | tail -6
rm -f "$R/tools/.trava_unity_web/dono.txt"; rmdir "$R/tools/.trava_unity_web"
echo "$(date +%T) FIM"
# LEI 26/11: os setores da cópia têm de ser de HOJE (WebOtimizar.Windows refaz a divisão)
SC="$W/Assets/WebGerado/Setores/Cenas"; NOVO=$(ls -t "$SC" | head -1); echo "setores da cópia: $(ls "$SC" | grep -c '\.unity$') cenas; mais nova: $NOVO $(date -r "$SC/$NOVO" '+%d/%m %H:%M')"
VELHAS=$(find "$SC" -name "*.unity" ! -newermt "$(date '+%Y-%m-%d') 00:00" | wc -l); echo "cenas de setor de antes de hoje: $VELHAS"; [ "$VELHAS" = 0 ] && echo "SETORES DE HOJE: OK" || echo "ATENÇÃO: SETORES VELHOS NA BUILD"
# LEI 02/12 (lote 01/12, item 10): nenhum "_colisor" de objeto desligado no núcleo da build (parede invisível da b20)
bash "$R/tools/pedidos_2026-12-01/10_colisao_fantasma/conferir_colisor_fantasma.sh" || exit 1
