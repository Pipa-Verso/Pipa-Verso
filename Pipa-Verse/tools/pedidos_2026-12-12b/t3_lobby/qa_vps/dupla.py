from contas import *
a,aid=account('PVTesteA')
b,bid=account('PVTesteB')
if not rpc(a,'amigos_lista')['amigos']:
    if not rpc(b,'amigos_lista')['recebidos']:rpc(a,'amigos_pedir',dict(apelido='PVTesteB'))
    rpc(b,'amigos_responder',dict(id=aid,aceitar=True))
assert rpc(a,'amigos_lista')['amigos'][0]['id']==bid
print('OK amizade')
if len(rpc(a,'grupo_estado')['membros'])==1:
    for i in range(2):rpc(a,'grupo_convidar',dict(amigo=bid))
    assert len(rpc(b,'grupo_estado')['recebidos'])==1
    rpc(b,'grupo_responder',dict(dono=aid,aceitar=False))
    assert not rpc(a,'grupo_estado')['pendentes']
    print('OK duplicata e recusa')
    rpc(a,'grupo_convidar',dict(amigo=bid))
    rpc(b,'grupo_responder',dict(dono=aid,aceitar=True))
for u in [a,b]:
    g=rpc(u,'grupo_estado')
    assert len(g['membros'])==2 and g['limite']==4
print('OK grupo 2/4')
def avatar(u,n):
    f=json.dumps(dict(JsonVersion='2-0-0',equippedAssetIds=[],colors={},qa=n))
    rpc(u,'avatar_salvar',dict(ficha=f))
    return f
fa=avatar(a,1)
fb=avatar(b,2)
def entrar(u,modo,pedido=None):
    return rpc(u,'sala_entrar',dict(modo=modo,pedidoId=pedido or secrets.token_hex(16)))['sala']['id']
pedido=secrets.token_hex(16)
sala=entrar(a,'casual',pedido)
assert sala==entrar(a,'casual',pedido)==entrar(b,'casual')
print('OK reserva casual conjunta e idempotente',sala)
def pos(u,x,versoes={}):
    return rpc(u,'lobby_presenca',dict(onde='mundo',salaId=sala,posicao=[x,1,36,45],versoes=versoes))['outros']
pos(a,775)
assert pos(b,776)[0]['ficha']==fa
out=pos(a,775)[0]
assert out['ficha']==fb and out['id']==bid
assert pos(a,775,{bid:out['versao']})[0]['ficha']==''
fb=avatar(b,3)
assert pos(a,775,{bid:out['versao']})[0]['ficha']==fb
assert rpc(a,'conta_estado')['avatar']['ficha']==fa
print('OK presenca bidirecional, cache e alteracao do avatar')
assert entrar(b,'treino')!=sala
assert not pos(a,775)
assert len(rpc(b,'grupo_estado')['membros'])==2
print('OK isolamento treino e grupo mantido')
for u in [a,b]:rpc(u,'sala_sair')

