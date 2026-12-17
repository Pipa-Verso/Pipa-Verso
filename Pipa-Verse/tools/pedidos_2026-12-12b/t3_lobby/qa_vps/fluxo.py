from contas import *
from concurrent.futures import ThreadPoolExecutor
a,aid=account('PVTesteA')
b,bid=account('PVTesteB')
def entrar(u):return rpc(u,'sala_entrar',dict(modo='casual',pedidoId=secrets.token_hex(16)))['sala']['id']
sala=entrar(a)
assert entrar(b)==sala
cidade='qa-contrato'
rpc('','servidor_cidade_status',dict(segredo=city,cidade=cidade,salaId=sala,faixa='18mais',endereco='127.0.0.1',porta=7770,jogadores=2))
for u,uid in [(a,aid),(b,bid)]:
    ticket=rpc(u,'cidade_entrar',dict(salaId=sala))['bilhete'].split('|')
    assert ticket[0]==uid and ticket[1]==cidade
    assert hmac.compare_digest(ticket[-1],hmac.new(city.encode(),'|'.join(ticket[:-1]).encode(),hashlib.sha256).hexdigest())
print('OK dois bilhetes assinados para o mesmo id de instancia de teste')
voo=secrets.token_hex(12)
def enviar(n,tipo,linha,ator=bid,extra='',rabiola=1000):
    p=dict(segredo=city,cidade=cidade,salaId=sala,vooId=voo,eventoId='qa'+str(n)+extra,revisao=n,ordem=n+1,tipo=tipo,linhaMm=linha,rabiolaMm=rabiola,ator=ator)
    if n==0:p['participantes']=[aid,bid]
    return rpc('','servidor_fatear_evento',p)
def estado(u):return rpc(u,'fatear_estado',dict(vooId=voo))
linhas=open('fisica.txt').read().splitlines()
assert len(linhas)==8
for n,linha in enumerate(linhas):
    tipo,mm,cauda=linha.split()
    mm=int(mm);cauda=int(cauda)
    e=enviar(n,tipo,mm,aid if n==0 else bid,rabiola=cauda)
    assert estado(a)==e==estado(b) and e['linhaMm']==mm and e['rabiolaMm']==cauda
    assert (e['enroscadaPor']==bid)==(tipo=='enrosco')
    print('OK',n,tipo,mm,cauda)
def pegar(u):
    try:return enviar(8,'coleta',mm,u,'a' if u==aid else 'b',cauda)
    except RuntimeError as exc:
        if exc.args[1] not in (400,409,412):raise
        return None
with ThreadPoolExecutor(2) as executor:result=list(executor.map(pegar,[aid,bid]))
assert result.count(None)==1
e=estado(a)
assert e==estado(b)==pegar(e['coletadaPor']) and e['revisao']==9
print('OK rabiola, disputa concorrente com um vencedor e repeticao idempotente')



