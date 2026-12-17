#!/bin/bash
echo "ROTEIRO ANTIGO BLOQUEADO (25/11): commita o índice inteiro (git commit sem -- <caminhos>). Use vaga_P04_PELE_BRACO_5/6.sh"; exit 1
# Vaga P04_PELE_BRACO_4 (teto 20 min do editor pronto). Ordem: CONFERÊNCIA → braço → laço → fora da malha → pegada.
# Cada item: aplica antes do Unity abrir; mede; imprime "MEDIU n quadros"; 0 medida = "SEM MEDIDA" (repete 1 vez; se ainda 0, o item
# não é julgado — a correção sai do jogo por não estar provada, com o motivo "sem medida", não "reprovado").
#   braço  = aplicar9 (fica se pele 0 / 0 junta fora)     laço + fora da malha = aplicar10 + aplicar12 (ficam se os DOIS passarem)
#   pegada = aplicar11 (fica se folga 1–8 mm, 0 dentro)
# CONFERÊNCIA (primeiros ~60 s de Play): jogador na Pracinha; p07_corpos; 2 crianças de cada corpo, voando, corpo montado, a ≤ 45 m;
# a criança do laço (Arthur, ou a 1ª escolhida) achada; medida de 10 s com ≥ 1 quadro. Falhou qualquer uma → ABORTA na hora (desfaz,
# fecha, commit "ABORTADA na conferência: motivo").
# SIMULA=1: roda o roteiro inteiro SEM Unity, com as respostas gravadas das vagas B8/B9/B10 (sim_unity.sh); SIM_FALHA=nome_vazio|
# corpo|voando|zero|laco_sem_crianca|braco_zero testa os caminhos de falha. No simulador nada é gravado em Assets, nem commit, nem trava.
T="D:/Pipa Verse/Pipa-Verse/tools"; P="$T/pedidos_2026-11-23/p07_pipas_fio"; R="$T/ue/rs"; cd "$T" || exit 1
M="$P/medidas"; [ "$SIMULA" = 1 ] && { M="$P/medidas/sim_saida"; rm -rf "$M"; mkdir -p "$M"; }
log() { echo "$*" | tee -a "$M/b11_log.txt"; }
res() { grep -o '"result":"[^"]*"' | sed 's/\\r\\n/\n/g'; }
if [ "$SIMULA" = 1 ]; then rs() { bash "$P/sim_unity.sh" "$@"; }; else rs() { bash rs.sh "$@"; }; fi
py() { if [ "$SIMULA" = 1 ]; then (cd "$P" && PYTHONIOENCODING=utf-8 python "$@" --seco) | tee -a "$M/b11_md5.txt"; else (cd "$P" && PYTHONIOENCODING=utf-8 python "$@") | tee -a "$M/b11_md5.txt"; fi; }
trava_cod() { [ "$SIMULA" = 1 ] && return; for i in $(seq 1 30); do mkdir .trava_codigo 2>/dev/null && break; sleep 4; done; echo "P07 $1 — $(date '+%d/%m %H:%M')" > .trava_codigo/dono.txt; }
solta_cod() { [ "$SIMULA" = 1 ] && return; rm -f .trava_codigo/dono.txt; rmdir .trava_codigo 2>/dev/null; }
# FECHAMENTO da vaga P04_PELE_BRACO_4 (25/11 ~08:50, ordem do coordenador: teto DURO 08:54): o roteiro foi parado depois do
# braço; laço, fora da malha e pegada NÃO RODARAM (a correção deles sai por não estar provada; o braço fica se passou).
U6="$T/../PipaVerse-Unity63/Assets/PipaVerse"
ORIG=("$U6/Resources/AnimacoesJogadorGenies/pipa_parado.anim" "$U6/Resources/AnimacoesJogadorGenies/puxar_linha.anim" "$U6/Resources/pose_empinar_lados.json" "$U6/Scripts/Jogador.cs" "$U6/Scripts/Avatar/DigoNovoVisual.cs")
compilar() { for i in $(seq 1 40); do rs p07_compilar.cs 30 2>&1 | grep -q 'compilando=False' && break; sleep 8; done; rs p07_compilar.cs 30 | res; }
ABORTA=""
OK=1; AJ=""
  touch "$P/guarda_fim"; rs parar_play.cs 30 | res
  for i in $(seq 1 30); do rs so_play.cs 20 2>&1 | grep -q 'play=False' && break; sleep 4; done
  [ "$SIMULA" != 1 ] && (cd "$P" && bash save.sh devolver)

