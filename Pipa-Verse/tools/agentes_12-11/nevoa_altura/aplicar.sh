#!/bin/bash
# nevoa_altura FASE A: aplica (só fora do Play), compila e confere error CS; desfaz sozinho se o erro for destes arquivos.
# Uso (a partir de qualquer pasta, com a trava do Unity JÁ pega pelo coordenador): bash agentes_12-11/nevoa_altura/aplicar.sh
# Muda 2 arquivos por edição pontual (patch.py): Scripts/Mundo/Horizonte.cs (NaAltura/CorteRua/AlturaLigada; Corte sobe com a altura
# na Baixa) e Scripts/Mundo/StreamingSetores.cs (1 linha: medio = Horizonte.NaAltura(Medio, pc.y)).
set -u
R="D:/Pipa Verse/Pipa-Verse"; M="$R/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo"
P="$R/tools/agentes_12-11/nevoa_altura"; TV="$R/tools/agentes_12-11/travas"; ARQS="Horizonte.cs StreamingSetores.cs"
cd "$R/tools" || exit 1
soltar() { for f in $ARQS; do [[ -f "$TV/$f/nevoa_altura" ]] && rm -f "$TV/$f/nevoa_altura" && rmdir "$TV/$f" 2>/dev/null; done; }
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]] || { echo "PARADO: editor em Play/compilando (nada gravado)"; exit 1; }
mkdir -p "$TV"
for f in $ARQS; do mkdir "$TV/$f" 2>/dev/null || { echo "PARADO: trava de $f com outro agente ($(ls "$TV/$f" 2>/dev/null))"; soltar; exit 1; }; echo "nevoa_altura $(date +%H:%M)" > "$TV/$f/nevoa_altura"; done
# cópia do disco NA HORA de aplicar (é dela que o desfazer volta; antes/*.cs é a base da proposta)
for f in $ARQS; do cp "$M/$f" "$P/antes/${f%.cs}_no_aplicar.cs"; done
# confirma a condição de novo no MESMO passo da gravação (memória feedback-unity-nao-quebrar)
r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "PARADO: entrou em Play"; soltar; exit 1; }
python "$P/patch.py" "$M"; ok=$?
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
if echo "$erros" | grep -q "Horizonte\|StreamingSetores\|NaAltura\|CorteRua\|AlturaLigada"; then
  echo "ERRO NOSSO → DESFAZENDO"
  r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"play=False"* ]] || { echo "AVISO: em Play, desfaça à mão depois: cp antes/*_no_aplicar.cs"; exit 1; }
  for f in $ARQS; do mkdir "$TV/$f" 2>/dev/null; cp "$P/antes/${f%.cs}_no_aplicar.cs" "$M/$f"; rm -f "$TV/$f/nevoa_altura"; rmdir "$TV/$f" 2>/dev/null; done
  n1=$(wc -l < "$L"); bash rs.sh estado.cs 120 >/dev/null
  for i in $(seq 1 36); do r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"compilando=False"* ]] && break; sleep 5; done
  echo "desfeito; erros CS depois de desfazer: $(tail -n +$n1 "$L" | grep -c 'error CS')"; exit 1
fi
[[ -n "$erros" ]] && echo "AVISO: há error CS de OUTRO arquivo (não é deste tópico) — conferir o dono"
echo "APLICADO $(cat "$P/aplicado_em.txt") — rodar a prova no Play da cidade: bash agentes_12-11/nevoa_altura/prova.sh"
