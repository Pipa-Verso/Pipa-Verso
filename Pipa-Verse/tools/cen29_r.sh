#!/bin/bash
# cen29_r.sh script.cs timeout [saida.txt] -> roda e imprime o result legível
cd "D:/Pipa Verse/Pipa-Verse/tools"
r=$(timeout 60 bash rs.sh so_play.cs 40 | grep -o "play=[A-Za-z]* compilando=[A-Za-z]*"); case "$r" in *play=False*compilando=False*) ;; *) echo "NAO RODEI (Unity: $r)"; exit 1;; esac
timeout $(( $2 + 30 )) bash rs.sh "$1" "$2" > /tmp/cen29_raw_$$.txt 2>&1
PYTHONIOENCODING=utf-8 python - "$3" /tmp/cen29_raw_$$.txt <<'P'
import sys,re,json
s=open(sys.argv[2],encoding='utf-8',errors='replace').read()
m=re.search(r'(\{"diagnostics".*\})\t',s)
if not m: print(s[-1500:]); sys.exit()
d=json.loads(m.group(1))
out=d.get('result') or (d.get('error','')+' '+json.dumps(d.get('diagnostics'),ensure_ascii=False)[:1500])
if sys.argv[1]: open(sys.argv[1],'w',encoding='utf-8').write(out)
print(out)
P
rm -f /tmp/cen29_raw_$$.txt
