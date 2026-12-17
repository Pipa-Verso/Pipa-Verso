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
enviar(0,'inicio',40000,aid)
for n,(tipo,mm) in enumerate([('corte',20000),('fatear',10000),('fatear',5000),('fatear',2500),('enrosco',2500),('ruptura',2500)],1):
    e=enviar(n,tipo,mm)
    assert e==estado(a)==estado(b) and e['linhaMm']==mm
print('OK corte, tres divisoes, enrosco e ruptura reconciliados')
enviar(7,'rabiola',2500,rabiola=500)
def pegar(u):
    try:return enviar(8,'coleta',2500,u,'a' if u==aid else 'b',500)
    except RuntimeError as exc:
        if exc.args[1] not in (400,409,412):raise
        return None
with ThreadPoolExecutor(2) as executor:result=list(executor.map(pegar,[aid,bid]))
assert result.count(None)==1
e=estado(a)
assert e==estado(b)==pegar(e['coletadaPor']) and e['revisao']==9
print('OK rabiola, disputa concorrente com um vencedor e repeticao idempotente')

