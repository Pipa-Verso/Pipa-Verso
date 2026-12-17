# P01c: manda código Python ao add-on MCP do Blender (Blender Lab mcp 1.0.3, localhost:9876).
# Protocolo do add-on: JSON {"type":"execute","code":...,"strict_json":false} terminado em \0; resposta JSON terminada em \0.
# Uso: python mcp_send.py arquivo.py [espera_s]
import socket, json, sys
code = open(sys.argv[1], encoding="utf-8").read()
s = socket.create_connection(("localhost", 9876), timeout=float(sys.argv[2]) if len(sys.argv) > 2 else 300)
s.sendall(json.dumps({"type": "execute", "code": code, "strict_json": False}).encode() + b"\0")
buf = b""
while not buf.endswith(b"\0"):
    d = s.recv(65536)
    if not d: break
    buf += d
r = json.loads(buf.rstrip(b"\0").decode())
sys.stdout.reconfigure(encoding="utf-8")
print(r.get("stdout", ""), end="")
if r.get("status") != "ok": print("ERRO:", r.get("message")); print(r.get("stderr", ""))
