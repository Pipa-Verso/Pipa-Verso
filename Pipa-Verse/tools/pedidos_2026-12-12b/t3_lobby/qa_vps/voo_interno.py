from contas import account,city,rpc
from simulacao import Cidade,Handler,ThreadingHTTPServer
a,aid=account('PVTesteA')
b,bid=account('PVTesteB')
with ThreadingHTTPServer(('127.0.0.1',7771),Handler) as srv:
    srv.cidade=Cidade((aid,bid),city,rpc)
    srv.serve_forever()



