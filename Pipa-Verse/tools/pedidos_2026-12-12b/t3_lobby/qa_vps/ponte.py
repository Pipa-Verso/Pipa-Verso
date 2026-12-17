from contas import *
from http.server import BaseHTTPRequestHandler,ThreadingHTTPServer
a,aid=account('PVTesteA')
b,bid=account('PVTesteB')
allowed={'lobby_presenca','grupo_estado','sala_entrar','sala_sair','avatar_salvar','fatear_estado'}
class Handler(BaseHTTPRequestHandler):
    def log_message(self,*args):pass
    def do_POST(self):
        parts=self.path.split('?')[0].split('/')
        if len(parts)!=5 or parts[1] not in ['A','B'] or parts[2:4]!=['v2','rpc'] or parts[4] not in allowed:
            self.send_error(404);return
        n=int(self.headers.get('Content-Length','0'))
        if n>70000:self.send_error(413);return
        try:
            u=a if parts[1]=='A' else b
            data=rpc(u,parts[4],json.loads(self.rfile.read(n)))
            out=json.dumps(data).encode()
            self.send_response(200)
        except RuntimeError as e:
            out=b'{}';self.send_response(e.args[1])
        self.send_header('Content-Type','application/json')
        self.send_header('Content-Length',str(len(out)))
        self.end_headers();self.wfile.write(out)
ThreadingHTTPServer(('127.0.0.1',18359),Handler).serve_forever()
