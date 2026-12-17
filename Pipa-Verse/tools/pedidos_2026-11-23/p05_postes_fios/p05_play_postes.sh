#!/bin/bash
# P05 (25/11) — P05_FOTO_POSTES: prova cabo × isolador no Play por setores, 3 postes (rua Poste_RE_0826, praça Poste_RE_0654, ramal de
# casa Poste_51), de PERTO (3–6 m, câmera de lado, nada na frente) e como o jogador vê (de baixo). Script de fotos: tools/ue/rs/p05_fotos_isolador.cs.
# Regras de 25/11: quem chama JÁ tem a trava; editor RECÉM-ABERTO (este roteiro fecha e reabre); >= 10 GB livres com o editor aberto
# antes do Play; guarda 6,5 GB livres a cada 5 s e Play <= 4 min; Editor.log tem de dizer "derivados em dia" + "em pedaços" (se disser
# "cidade inteira", sai do Play na hora e para); setor pode levar > 60 s: o script de fotos espera o poste e o cabo-alvo (até 150 s);
# save do Eduardo copiado/devolvido (cmp); QualitySettings restaurado; commit SÓ pelos caminhos das fotos e do log (git commit -- ...).
# Ensaio a seco: SECO=1 bash p05_play_postes.sh  (não abre o Unity: confere arquivos, scripts, memória, save, trava e o comando de commit).
R="D:/Pipa Verse/Pipa-Verse"; T="$R/tools"; RS="$T/ue/rs"; P="$T/pedidos_2026-11-23/p05_postes_fios"; M="$P/medidas"
EV="$R/production/qa/evidence/pedidos_2026-11-23/p05_postes_fios"; PRE="${PRE:-isolador2}"; FOTOS_CS="${FOTOS_CS:-p05_fotos_isolador.cs}"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save"; LOGU="$(cygpath -m "$USERPROFILE")/AppData/Local/Unity/Editor/Editor.log"
UNITY="C:/Program Files/Unity/Hub/Editor/6000.3.25f1/Editor/Unity.exe"
cd "$T"
livre() { powershell -NoProfile -c "'{0:N2}' -f ((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB)" | tr ',' '.'; }
rs() { timeout $(( ${2:-60} + 40 )) bash rs.sh "$1" "${2:-60}" 2>&1 | grep -o '"result":"[^"]*"\|"error":"[^"]*"' | head -3; }
rsa() { sed "s#@ARG@#$2#g" "$RS/$1" > "$RS/p05tmp_$1"; rs "p05tmp_$1" "${3:-60}"; }
fechar_ed() { powershell -NoProfile -c "Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' } | %{ \$_.CloseMainWindow() | Out-Null; \$_.WaitForExit(90000) | Out-Null }"; }
fora() { powershell -NoProfile -c "\$p=Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' }; if(\$p){'privado {0:N0} MB, working set {1:N0} MB' -f (\$p.PrivateMemorySize64/1MB), (\$p.WorkingSet64/1MB)}else{'sem Unity'}"; }
A="$(git -C "$R" log -1 --format=%an)"; E="$(git -C "$R" log -1 --format=%ae)"
# ---------- conferências antes (valem também no ensaio a seco)
DONO="$(cat "$T/.trava_unity/dono.txt" 2>/dev/null)"; echo "trava: ${DONO:-livre}"; case "$DONO" in P05*) ;; *) echo "a trava não é do P05"; [ -z "$SECO" ] && exit 3;; esac
[ -f "$T/.PARAR_MEMORIA" ] && { echo "PARAR_MEMORIA"; exit 3; }
for f in "$RS/$FOTOS_CS" "$RS/p05_prova.cs" "$RS/p05_estado_cidade.cs" "$RS/p10_mem.cs" "$RS/so_play.cs" "$RS/play_on.cs" "$RS/parar_play.cs" "$RS/db_entrar_cidade.cs" "$RS/db_modo_livre.cs" "$RS/continuar_sem_gravar.cs" "$RS/sem_gravar.cs" "$RS/com_gravar.cs" "$RS/fundo_on.cs" "$RS/p05_qualidade.cs" "$P/save/jogador.json"; do
  [ -f "$f" ] || { echo "FALTA $f"; exit 5; }; done; echo "arquivos: ok"
