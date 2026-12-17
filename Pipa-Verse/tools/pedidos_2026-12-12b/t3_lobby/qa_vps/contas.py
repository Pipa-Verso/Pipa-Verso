from pathlib import Path
import urllib.request as web, urllib.error, json, hmac, hashlib, time, base64, secrets,subprocess
cfg=Path('teste.yml').read_text()
assert 'TESTE_RELOGIO=1' in cfg
ip=subprocess.check_output(['docker','inspect','--format','{{.NetworkSettings.Networks.pvqa1512_default.IPAddress}}','pvqa1512-qa-1'],text=True).strip()
assert ip.startswith('172.')
base='http://'+ip+':7350'
def val(k):return cfg.split(k)[1].splitlines()[0].strip('" ')
httpkey=val('http_key: ')
site=val('SEGREDO_SITE=')
city=val('SEGREDO_CIDADE=')
server=val('server_key: ')
def http(path,body,auth=''):
    request=web.Request(base+path,data=json.dumps(body).encode() if body!=None else None,headers={'Content-Type':'application/json','Authorization':auth})
    try:
        with web.urlopen(request,timeout=10) as r:return json.loads(r.read() or '{}')
    except urllib.error.HTTPError as e:
        detail=json.loads(e.read())
        msg=detail.get('message','')
        try:msg=json.loads(msg).get('erro','')
        except:msg=next((k for k in ['invalid','not found','convite','sala','reserva','beta','apelido','login','amigo','perfil','faixa','conta','avatar','jogador','senha','token','email','segredo'] if k in msg.lower()),'')
        raise RuntimeError(path.split('?')[0],e.code,str(msg)[:32] if str(msg).isidentifier() else '') from None
def rpc(token,op,p={}):return http('/v2/rpc/'+op+'?unwrap'+('' if token else '&http_key='+httpkey),p,'Bearer '+token if token else '')
def account(name):
    mail=name.lower()+'@teste.pipa-verso.com'
    pwd=hmac.new(site.encode(),mail.encode(),hashlib.sha256).hexdigest()+'Aa9!'
    def login():return http('/v2/account/authenticate/email?create=false',{'email':mail,'password':pwd},'Basic '+base64.b64encode((server+':').encode()).decode())['token']
    try:token=login()
    except RuntimeError:
        exp=str(int(time.time())+300)
        turn='pv-teste.'+exp+'.'+hmac.new(site.encode(),('turnstile|'+exp).encode(),hashlib.sha256).hexdigest()
        rpc('','publico_cadastrar',dict(apelido=name,email=mail,senha=pwd,nascimento='1990-01-01',aceite=True,turnstile=turn,teste_sem_idade_minima=True))
        code=rpc('','teste_beta',dict(segredo=site,acao='codigo',email=mail,tipo='confirmar'))['codigo']
        rpc('','publico_confirmar_email',dict(email=mail,codigo=code))
        token=login()
    uid=http('/v2/account',None,'Bearer '+token)['user']['id']
    try:rpc(token,'conta_estado')
    except RuntimeError:
        code=rpc('','admin_beta',dict(segredo=site,acao='gerar',quantidade=1,lote='qa-isolado'))['codigos'][0]
        rpc(token,'beta_ativar',dict(codigo=code))
    rpc(token,'lobby_presenca',dict(onde='lobby'))
    print('OK login',name)
    return token,uid
if __name__=='__main__':
    a,aid=account('PVTesteA')
    b,bid=account('PVTesteB')
    assert aid!=bid
    print('OK contas distintas')

