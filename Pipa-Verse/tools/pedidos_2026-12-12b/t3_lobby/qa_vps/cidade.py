from contas import *
from http.server import BaseHTTPRequestHandler,ThreadingHTTPServer
import threading
ativos={}
def atualizar():
    while True:
        rpc('','servidor_cidade_status',dict(segredo=city,cidade='qa-contrato',salaId='publica:01',faixa='18mais',endereco='127.0.0.1',porta=7770,jogadores=sum(t>time.time() for t in list(ativos.values()))))
        time.sleep(8)
class Handler(BaseHTTPRequestHandler):
    def log_message(self,*args):pass
    def do_POST(self):
        try:
            if self.path!='/entrar':raise ValueError()
            bilhete=self.headers['Authorization'].split(' ',1)[1]
            uid,cid,faixa,exp,sig=bilhete.split('|')
            if cid!='qa-contrato' or faixa!='18mais' or int(exp)<=time.time() or not hmac.compare_digest(sig,hmac.new(city.encode(),bilhete.rsplit('|',1)[0].encode(),hashlib.sha256).hexdigest()):raise ValueError()
            ativos[uid]=int(exp)
            out=json.dumps(dict(cidade=cid,sala='publica:01',conectados=sum(t>time.time() for t in list(ativos.values())))).encode()
            self.send_response(200)
        except Exception:out=b'{}';self.send_response(403)
        self.end_headers();self.wfile.write(out)
srv=ThreadingHTTPServer(('127.0.0.1',7770),Handler)
threading.Thread(target=atualizar,daemon=True).start()
srv.serve_forever()
