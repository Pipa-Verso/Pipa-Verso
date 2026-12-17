#!/bin/bash
# nevoa_altura RODADA 6 — FASE A: aplica (só fora do Play, com a trava do Unity JÁ pega pelo coordenador), compila e confere error CS;
# desfaz sozinho se o erro for destes arquivos. Parte do arquivo ATUAL em Assets (rodada 1 já aplicada 13/11 12:26), edição pontual (patch.py):
#  - Scripts/Mundo/Horizonte.cs: NaAltura passa a abrir 1/sen(16°) ≈ 3,6 m de corte por metro de câmera acima de 25 m (teto 420/115 = o corte
#    da Média na rua); até 25 m IDÊNTICO. Corte, névoa (LimitarFim) e anel médio do streaming (StreamingSetores.cs:409 já chama NaAltura) sobem juntos.
#  - Scripts/Mundo/JanelasNoite.cs:241 (1 linha): na Baixa as janelas acesas iam só até Medio+20 = 130 m; agora NaAltura(Medio, y da câmera)+20
#    (na rua igual; do telhado à noite as janelas da cidade acendem até onde o médio vai).
# Uso: bash agentes_12-11/nevoa_altura/rodada6/aplicar.sh
set -u
R="D:/Pipa Verse/Pipa-Verse"; M="$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo"
P="$R/tools/agentes_12-11/nevoa_altura/rodada6"; TV="$R/tools/agentes_12-11/travas"; ARQS="Horizonte.cs JanelasNoite.cs"
cd "$R/tools" || exit 1
soltar() { for f in $ARQS; do [[ -f "$TV/$f/nevoa_altura" ]] && rm -f "$TV/$f/nevoa_altura" && rmdir "$TV/$f" 2>/dev/null; done; }
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]] || { echo "PARADO: editor em Play/compilando (nada gravado)"; exit 1; }
mkdir -p "$TV"
for f in $ARQS; do mkdir "$TV/$f" 2>/dev/null || { echo "PARADO: trava de $f com outro agente ($(ls "$TV/$f" 2>/dev/null))"; soltar; exit 1; }; echo "nevoa_altura r6 $(date +%H:%M)" > "$TV/$f/nevoa_altura"; done
# cópia do disco NA HORA de aplicar (é dela que o desfazer volta)
for f in $ARQS; do cp "$M/$f" "$P/antes/${f%.cs}_no_aplicar.cs"; done
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "PARADO: entrou em Play"; soltar; exit 1; }
PYTHONIOENCODING=utf-8 python "$P/patch.py" "$M"; ok=$?
soltar
[[ $ok == 2 ]] && { echo "JÁ ESTAVA APLICADO — nada gravado"; exit 0; }
[[ $ok == 0 ]] || { echo "PARADO: patch falhou (nada gravado)"; exit 1; }
date "+%d/%m %H:%M" > "$P/aplicado_em.txt"
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n0=$(wc -l < "$L")
bash rs.sh estado.cs 120 | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'     # estado.cs faz o Refresh
for i in $(seq 1 36); do r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"compilando=False"* ]] && break; sleep 5; done
echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
erros=$(tail -n +$n0 "$L" | grep "error CS" | sort -u)
echo "erros CS: $(echo -n "$erros" | grep -c 'error CS')"; [[ -n "$erros" ]] && echo "$erros" | head -20
if echo "$erros" | grep -q "Horizonte\|JanelasNoite\|NaAltura\|ANGULO_CHAO\|TETO_ALTURA"; then
  echo "ERRO NOSSO → DESFAZENDO"
  r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "AVISO: em Play, desfaça à mão depois: cp rodada6/antes/*_no_aplicar.cs"; exit 1; }
  for f in $ARQS; do mkdir "$TV/$f" 2>/dev/null; cp "$P/antes/${f%.cs}_no_aplicar.cs" "$M/$f"; rm -f "$TV/$f/nevoa_altura"; rmdir "$TV/$f" 2>/dev/null; done
  n1=$(wc -l < "$L"); bash rs.sh estado.cs 120 >/dev/null
  for i in $(seq 1 36); do r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"compilando=False"* ]] && break; sleep 5; done
  echo "desfeito; erros CS depois de desfazer: $(tail -n +$n1 "$L" | grep -c 'error CS')"; exit 1
fi
[[ -n "$erros" ]] && echo "AVISO: há error CS de OUTRO arquivo (não é deste tópico) — conferir o dono"
echo "APLICADO $(cat "$P/aplicado_em.txt") — prova no Play da cidade: bash agentes_12-11/nevoa_altura/rodada6/prova.sh"