grep -q $'\r' "$RS/$FOTOS_CS" && { echo "$FOTOS_CS tem \\r"; exit 5; }
cmp -s "$SAVE/jogador.json" "$P/save/jogador.json" && echo "save do Eduardo = cópia ($(md5sum "$SAVE/jogador.json" | cut -c1-8))" || { echo "save diferente da cópia: paro"; exit 3; }
echo "livre agora: $(livre) GB"
if [ -n "$SECO" ]; then
  echo "SECO: commit seria: git -c user.name=$A -c user.email=$E commit -m ... -- $EV/${PRE}_*.png $M/${PRE}_fotos_log.txt $M/postes_play_saida.txt"
  echo "SECO: ensaio terminado (não abri o Unity)"; exit 0; fi
# ---------- editor recém-aberto
powershell -NoProfile -c "\$p=Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' }; if(\$p){ \$p.CloseMainWindow() | Out-Null; \$p.WaitForExit(90000) | Out-Null }"
powershell -NoProfile -c "Get-Process VBCSCompiler -EA SilentlyContinue | Stop-Process -Force"   # 26/11 03:35: compilador ocioso fora antes de abrir
l=$(livre); awk "BEGIN{exit !($l<19)}" && { echo "menos de 19 GB livres antes de ABRIR o editor ($l): paro (regra 26/11 05:50: ≥ 20, 19,x segue)"; exit 3; }; echo "livre antes de abrir: $l GB"
powershell -NoProfile -c "Start-Process -FilePath '$UNITY' -ArgumentList '-projectPath','\"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63\"'"
sleep 30; for i in $(seq 1 60); do rs so_play.cs 20 | grep -q "play=False compilando=False" && break; sleep 8; done
echo "editor pronto $(date +%T) | $(fora) | livre $(livre) GB | estado: $(rs p05_estado_cidade.cs 30)"
powershell -NoProfile -c "Get-CimInstance Win32_Process -Filter \"Name='Unity.exe'\" | ?{ \$_.CommandLine -like '*AssetImportWorker*' } | %{ Stop-Process -Id \$_.ProcessId -Force }"; echo "AssetImportWorker fechados (memória: 2 × 1,7 GB ociosos)"
EC=$(grep -a "error CS" "$LOGU" | sort -u); if [ -n "$EC" ]; then echo "error CS na compilação (paro antes do Play):"; echo "$EC" | head -5 | cut -c1-300
  powershell -NoProfile -c "Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' } | %{ \$_.CloseMainWindow() | Out-Null; \$_.WaitForExit(90000) | Out-Null }"; exit 7; fi
echo "compilação: 0 error CS"
if [ -n "$PRE_PLAY_CS" ]; then   # 26/11: passo de editor antes do Play (P05 picotado: materiais Cabo_* no shader novo); ERRO = fecha e para
  r=$(rsa "$PRE_PLAY_CS" "${PRE_PLAY_ARG:-aplicar}" 120); echo "antes do Play: $r"
  if [ -z "$r" ] || echo "$r" | grep -q "ERRO"; then powershell -NoProfile -c "Get-Process Unity -EA SilentlyContinue | ?{ \$_.MainWindowTitle -like '*PipaVerse-Unity63*' } | %{ \$_.CloseMainWindow() | Out-Null; \$_.WaitForExit(90000) | Out-Null }"; exit 6; fi
