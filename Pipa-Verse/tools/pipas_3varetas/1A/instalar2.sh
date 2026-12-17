#!/bin/bash
# 1A v2 (11/11 tarde, ordem do Eduardo: só a quadrada brasileira, rabiola em todas, sorteia tudo) — instala as cópias de
# tools/pipas_3varetas/1A/unity2 no Assets. Só roda com o editor FORA do Play e a trava livre; pega e solta a trava; confere
# 0 error CS nas linhas novas do Editor.log; se quebrar, desfaz na hora. Depois mede e fotografa em modo de edição.
# Uso: bash "D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1A/instalar2.sh"
T="D:/Pipa Verse/Pipa-Verse/tools"; B="$T/pipas_3varetas/1A"; S="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
ARQS="PipasModelos.cs Demo/Missao.cs JogoCapitulo2Desafio.cs Rival.cs Pipa.cs"
cd "$T" || exit 1

# 1) Nada mudou no Assets desde a cópia antes2? (outra sessão gravou = refazer o merge com v2_aplicar.py, nunca sobrescrever)
for f in $ARQS; do cmp -s "$S/Scripts/$f" "$B/antes2/$(basename $f)" || { echo "MUDOU no Assets desde antes2: $f -> copie o atual para antes2 e rode v2_aplicar.py"; exit 2; }; done

# 2) trava (falhou = outro usando; não espera aqui)
mkdir .trava_unity 2>/dev/null || { echo "TRAVA OCUPADA: $(cat .trava_unity/dono.txt 2>/dev/null)"; exit 3; }
echo "1A-pipas-npc v2 (quadrada/sorteio/rabiola) $(date)" > .trava_unity/dono.txt
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity"; echo "SOLTEI $(date)"; }
desfazer() {
  for f in $ARQS; do cp "$B/antes2/$(basename $f)" "$S/Scripts/$f"; done
  cp "$B/antes2/npc_distribuicao.json" "$S/Resources/PipasModelos/npc_distribuicao.json"
  bash rs.sh estado.cs 50 >/dev/null; echo DESFEITO
}

# 3) fora do Play, no mesmo comando da cópia
r=$(bash rs.sh so_play.cs 50); echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
[[ "$r" == *"play=False"* && "$r" == *"compilando=False"* ]] || { echo "EDITOR EM PLAY/COMPILANDO: não instalei"; soltar; exit 1; }
n0=$(wc -l < "$LOG")
for f in $ARQS; do cp "$B/unity2/Scripts/$f" "$S/Scripts/$f"; done
cp "$B/unity2/Resources/PipasModelos/npc_distribuicao.json" "$S/Resources/PipasModelos/npc_distribuicao.json"
echo "copiado $(date)"

# 4) compilar e conferir
sleep 5
for i in $(seq 1 40); do r=$(bash rs.sh estado.cs 50); [[ "$r" == *"compilando=False"* ]] && break; sleep 5; done
sleep 3
for i in $(seq 1 30); do r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"compilando=False"* ]] && break; sleep 5; done
erros=$(tail -n +$((n0+1)) "$LOG" | grep "error CS")
if [ -n "$erros" ]; then echo "ERROS:"; echo "$erros" | sort -u | head -20; desfazer; soltar; exit 1; fi
echo "0 error CS (linhas novas do log: $(( $(wc -l < "$LOG") - n0 )))"

# 5) medir e fotografar (modo de edição, cena de prévia: não grava cena nem asset)
sed "s#@ARG@#foto#g" ue/rs/pipas3v_medir2.cs > ue/rs/pipas3v_medir2_foto.cs
bash rs.sh pipas3v_medir2_foto.cs 200 | python -c "import sys,json
for l in sys.stdin:
  p=l.rstrip().split('\t')
  if len(p)>2 and p[0]=='run_script':
    try:
      d=json.loads(p[2]); print(d.get('result') or d)
    except Exception: print(l.rstrip())
  else: print(l.rstrip())" | tee "$B/medicao_v2.txt"
soltar
