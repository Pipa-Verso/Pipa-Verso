import json, subprocess, sys, threading, queue
p = subprocess.Popen([r'C:/Users/BREDA/.unity/relay/relay_win.exe', '--mcp'], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, text=True, encoding='utf-8')
q=queue.Queue()
def read():
 for line in p.stdout:
  try: q.put(json.loads(line))
  except ValueError: pass
threading.Thread(target=read,daemon=True).start()
def req(i,method,params):
 p.stdin.write(json.dumps(dict(jsonrpc='2.0',id=i,method=method,params=params))+'\n'); p.stdin.flush()
 while True:
  m=q.get(timeout=45)
  if m.get('id')==i:return m
try:
 print(json.dumps(req(1,'initialize',dict(protocolVersion='2024-11-05',capabilities={},clientInfo=dict(name='demo-review',version='1')))))
 p.stdin.write('{"jsonrpc":"2.0","method":"notifications/initialized"}\n');p.stdin.flush()
 if len(sys.argv)==1: result=req(2,'tools/list',{})
 else: result=req(2,'tools/call',dict(name=sys.argv[1],arguments=json.load(open(sys.argv[2],encoding='utf-8-sig')) if len(sys.argv)>2 else {}))
 data=result.get('result',{}).get('structuredContent'); print(json.dumps(data if data else result,ensure_ascii=True))
finally:p.terminate()

