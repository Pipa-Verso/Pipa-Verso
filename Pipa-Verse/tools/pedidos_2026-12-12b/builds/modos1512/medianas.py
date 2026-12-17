import statistics as st
from pathlib import Path
for v,n in [(2,12),(5,4)]:
 r=[l.split('|') for l in Path('redmi'+str(v)+'.txt').read_text().splitlines() if l.startswith('ReeloCity')][-n:]
 for k in [1,2,4,5,6,7,10,12,13,14,16]:
  a=[float(l[k].strip().split(' ')[0].split('/')[0].replace(',','.')) for l in r]
  print(v,k,min(a),st.median(a),max(a))