{ [ -n "$ABORTA" ] && echo "VAGA ABORTADA: $ABORTA"; PYTHONIOENCODING=utf-8 python "$P/braco_tabela4.py" "$M"; } | tee "$M/b11_tabela.txt"
# ===================== decisão por item =====================
trava_cod desfaz
if [ -z "$ABORTA" ] && grep -q "^BRACO PASSOU" "$M/b11_tabela.txt"; then log "braço: FICA (aplicar9)"; else py aplicar9.py --desfazer; log "braço: desfeito ($(grep -m1 -E '^BRACO (PASSOU|NÃO|SEM)' "$M/b11_tabela.txt"))"; fi
if [ -z "$ABORTA" ] && grep -q "^LACO PASSOU" "$M/b11_tabela.txt" && grep -q "^FORA PASSOU" "$M/b11_tabela.txt"; then log "laço + fora da malha: FICAM (aplicar12 + aplicar10)"
else py aplicar12.py --desfazer; py aplicar10.py --desfazer; log "laço + fora: desfeitos ($(grep -m1 -E '^LACO (PASSOU|NÃO|SEM)' "$M/b11_tabela.txt"); $(grep -m1 -E '^FORA (PASSOU|NÃO|SEM)' "$M/b11_tabela.txt"))"; fi
if [ -z "$ABORTA" ] && grep -q "^PEGADA PASSOU" "$M/b11_tabela.txt" && [ -n "$AJ" ]; then V=$(echo "$AJ" | awk -F'|' '{printf "%sf, %sf, %sf", $1, $2, $3}'); py aplicar11.py --valor="$V"; log "pegada: FICA ($V)"
else py aplicar11.py --desfazer; log "pegada: desfeita ($(grep -m1 -E '^PEGADA (PASSOU|NÃO|SEM)' "$M/b11_tabela.txt"))"; fi
solta_cod
compilar | tee -a "$M/b11_tabela.txt"
{ echo "originais no fim:"; md5sum "${ORIG[@]}"; } >> "$M/b11_md5.txt"
if [ "$SIMULA" = 1 ]; then log "SIMULADO: fim (nada gravado em Assets, sem commit)"; exit 0; fi
cd "D:/Pipa Verse/Pipa-Verse"
git diff --quiet PipaVerse-Unity63/ProjectSettings/QualitySettings.asset || git checkout -- PipaVerse-Unity63/ProjectSettings/QualitySettings.asset
U=$(powershell -NoProfile -Command "(Get-Process Unity -ErrorAction SilentlyContinue | Sort WorkingSet64 -Desc | Select -First 1).Id"); [ -n "$U" ] && taskkill //PID $U //T //F
for f in Resources/AnimacoesJogadorGenies/pipa_parado_npc.anim Resources/AnimacoesJogadorGenies/puxar_linha_npc.anim Resources/pose_empinar_lados_npc.json Scripts/ClipesPipaNpc.cs Scripts/Personagem.cs Scripts/PoseCalculadaGenies.cs Scripts/Demo/Missao.cs Scripts/Demo/PersonagemMovel.cs Scripts/Rival.cs Scripts/CarretelNaMao.cs; do
  git add -A -- "PipaVerse-Unity63/Assets/PipaVerse/$f" "PipaVerse-Unity63/Assets/PipaVerse/$f.meta" 2>/dev/null; done
git add -- "$M"/b11_* "$M"/corpos.txt "$M/b10_rodada" "$P/antes" "$P/vaga_P04_PELE_BRACO_4.sh" tools/ue/rs/p07_*.cs 2>/dev/null
for p in CRU9 BASE9 PUX9 LACO9 FORA9 CONF9; do git add -- "$M"/${p}* 2>/dev/null; done
git add -- production/qa/evidence/pedidos_2026-11-23/p07_pipas_fio/ 2>/dev/null
RES=$(grep -h "^braço:\|^laço + fora\|^pegada:" "$M/b11_log.txt" | tr '\n' ' ')
git -c user.name="iMagik367" -c user.email="imagikstudiosproducoes@gmail.com" commit -q -m "test(npc): vaga P04_PELE_BRACO_4 — o que aconteceu: ${ABORTA:+ABORTADA na conferência: $ABORTA; }$RES

Task: P04_PELE_BRACO / P07

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>" || echo "COMMIT FALHOU"
cd "$T"; rm -f .trava_unity/dono.txt; rmdir .trava_unity 2>/dev/null
python -c "p=r'D:/Pipa Verse/Pipa-Verse/tools/.fila_unity.txt'; L=[l for l in open(p,encoding='utf-8').read().splitlines() if l.strip() and not l.strip().startswith('P04_PELE_BRACO_4')]; open(p,'w',encoding='utf-8').write('\n'.join(L)+'\n')"
echo "FIM_B11 tempo $(( $(date +%s) - INICIO )) s"
