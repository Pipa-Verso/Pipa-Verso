# cliente do servidor MCP do meu Blender (porta 9877): python bl.py arquivo.py  ou  python bl.py -c "code"
import socket, json, sys
code = sys.argv[2] if sys.argv[1] == "-c" else open(sys.argv[1], encoding="utf-8").read()
s = socket.create_connection(("localhost", 9877), timeout=3600)
s.sendall(json.dumps({"type": "execute", "code": code, "strict_json": False}).encode() + b"\0")
buf = b""
while True:
    d = s.recv(65536)
    if not d: break
    buf += d
    if buf.endswith(b"\0"): break
r = json.loads(buf.rstrip(b"\0").decode())
if r.get("stdout"): print(r["stdout"])
if r.get("status") != "ok": print("ERRO:", r.get("message"), r.get("stderr", "")); sys.exit(1)
print(json.dumps(r.get("result"), ensure_ascii=True, indent=1))
