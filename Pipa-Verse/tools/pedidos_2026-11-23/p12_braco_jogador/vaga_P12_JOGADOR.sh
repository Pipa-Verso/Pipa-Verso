#!/bin/bash
# Vaga P12_JOGADOR (teto 8 min de relógio). Braço do JOGADOR empinando: medir POR MALHA, antes × prévia, SEM gravar nada em Assets.
# Só roda quando a linha P12_JOGADOR for a 1ª de tools/.fila_unity.txt, a trava estiver livre e o Unity fechado.
#   bash vaga_P12_JOGADOR.sh [rótulo=JOG12] [graus=2,4]
# O que faz no Play (um setor, perfil leve do P07, save do Eduardo copiado antes e devolvido idêntico):
#   1) 30 s AO VIVO como está: pele (AvatarBase_*) e cada roupa em linhas separadas, esquerdo/direito, vértice visível, teste
#      cruzado pele do braço × tronco das roupas, juntas (limites da Biomecanica), mão esquerda → eixo do carretel.
#   2) VARREDURA dos 31 quadros da pose (0…30) com 0° e com cada "graus" a mais no ombro esquerdo (ossos postos e devolvidos
#      entre dois quadros; nada gravado).
#   3) 15 s AO VIVO com a prévia do maior "graus" (gancho no PlayerLoop, só durante a medida).
#   4) 8 fotos pela câmera do jogo: frente e costas a 3 m + zoom da axila de frente e de costas, antes × prévia (só salva com o
#      corpo ≥ 40 % da altura, alvo no quadro e vista livre; o resumo diz qual salvou).
# Saída: medidas/<rótulo>_resumo.txt, <rótulo>_serie.csv, fotos em production/qa/evidence/pedidos_2026-11-23/p12_braco_jogador/.
# NÃO aplica correção nenhuma: a pose do jogador só muda depois de o Eduardo aprovar no Blender (p12_aplicar.py recusa sem isso).
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/pedidos_2026-11-23/p12_braco_jogador"; R="$T/ue/rs"; M="$P/medidas"; cd "$T" || exit 1
ROT="${1:-JOG12}"; GRAUS="${2:-2,4}"
SAVE="$(cygpath -m "$USERPROFILE")/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json"; COPIA="$P/save/jogador_original.json"
U6="$T/../PipaVerse-Unity63/Assets/PipaVerse/Resources"
ORIG=("$U6/pose_empinar_lados.json" "$U6/pose_recolher_pipa.json" "$U6/AnimacoesJogadorGenies/pipa_parado.anim" "$U6/AnimacoesJogadorGenies/puxar_linha.anim" "$U6/AnimacoesJogadorGenies/recolher.anim")
res() { grep -o '"result":"[^"]*"' | sed 's/\\r\\n/\n/g'; }
livre() { powershell -NoProfile -Command "[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB,2)" | tr "," "."; }
[ -e .PARAR_MEMORIA ] && { echo "PARAR_MEMORIA: não abro nada"; exit 1; }
head -1 .fila_unity.txt | grep -q "^P12_JOGADOR" || { echo "P12_JOGADOR não é o 1º da fila"; exit 1; }
[ -d .trava_unity ] && { echo "trava ocupada: $(cat .trava_unity/dono.txt 2>/dev/null)"; exit 1; }
powershell -NoProfile -Command "if (Get-Process Unity -ErrorAction SilentlyContinue) { exit 1 }" || { echo "Unity aberto (de outra vaga?): não mexo"; exit 1; }
L=$(livre); awk "BEGIN{exit !($L >= 8)}" || { echo "memória livre $L GB (< 8): não abro o Unity"; exit 1; }
bash "$T/pedidos_2026-11-23/p07_pipas_fio/compila_seco.sh" rs "$P/p12_jogador_medir.cs" | tail -1 | grep -q "^0 erros" || { echo "o medidor não compila a seco: não abro o Unity"; exit 1; }
mkdir .trava_unity || exit 1; echo "P12 — JOGADOR (braço empinando, só medida) — $(date '+%d/%m %H:%M') (teto 8 min)" > .trava_unity/dono.txt
INICIO=$(date +%s); TETO=$((INICIO + 480)); resta() { echo $((TETO - $(date +%s))); }
mkdir -p "$M" "$P/save"; { echo "== vaga P12_JOGADOR $ROT graus=$GRAUS — $(date '+%d/%m %H:%M') — livre $L GB"; echo "originais antes:"; md5sum "${ORIG[@]}"; } > "$M/${ROT}_vaga.txt"
PLAY=0; FECHADO=0
fechar() {   # sempre: sair do Play, devolver o save, tirar o script temporário, fechar o Unity, soltar a trava e a linha da fila
  [ $FECHADO = 1 ] && return; FECHADO=1; touch "$P/guarda_fim"
  if [ $PLAY = 1 ]; then bash rs.sh parar_play.cs 30 | res; for i in $(seq 1 20); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=False' && break; sleep 4; done; fi
  if [ -e "$COPIA" ]; then cp -p "$COPIA" "$SAVE"; cmp "$SAVE" "$COPIA" && echo "save devolvido: cmp ok $(md5sum "$SAVE" | cut -c1-32)"; fi
  rm -f "$R/p12_jogador_medir_r.cs"
  { echo "originais no fim (têm de ser iguais):"; md5sum "${ORIG[@]}"; } >> "$M/${ROT}_vaga.txt"
  U=$(powershell -NoProfile -Command "(Get-Process Unity -ErrorAction SilentlyContinue | Sort WorkingSet64 -Desc | Select -First 1).Id"); [ -n "$U" ] && taskkill //PID $U //T //F
  (cd "D:/Pipa Verse/Pipa-Verse" && { git diff --quiet PipaVerse-Unity63/ProjectSettings/QualitySettings.asset || git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset; })
  rm -f .trava_unity/dono.txt; rmdir .trava_unity; sed -i '/^P12_JOGADOR/d' .fila_unity.txt
  echo "trava solta e linha P12_JOGADOR apagada da fila — $(date '+%H:%M:%S')" | tee -a "$M/${ROT}_vaga.txt"
}
trap fechar EXIT
guarda() {   # REGRAS 24/11: a cada 5 s; memória livre ≤ 6,5 GB ou .PARAR_MEMORIA = sair do Play
  rm -f "$P/guarda_fim"
  while [ ! -e "$P/guarda_fim" ]; do G=$(livre); echo "$(date +%H:%M:%S) livre=$G" >> "$M/${ROT}_guarda.log"
    if awk "BEGIN{exit !($G <= 6.5)}" || [ -e "$T/.PARAR_MEMORIA" ]; then echo "$(date +%H:%M:%S) GUARDA: livre $G GB — saindo do Play" >> "$M/${ROT}_guarda.log"; bash "$T/rs.sh" parar_play.cs 30 >/dev/null 2>&1; exit 1; fi
    sleep 5; done
}
powershell -NoProfile -Command "Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe' -ArgumentList '-projectPath','\"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\"','-force-d3d11'"
sleep 5; for i in $(seq 1 30); do [ "$(resta)" -lt 330 ] && break; bash rs.sh p07_compilar.cs 30 2>&1 | grep -q 'compilando=False' && break; sleep 8; done
bash rs.sh p07_compilar.cs 30 | res | tee -a "$M/${ROT}_vaga.txt"
if grep -q "erros_console=0" "$M/${ROT}_vaga.txt" && [ "$(resta)" -gt 240 ]; then
  cp -p "$SAVE" "$COPIA" && md5sum "$COPIA" | tee -a "$M/${ROT}_vaga.txt"
  guarda & PLAY=1
  bash rs.sh play_on.cs 30 | res
  for i in $(seq 1 20); do bash rs.sh so_play.cs 20 2>&1 | grep -q 'play=True' && break; sleep 5; done
  for i in $(seq 1 20); do [ "$(resta)" -lt 200 ] && break; bash rs.sh db_entrar_cidade.cs 30 2>&1 | grep -q 'jogo=True' && break; sleep 6; done
  bash rs.sh db_modo_livre.cs 30 | res; bash rs.sh p07_play_leve.cs 30 | res
  if [ "$(resta)" -gt 170 ]; then
    rm -f "$M/${ROT}_resumo.txt"; sed "s#@ARG@#$ROT|30|$GRAUS|1#" "$P/p12_jogador_medir.cs" > "$R/p12_jogador_medir_r.cs"
    bash rs.sh p12_jogador_medir_r.cs 60 | res | tee -a "$M/${ROT}_vaga.txt"
    while [ ! -e "$M/${ROT}_resumo.txt" ] && [ "$(resta)" -gt 25 ]; do sleep 3; done
    [ -e "$M/${ROT}_resumo.txt" ] && echo "resumo gravado em $(( $(date +%s) - INICIO )) s" | tee -a "$M/${ROT}_vaga.txt" || echo "TETO: a medida não terminou; sem resumo" | tee -a "$M/${ROT}_vaga.txt"
  else echo "TETO: sem tempo para a medida (Play demorou a entrar)" | tee -a "$M/${ROT}_vaga.txt"; fi
else echo "não entrei no Play (erros de console ou sem tempo)" | tee -a "$M/${ROT}_vaga.txt"; fi
fechar
cd "D:/Pipa Verse/Pipa-Verse" || exit 1
git add "tools/pedidos_2026-11-23/p12_braco_jogador/medidas/${ROT}_"* production/qa/evidence/pedidos_2026-11-23/p12_braco_jogador 2>/dev/null
N=$(ls production/qa/evidence/pedidos_2026-11-23/p12_braco_jogador/${ROT}_*.png 2>/dev/null | wc -l)
git -c user.name="$(git log -1 --format=%an)" -c user.email="$(git log -1 --format=%ae)" commit -q -m "test(p12): vaga P12_JOGADOR $ROT — braço do jogador empinando medido por malha (antes × prévia $GRAUS°), $N fotos; nada gravado em Assets

Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>" -- "tools/pedidos_2026-11-23/p12_braco_jogador/medidas" production/qa/evidence/pedidos_2026-11-23/p12_braco_jogador 2>&1 | tail -2
head -40 "$M/${ROT}_resumo.txt" 2>/dev/null
