#!/bin/bash
# uso: foto.sh 'json' saida.png  -> tira as fotos e monta a folha (2 colunas)
cd "/d/Pipa Verse/Pipa-Verse/tools"
echo "$1" > malha/unity/fotos.json
timeout 200 bash rs.sh grd_off.cs 120 >/dev/null 2>&1   # GRD no editor guarda a cena velha: foto sem ele, e religa
timeout 600 bash rs.sh fotos_alvo.cs 500 2>&1 | grep -o '"result":"[^"]*"\|errorDetails":"[^"]\{0,200\}'
timeout 200 bash rs.sh grd_on.cs 120 2>&1 | grep -o '"result":"GRD [A-Za-z]*"' 
python - "$1" "$2" <<'PY'
import json,sys
from PIL import Image
v=json.loads(sys.argv[1]); ns=[x['n'] for x in v]; c=2 if len(ns)>1 else 1; r=(len(ns)+c-1)//c
F=Image.new('RGB',(800*c,500*r))
for i,n in enumerate(ns):
    try: F.paste(Image.open(f'malha/qa_unity/{n}.png').resize((800,500)),((i%c)*800,(i//c)*500))
    except Exception as e: print(n,e)
F.save('malha/qa_unity/'+sys.argv[2])
PY
