#!/bin/bash
# rsr.sh arquivo.cs [timeout] -> igual rs.sh, imprime só o "result" com quebras de linha
bash "$(dirname "$0")/rs.sh" "$@" | python -c "
import sys,json
t=sys.stdin.read(); i=t.find('{\"diag')
if i<0: print(t); sys.exit()
d,_=json.JSONDecoder().raw_decode(t[i:])
print(d.get('result') if d.get('success') else json.dumps(d,ensure_ascii=False)[:4000])"
