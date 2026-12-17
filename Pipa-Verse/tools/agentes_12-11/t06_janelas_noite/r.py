import sys,json
t=sys.stdin.read()
for l in t.split('\n'):
  p=l.split('\t')
  if len(p)>2 and p[0]=='run_script':
    try: d=json.loads(p[2])
    except Exception: continue
    print('OK' if d.get('success') else 'FALHA', d.get('result') or (d.get('errorDetails') or '')[:800], d.get('diagnostics') or ''); sys.exit()
print(t[-1500:])
