# 06/12/2026 noite: cópia do build_limpa.sh com a conferência md5 de TODOS os arquivos das correções de 06/12 (lista_md5_noite.txt)
# 03/12/2026 — lote 03/12, item 03: "Fazer a compilação limpa do jogo para subir no servidor e baixar ele através do launcher."
# Base: tools/agentes_2026-11-12/build_o12/build20.sh (b20, Succeeded 01/12). Diferenças (= "limpa"):
#   1) a pasta Build/Windows da cópia é TIRADA do lugar antes de compilar (vira Build/Windows_b20_antes_limpa): o Unity grava numa
#      pasta vazia — sem os 2 bundles órfãos de 06/11 (2,4 GB fora do catálogo), sem conferir_*/teste_*.png/desempenho.txt;
#   2) depois da build: confere que TODO bundle do aa/ está no catálogo e que não há lixo de teste ao lado do .exe.
# NÃO RODAR antes de o coordenador criar o arquivo LIBERADO nesta pasta (LEI feedback-nunca-compilar-com-pendencia: itens 01 e 02
# do lote 03/12 prontos e aprovados). Chamado por rodar_build_limpa.sh (que antes refaz a lista de dependências com o editor aberto).
set -o pipefail
R="D:/Pipa Verse/Pipa-Verse"; P="$R/tools/pedidos_2026-12-04/build_perfeita"
W="D:/Pipa Verse/PipaVerse-Web"; B="$W/Build/Windows"; VELHA="$W/Build/Windows_antes_2026-12-12_$(date +%H%M)"
EV="$R/production/qa/evidence/build-2026-12-12"; mkdir -p "$EV"
[ -f "$P/LIBERADO" ] || { echo "BUILD FALHOU: falta $P/LIBERADO (itens 01 e 02 do lote 03/12 não liberados)"; exit 1; }
if tasklist | grep -q PipaVerse.exe; then echo "$(date +%T) JOGO ABERTO — feche para compilar"; while tasklist | grep -q PipaVerse.exe; do sleep 10; done; fi
mkdir "$R/tools/.trava_unity_web" || { echo "BUILD FALHOU: trava da cópia web ocupada ($(cat "$R/tools/.trava_unity_web/dono.txt" 2>/dev/null))"; exit 1; }
echo "pedido 11/12 19 itens + Otávio, build 12/12 $(date +%d/%m\ %H:%M)" > "$R/tools/.trava_unity_web/dono.txt"
solta() { rm -f "$R/tools/.trava_unity_web/dono.txt"; rmdir "$R/tools/.trava_unity_web"; }
# conferências antes (LEIS): bloco 115, disco ≥ 30 GB, ProjectSettings
C115=$(grep -c "^--- !u!115 " "$R/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity"); echo "blocos 115 na cena: $C115"; [ "$C115" = 0 ] || { echo "BUILD FALHOU: bloco 115"; solta; exit 1; }
LIVRE=$(df -BG --output=avail /d | tail -1 | tr -dc 0-9); echo "D: livre ${LIVRE} GB"; [ "$LIVRE" -ge 30 ] || { echo "BUILD FALHOU: disco"; solta; exit 1; }
# 06/12/2026 (LEI feedback-chao-colisao-exata): furo de chão = 0 antes de compilar (pares.py a 0,25 m², guardado por md5 da cena)
bash "$R/tools/web/conferir_furos.sh" || { echo "BUILD FALHOU: furo de chão (tools/web/furos/)"; solta; exit 1; }
( cd "$R"; git status --short PipaVerse-Unity63/ProjectSettings | sed 's/^/ProjectSettings mudado: /' )
echo "$(date +%T) sincronizando (só copia o que mudou; ProjectSettings da cópia guardadas e devolvidas)"
PSB="$P/ps_web_antes_sinc"; rm -rf "$PSB"; cp -rp "$W/ProjectSettings" "$PSB"
python "$R/tools/web/sincronizar.py" > "$P/sinc.log" 2>&1 || { echo "SINCRONIZAÇÃO FALHOU"; tail -15 "$P/sinc.log"; cp -rp "$PSB"/. "$W/ProjectSettings/"; solta; exit 1; }
cp -rp "$PSB"/. "$W/ProjectSettings/"; cp -p "$R/PipaVerse-Unity63/ProjectSettings/NavMeshAreas.asset" "$W/ProjectSettings/NavMeshAreas.asset"
for f in "$R"/PipaVerse-Unity63/ProjectSettings/*; do b=$(basename "$f"); diff -q --strip-trailing-cr "$f" "$W/ProjectSettings/$b" > /dev/null || echo "config própria da cópia mantida: $b"; done
grep -a -E "^(arquivos|copiados|pipeline|correções fixadas)" "$P/sinc.log"
( cd "$R/tools/pedidos_2026-11-29/i04_icone"; grep -q "083c5a1e6fcf41e7ad798ceb33cca296" "$W/ProjectSettings/ProjectSettings.asset" && echo "ícone já na cópia" || python aplicar.py --web ) || { echo "BUILD FALHOU: ícone na cópia"; solta; exit 1; }
# prefabs das pipas da Web cujo .glb foi apagado no original: guardar e tirar (igual à b20)
PR="$W/Assets/PipaVerse/Resources/PipaRealista"; AP="$P/pipas_web_apagadas"; mkdir -p "$AP"
for p in "$PR"/*_LOD?.prefab "$PR"/*_Montagem.prefab "$PR"/Pipa_LOD?.prefab; do [ -f "$p" ] || continue; n=$(basename "$p" .prefab)
  [ -f "$R/PipaVerse-Unity63/Assets/PipaVerse/Resources/PipaRealista/$n.glb" ] && continue
  mv "$p" "$p.meta" "$AP/" 2>/dev/null; echo "pipa antiga tirada da cópia: $n"; done
# LIMPA: pasta de saída vazia (a b20 fica guardada ao lado até a nova passar nos testes; apagar só com o OK do Eduardo)
if [ -d "$B" ]; then [ -e "$VELHA" ] && { echo "BUILD FALHOU: $VELHA já existe (apague ou renomeie antes)"; solta; exit 1; }
  mv "$B" "$VELHA" || { echo "BUILD FALHOU: não consegui tirar a Build/Windows antiga do lugar"; solta; exit 1; }; echo "build antiga guardada em $VELHA"; fi
# 06/12/2026 (LEI sem regressão): toda correção entregue tem de estar na cópia, idêntica ao original
# 07/12/2026 (Eduardo: "nada que tá no Unity fique de fora"): o que mudou no projeto e o sincronizar não levou (fora da dependencias.txt,
# que é de antes) vai para a cópia junto com o .meta e as dependências (faltando.py)
python -I "$R/tools/pedidos_2026-12-12/compilar/faltando.py" > /dev/null || { echo "BUILD FALHOU: faltando.py"; solta; exit 1; }
while read -r x || [ -n "$x" ]; do [ -n "$x" ] || continue; mkdir -p "$(dirname "$W/$x")"; cp -p "$R/PipaVerse-Unity63/$x" "$W/$x" && cp -p "$R/PipaVerse-Unity63/$x.meta" "$W/$x.meta" && echo "levado à cópia (novo): $x"; done < "$R/tools/pedidos_2026-12-12/compilar/copiar_extra.txt"
for f in Agua/Shaders/TerrenoMistura.shader Shaders/ChaoTerraGrama.shader $(tr -d $'' < "$R/tools/pedidos_2026-12-12/compilar/lista_md5_1212.txt"); do
  [ -f "$R/PipaVerse-Unity63/Assets/PipaVerse/$f" ] || { echo "BUILD FALHOU: $f não existe no projeto"; solta; exit 1; }; a=$(md5sum < "$R/PipaVerse-Unity63/Assets/PipaVerse/$f" | cut -c1-8); b=$(md5sum < "$W/Assets/PipaVerse/$f" 2>/dev/null | cut -c1-8)
  [ "$a" = "$b" ] && echo "na cópia, igual: $f" || { echo "BUILD FALHOU: $f diferente na cópia ($a x $b)"; solta; exit 1; }; done
LOG="$R/tools/web/unity_Windows.log"; rm -f "$LOG" "$R/tools/web/relatorio_build_windows.txt"   # nunca ler relatório velho
echo "$(date +%T) compilando (WebOtimizar.Windows completo: restaura a ReeloCity de hoje, otimiza e refaz os setores)"
"C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe" -batchmode -quit -buildTarget Win64 -projectPath "$W" -executeMethod PipaVerse.Web.WebOtimizar.Windows -logFile "$(cygpath -w "$LOG")"
UX=$?; echo "$(date +%T) Unity saiu com código $UX"; cp -p "$LOG" "$P/unity_Windows.log" 2>/dev/null
if [ $UX -ne 0 ] || [ ! -f "$R/tools/web/relatorio_build_windows.txt" ] || grep -a -q "^Crash!!!" "$LOG"; then echo "BUILD FALHOU: Unity caiu ou não gerou relatório (código $UX)"; grep -a -m1 -A3 "OUTPUTTING STACK TRACE" "$LOG" | tail -3; solta; echo "FIM"; exit 1; fi
grep -a -q "resultado Succeeded" "$R/tools/web/relatorio_build_windows.txt" || { echo "BUILD FALHOU:"; tail -5 "$R/tools/web/relatorio_build_windows.txt"; solta; echo "FIM"; exit 1; }
echo "$(date +%T) build: $(grep -a "resultado" "$R/tools/web/relatorio_build_windows.txt" | tail -1 | cut -c1-160) | erros CS: $(grep -a -c "error CS" "$LOG") | GENIES: $(grep -a -o "GENIES_PACOTE=[A-Za-z]*" "$LOG" | tail -1)"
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
echo "$(date +%T) FIM (build limpa OK)"
# 09/12/2026: mesmo formato da 1.1.18 (pasta Pipa-verse-<versão> + .rar ao lado)
NOVA="$W/Build/Pipa-verse-1.1.27"; [ -e "$NOVA" ] && { echo "BUILD FALHOU: $NOVA já existe"; exit 1; }
mv "$B" "$NOVA" || { echo "BUILD FALHOU: não renomeei Build/Windows"; exit 1; }
( cd "$W/Build" && "/c/Program Files/WinRAR/Rar.exe" a -r -m3 -idq "Pipa-verse-1.1.27.rar" "Pipa-verse-1.1.27" ) || { echo "BUILD FALHOU: rar"; exit 1; }
ls -la "$W/Build"; echo "$(date +%T) PRONTA 1.1.27"
# LEI substituído = apagado: a 1.1.26 sai depois que a 1.1.27 passou em tudo
rm -rf "$W/Build/Pipa-verse-1.1.26" "$W/Build/Pipa-verse-1.1.26.rar" && echo "build antiga 1.1.26 apagada"
for d in "$W"/Build/Windows_antes_2026-12-12_*; do [ -d "$d" ] && rm -rf "$d" && echo "apagada: $d"; done
ls -la "$W/Build"; echo "$(date +%T) TUDO PRONTO 1.1.27"
