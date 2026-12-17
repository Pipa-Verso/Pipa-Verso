# 06/12/2026 — BUILD RÁPIDA (Eduardo: "compila de novo sem regerar o mapa todo pra ir mais rápido"). Cópia do build_limpa.sh com:
#   - sem sincronizar.py (a cópia já tem a cidade de hoje, regerada pela compilação das 15:43) — só leva o WebMalhasVazias.cs;
#   - Unity roda PipaVerse.Web.WebMalhasVazias.WindowsSoBuildSemVazias: apaga os objetos de malha vazia de todas as cenas da cópia
#     e faz só o registro Addressables + build (WebOtimizar.WindowsSoBuild), sem refazer setores;
#   - mesmas conferências depois (relatório, GENIES, erro CS, setores de hoje, colisor fantasma, catálogo, smoke do .exe).
# 03/12/2026 — lote 03/12, item 03: "Fazer a compilação limpa do jogo para subir no servidor e baixar ele através do launcher."
# Base: tools/agentes_2026-11-12/build_o12/build20.sh (b20, Succeeded 01/12). Diferenças (= "limpa"):
#   1) a pasta Build/Windows da cópia é TIRADA do lugar antes de compilar (vira Build/Windows_b20_antes_limpa): o Unity grava numa
#      pasta vazia — sem os 2 bundles órfãos de 06/11 (2,4 GB fora do catálogo), sem conferir_*/teste_*.png/desempenho.txt;
#   2) depois da build: confere que TODO bundle do aa/ está no catálogo e que não há lixo de teste ao lado do .exe.
# NÃO RODAR antes de o coordenador criar o arquivo LIBERADO nesta pasta (LEI feedback-nunca-compilar-com-pendencia: itens 01 e 02
# do lote 03/12 prontos e aprovados). Chamado por rodar_build_limpa.sh (que antes refaz a lista de dependências com o editor aberto).
set -o pipefail
R="D:/Pipa Verse/Pipa-Verse"; P="$R/tools/pedidos_2026-12-04/build_perfeita"
W="D:/Pipa Verse/PipaVerse-Web"; B="$W/Build/Windows"; VELHA="$W/Build/Windows_0612_completa"
EV="$R/production/qa/evidence/build-2026-12-06"; mkdir -p "$EV"
# 06/12 (Eduardo: "quero que a próxima compilação seja perfeita"): só compila depois da análise de todos os logs da completa.
# Liberação: criar tools/pedidos_2026-12-06/compilar/LIBERADO_RAPIDA (o coordenador cria após a análise e as correções).
echo "$(date +%T) esperando a análise dos logs (LIBERADO_RAPIDA)"; until [ -f "$R/tools/pedidos_2026-12-06/compilar/LIBERADO_RAPIDA" ]; do sleep 15; done; echo "$(date +%T) liberada"
if tasklist | grep -q PipaVerse.exe; then echo "$(date +%T) JOGO ABERTO — feche para compilar"; while tasklist | grep -q PipaVerse.exe; do sleep 10; done; fi
mkdir "$R/tools/.trava_unity_web" || { echo "BUILD FALHOU: trava da cópia web ocupada ($(cat "$R/tools/.trava_unity_web/dono.txt" 2>/dev/null))"; exit 1; }
echo "item 03 lote 03/12 build limpa $(date +%d/%m\ %H:%M)" > "$R/tools/.trava_unity_web/dono.txt"
solta() { rm -f "$R/tools/.trava_unity_web/dono.txt"; rmdir "$R/tools/.trava_unity_web"; }
C115=$(grep -c "^--- !u!115 " "$R/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"); echo "blocos 115 na cena: $C115"; [ "$C115" = 0 ] || { echo "BUILD FALHOU: bloco 115"; solta; exit 1; }
LIVRE=$(df -BG --output=avail /d | tail -1 | tr -dc 0-9); echo "D: livre ${LIVRE} GB"; [ "$LIVRE" -ge 30 ] || { echo "BUILD FALHOU: disco"; solta; exit 1; }
echo "$(date +%T) levando WebMalhasVazias.cs para a cópia (sem sincronizar o resto)"
cp -p "$R/tools/web/WebMalhasVazias.cs" "$W/Assets/WebOtimizar/Editor/WebMalhasVazias.cs" || { echo "BUILD FALHOU: cópia do script"; solta; exit 1; }
# prefabs das pipas da Web cujo .glb foi apagado no original: guardar e tirar (igual à b20)
PR="$W/Assets/PipaVerse/Resources/PipaRealista"; AP="$P/pipas_web_apagadas"; mkdir -p "$AP"
for p in "$PR"/*_LOD?.prefab "$PR"/*_Montagem.prefab "$PR"/Pipa_LOD?.prefab; do [ -f "$p" ] || continue; n=$(basename "$p" .prefab)
  [ -f "$R/PipaVerse-Unity63/Assets/PipaVerse/Resources/PipaRealista/$n.glb" ] && continue
  mv "$p" "$p.meta" "$AP/" 2>/dev/null; echo "pipa antiga tirada da cópia: $n"; done
# LIMPA: pasta de saída vazia (a b20 fica guardada ao lado até a nova passar nos testes; apagar só com o OK do Eduardo)
if [ -d "$B" ]; then [ -e "$VELHA" ] && { echo "BUILD FALHOU: $VELHA já existe (apague ou renomeie antes)"; solta; exit 1; }
  mv "$B" "$VELHA" || { echo "BUILD FALHOU: não consegui tirar a Build/Windows antiga do lugar"; solta; exit 1; }; echo "build antiga guardada em $VELHA"; fi
# 06/12/2026 (LEI sem regressão): toda correção entregue tem de estar na cópia, idêntica ao original
for f in Agua/Shaders/TerrenoMistura.shader Shaders/ChaoTerraGrama.shader Scripts/CameraRig.cs Scripts/Jogo.cs Scripts/UI/MetrosPipa.cs Scripts/Mundo/StreamingSetores.cs; do
  a=$(md5sum < "$R/PipaVerse-Unity63/Assets/PipaVerse/$f" | cut -c1-8); b=$(md5sum < "$W/Assets/PipaVerse/$f" 2>/dev/null | cut -c1-8)
  [ "$a" = "$b" ] && echo "na cópia, igual: $f" || { echo "BUILD FALHOU: $f diferente na cópia ($a x $b)"; solta; exit 1; }; done
LOG="$R/tools/web/unity_Windows.log"; rm -f "$LOG" "$R/tools/web/relatorio_build_windows.txt"   # nunca ler relatório velho
echo "$(date +%T) compilando (só apagar malhas vazias + registro + build, sem regerar o mapa)"
"C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -batchmode -quit -buildTarget Win64 -projectPath "$W" -executeMethod PipaVerse.Web.WebMalhasVazias.WindowsSoBuildSemVazias -logFile "$(cygpath -w "$LOG")"
UX=$?; echo "$(date +%T) Unity saiu com código $UX"; cp -p "$LOG" "$P/unity_Windows.log" 2>/dev/null
if [ $UX -ne 0 ] || [ ! -f "$R/tools/web/relatorio_build_windows.txt" ] || grep -a -q "^Crash!!!" "$LOG"; then echo "BUILD FALHOU: Unity caiu ou não gerou relatório (código $UX)"; grep -a -m1 -A3 "OUTPUTTING STACK TRACE" "$LOG" | tail -3; solta; echo "FIM"; exit 1; fi
grep -a -q "resultado Succeeded" "$R/tools/web/relatorio_build_windows.txt" || { echo "BUILD FALHOU:"; tail -5 "$R/tools/web/relatorio_build_windows.txt"; solta; echo "FIM"; exit 1; }
echo "$(date +%T) build: $(grep -a "resultado" "$R/tools/web/relatorio_build_windows.txt" | tail -1 | cut -c1-160) | erros CS: $(grep -a -c "error CS" "$LOG") | GENIES: $(grep -a -o "GENIES_PACOTE=[A-Za-z]*" "$LOG" | tail -1)"
head -1 "$R/tools/web/relatorio_malhas_vazias.txt" 2>/dev/null | sed "s/^/cópia: /"
grep -a -q "GENIES_PACOTE=True" "$LOG" && { echo "BUILD FALHOU: GENIES_PACOTE=True"; solta; echo "FIM"; exit 1; }
grep -a -q "GENIES_PACOTE=False" "$LOG" || { echo "BUILD FALHOU: linha GENIES_PACOTE=False não apareceu no log"; solta; echo "FIM"; exit 1; }
grep -a -q "error CS" "$LOG" && { echo "COMPILAÇÃO FALHOU"; grep -a "error CS" "$LOG" | head -8; solta; echo "FIM"; exit 1; }
solta
du -sh "$B" | cut -f1 | sed 's/^/tamanho da pasta Build\/Windows: /'
# LEI 26/11: setores de HOJE
SC="$W/Assets/WebGerado/Setores/Cenas"; VELHAS=$(find "$SC" -name "*.unity" ! -newermt "$(date '+%Y-%m-%d') 00:00" | wc -l)
echo "setores da cópia: $(ls "$SC" | grep -c '\.unity$') cenas; de antes de hoje: $VELHAS"; [ "$VELHAS" = 0 ] && echo "SETORES DE HOJE: OK" || { echo "BUILD FALHOU: SETORES VELHOS NA BUILD"; exit 1; }
# LEI 02/12 (lote 01/12, item 10): nenhum "_colisor" de objeto desligado no núcleo da build
bash "$R/tools/pedidos_2026-12-01/10_colisao_fantasma/conferir_colisor_fantasma.sh" || exit 1
# LIMPA: todo bundle tem de estar no catálogo; nada de teste ao lado do .exe
python - "$B" <<'EOF' || exit 1
import os, re, sys
b = sys.argv[1]; aa = os.path.join(b, 'PipaVerse_Data', 'StreamingAssets', 'aa'); cat = open(os.path.join(aa, 'catalog.bin'), 'rb').read()
d = os.path.join(aa, 'StandaloneWindows64'); fs = os.listdir(d)
orf = [f for f in fs if (m := re.search(r'_([0-9a-f]{32})\.bundle$', f)) and m.group(1).encode() not in cat]
lixo = [f for f in os.listdir(b) if re.match(r'(conferir|teste_|desempenho|memoria_|percurso)', f)]
print(f'bundles: {len(fs)}, fora do catálogo: {len(orf)}; lixo de teste ao lado do .exe: {len(lixo)}')
print('topo da build:', sorted(os.listdir(b)))
sys.exit(1 if orf or lixo else 0)
EOF
# 04/12/2026 (Eduardo: "no Unity tá bom, chega na compilação e tá tudo errado"): o JOGO COMPILADO roda sozinho (percurso curto, sem
# gravar o save) e a build é REPROVADA se o log dele tiver o que só quebra na build: shader sem suporte (grama sem textura do
# TerrenoMistura), câmera NaN, exceção de script.
SMK="$P/smoke_player.log"; rm -f "$SMK"
( cd "$B" && ./PipaVerse.exe -logFile "$(cygpath -w "$SMK")" -percurso-curto -screen-fullscreen 0 -screen-width 1600 -screen-height 900 ) &
for i in $(seq 1 180); do sleep 5; tasklist | grep -q PipaVerse.exe || break; done
tasklist | grep -q PipaVerse.exe && { echo "smoke: jogo ainda aberto após 15 min, fechando"; taskkill //IM PipaVerse.exe //F > /dev/null; }
rm -f "$B"/percurso.txt "$B"/desempenho.txt "$B"/memoria_resumo.txt
SH=$(grep -a "not supported on this GPU" "$SMK" | grep -v "DBufferClear" | sort -u)
NAN=$(grep -a -c "Input position is { NaN" "$SMK"); EXC=$(grep -a -E "^[A-Za-z.]*Exception" "$SMK" | sort | uniq -c | sort -rn | head -5)
echo "smoke do jogo compilado: shaders sem suporte: $(echo -n "$SH" | grep -c .) | câmera NaN: $NAN | exceções: $(echo -n "$EXC" | grep -c .) | cidade: $(grep -a -c 'ReeloCity' "$SMK") linhas"
[ -n "$SH" ] && echo "$SH"; [ -n "$EXC" ] && echo "$EXC"
grep -a -q "Percurso\] gravado" "$SMK" || { echo "BUILD REPROVADA: o percurso do jogo compilado não terminou (ver $SMK)"; exit 1; }
[ -z "$SH" ] && [ "$NAN" = 0 ] || { echo "BUILD REPROVADA: defeito que só aparece no jogo compilado (ver $SMK)"; exit 1; }
# 06/12 (análise dos logs): prova das correções no jogo compilado. O código novo do Hall escreve "[Hall] portas do Hall prontas"
# quando acha o Hall (só com o jogador a < 80 m). Se o percurso curto não passa no Hall, a prova é a rodada de fotos (c6_hall_porta,
# roteiro_c6.txt), cujo log tem que ter essa linha, e a foto com o "E entrar". O aviso antigo não existe mais e NÃO prova nada.
HALLOK=$(grep -a -c "portas do Hall prontas" "$SMK"); VAZ=$(grep -a -c "non-degenerate triangle" "$SMK")
echo "Hall achado no percurso: $HALLOK (0 = o percurso não passou no Hall; prova fica na rodada de fotos) | colisor sem triângulo: $VAZ (antes 73)"
echo "$(date +%T) FIM (build limpa OK)"
