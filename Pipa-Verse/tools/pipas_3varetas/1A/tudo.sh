#!/bin/bash
# 1A: pega a trava, instala, espera compilar, confere error CS (só linhas novas do log), mede e fotografa, solta a trava.
T="D:/Pipa Verse/Pipa-Verse/tools"; B="$T/pipas_3varetas/1A"; LOG="$LOCALAPPDATA/Unity/Editor/Editor.log"
cd "$T" || exit 1
ok=0; for i in $(seq 1 1800); do if mkdir .trava_unity 2>/dev/null; then ok=1; break; fi; sleep 1; done
[ $ok = 1 ] || { echo "NAO_PEGUEI $(cat .trava_unity/dono.txt 2>/dev/null)"; exit 1; }
echo "1A-pipas-npc (distribuição pipas NPC) $(date)" > .trava_unity/dono.txt; echo "PEGUEI $(date)"
soltar() { rm -f "$T/.trava_unity/dono.txt"; rmdir "$T/.trava_unity"; echo "SOLTEI $(date)"; }
n0=$(wc -l < "$LOG")
bash "$B/instalar.sh" || { echo FALHOU_INSTALAR; soltar; exit 1; }
sleep 5
for i in $(seq 1 40); do r=$(bash rs.sh estado.cs 50); [[ "$r" == *"compilando=False"* ]] && break; sleep 5; done
sleep 3
for i in $(seq 1 30); do r=$(bash rs.sh so_play.cs 50); [[ "$r" == *"compilando=False"* ]] && break; sleep 5; done
echo "$r" | grep -o 'play=[A-Za-z]* compilando=[A-Za-z]*'
erros=$(tail -n +$((n0+1)) "$LOG" | grep "error CS")
if [ -n "$erros" ]; then echo "ERROS:"; echo "$erros" | sort -u | head -20; bash "$B/desfazer.sh"; bash rs.sh estado.cs 50 >/dev/null; soltar; exit 1; fi
echo "0 error CS (linhas novas do log: $(( $(wc -l < "$LOG") - n0 )))"
sed "s#@ARG@#foto#g" ue/rs/pipas3v_medir.cs > ue/rs/pipas3v_medir_foto.cs
bash rs.sh pipas3v_medir_foto.cs 200 | python -c "import sys,json
for l in sys.stdin:
  if 'run_script' in l:
    p=l.split('\t');
    try: d=json.loads(p[2]); print(d.get('result') or d)
    except Exception: print(l)
  else: print(l.rstrip())"
soltar