fi
l=$(livre); awk "BEGIN{exit !($l<12)}" && { echo "menos de 12 GB livres logo antes do play_on ($l): não entro no Play (regra 26/11 05:50)"; fechar_ed; exit 3; }
# ---------- Play com guarda
L0=$(wc -l < "$LOGU"); S="$M/play_postes"; rm -f "$S.estourou" "$M/${PRE}${CEL:+_$CEL}_fotos_log.txt"; touch "$S"; INI=$(date +%s)
( while [ -e "$S" ]; do l=$(livre); if awk "BEGIN{exit !($l<6.5)}" || [ $(( $(date +%s) - INI )) -gt 240 ]; then echo "GUARDA $(date +%T) livre=$l GB ($(( $(date +%s) - INI )) s)" | tee -a "$M/guarda.log"; touch "$S.estourou"; rs parar_play.cs 30 >/dev/null; break; fi; sleep 5; done ) & GP=$!
rs sem_gravar.cs 30 >/dev/null; rs play_on.cs 30 >/dev/null; sleep 15
for i in $(seq 1 20); do rs so_play.cs 20 | grep -q "play=True" && break; [ -e "$S.estourou" ] && break; sleep 5; done
CL=$(tail -n +$L0 "$LOGU" | grep -o '\[Cidade\] [^|]*' | head -1); echo "Console: $CL"
if ! echo "$CL" | grep -q "derivados em dia" || ! echo "$CL" | grep -q "em pedaços"; then echo "NÃO veio em pedaços: saio do Play e paro"; touch "$S.estourou"; fi
[ -e "$S.estourou" ] || { rs fundo_on.cs 30 >/dev/null; for i in $(seq 1 20); do [ -e "$S.estourou" ] && break; rs db_entrar_cidade.cs 40 | grep -q "jogo=True" && break; sleep 8; done; }
[ -e "$S.estourou" ] || { sleep 8; rs continuar_sem_gravar.cs 40 >/dev/null; sleep 10; rs db_modo_livre.cs 40 >/dev/null; rs p05_qualidade.cs 30 >/dev/null; }
[ -e "$S.estourou" ] || echo "fotos: $(rsa "$FOTOS_CS" "$PRE${CEL:+|$CEL}")"
while [ ! -e "$M/${PRE}${CEL:+_$CEL}_fotos_log.txt" ] && [ ! -e "$S.estourou" ]; do sleep 3; done
[ -e "$S.estourou" ] || echo "parado no último poste: $(rsa p05_prova.cs "postes_fim") | por fora: $(fora) | livre $(livre) GB"
rm -f "$S"; wait $GP 2>/dev/null
rs parar_play.cs 40 >/dev/null; for i in $(seq 1 20); do rs so_play.cs 20 | grep -q "play=False" && break; sleep 5; done; rs com_gravar.cs 30 >/dev/null
sleep 2; cat "$M/${PRE}${CEL:+_$CEL}_fotos_log.txt" 2>/dev/null
cmp "$SAVE/jogador.json" "$P/save/jogador.json" && echo "save IGUAL" || { cp -p "$P/save/jogador.json" "$SAVE/jogador.json"; cmp "$SAVE/jogador.json" "$P/save/jogador.json" && echo "save devolvido IGUAL"; }
git -C "$R" checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset
# ---------- commit SÓ pelos meus caminhos
F=$(ls "$EV"/${PRE}_*.png "$M/${PRE}${CEL:+_$CEL}_fotos_log.txt" "$M/postes_play_saida.txt" 2>/dev/null | sed "s#^$R/##")
[ -n "$F" ] && (cd "$R" && git add -- $F && git -c user.name="$A" -c user.email="$E" commit -q -m "${MSG:-test(pedidos-23-11): P05 fotos de Play cabo × isolador (rua, praça, ramal de casa)}" -m "Story: P05" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" -- $F && echo "commit $(git log -1 --format=%h)")
echo "== fim $(date +%T) ($(( $(date +%s) - INI )) s desde o Play)"
