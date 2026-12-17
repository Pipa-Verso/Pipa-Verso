"""Executar com python -B integrar.py. O pacote auditado entra pelo stdin do SSH."""
import base64, hashlib, io, json, os, secrets, socket, subprocess as sp, sys, tarfile, time
from pathlib import Path

HOST = 'srv2158595'
IP = '187.53.112.93'
DIGEST = '3d3d647ec002a4220424054c19a0e2c8c217c4363ea3f12f693192dc652cdb3b'
SSH = ['ssh','-T','-oBatchMode=yes','-oStrictHostKeyChecking=yes','-oUpdateHostKeys=no',
       '-oIdentitiesOnly=yes','-oConnectTimeout=8','-i',str(Path.home()/'.ssh/pipaverse_hetzner'),'root@'+IP]
DB = 'postgres:16.15-alpine'
QA = 'heroiclabs/nakama:3.41.0'
stage = 'inicio'

def mark(s):
    global stage
    stage = s
    print(s, flush=True)

def run(*args, data=None):
    return sp.check_output(args, input=data, stderr=sp.DEVNULL, timeout=25).decode().strip()

def docker(*args, **kw):
    return run('docker', *args, **kw)

def verify():
    assert socket.gethostname().split('.')[0] == HOST
    assert os.environ['SSH_CONNECTION'].split()[2] == IP
    assert int(Path('/proc/meminfo').read_text().split('MemAvailable:')[1].split()[0]) > 4*1024**2
    assert not run('ss','-Hltn','sport','=',':'+str(18350))
    for args in [('ps','-a','--format','{{.Names}}'),('network','ls','--format','{{.Name}}'),('volume','ls','-q')]:
        assert 'pvqa' not in docker(*args).lower()
    assert not any(Path('/tmp').glob('pvqa1512*'))
    for image in [DB,QA]:
        docker('image','inspect','--format','{{.Id}}',image)
    return production()

def production():
    names = ['pipaverse-'+x+'-1' for x in ('nakama','banco','caddy','carteiro')]
    state = docker('inspect','--format','{{.Id}} {{.State.Running}} {{.State.StartedAt}} {{.RestartCount}}',*names)
    assert state.count(' true ') == len(names)
    return state

def cleanup():
    for name in [app,db]:
        if docker('ps','-aq','--filter','name=^/'+name+'$','--filter','label='+label):
            docker('rm','-fv',name)
    if docker('network','ls','-q','--filter','label='+label):
        docker('network','rm',group)
    for args in [('ps','-aq'),('network','ls','-q'),('volume','ls','-q')]:
        assert not docker(*args,'--filter','label='+label)
    assert not any(group in docker(*args) for args in [('ps','-a','--format','{{.Names}}'),('network','ls','--format','{{.Name}}')])
    run('systemctl','stop',group+'.timer')
    mark('cleanup confirmado')

def wait_ready(test):
    for _ in range(45):
        try:
            if test():
                return
        except Exception:
            pass
        time.sleep(1)
    raise TimeoutError()

def start(name,image,mem,cpu,options,command,stdin=None):
    args=['docker','run','--pull=never','--name',name,'--label',label,'--network',group,
          '--log-driver=none','--memory',mem,'--memory-swap',mem,'--cpus',cpu,'--pids-limit','128',
          '--ulimit','core=0','--entrypoint','/bin/sh',*options]
    if stdin is None:
        run(*args,'-d',image,'-ec',command)
    else:
        p=sp.Popen([*args,'-i',image,'-ec',command],stdin=sp.PIPE,stdout=sp.DEVNULL,stderr=sp.DEVNULL)
        p.stdin.write(stdin)
        p.stdin.close()
        return p

def test(raw):
    assert hashlib.sha256(raw).hexdigest()==DIGEST
    package=tarfile.open(fileobj=io.BytesIO(raw))
    def read(name):
        return package.extractfile(name).read().decode()
    mark('rede interna')
    docker('network','create','--internal','--label',label,group)
    assert docker('network','inspect','--format','{{.Internal}}',group)=='true'
    mark('postgres temporario')
    password=secrets.token_hex(24)
    pg=start(db,DB,'384m','0.5',['--network-alias','db','--tmpfs','/var/lib/postgresql/data:size=192m',
          '-e','POSTGRES_USER=qa','-e','POSTGRES_DB=nakama'],
          'read -r POSTGRES_PASSWORD; export POSTGRES_PASSWORD; exec docker-entrypoint.sh postgres',
          (password+'\n').encode())
    wait_ready(lambda: pg.poll() is None and docker('exec',db,'pg_isready','-h','127.0.0.1','-U','qa','-d','nakama'))
    mark('modulos QA')
    start(app,QA,'768m','1',['--tmpfs','/nakama/data:size=32m'],'exec sleep 240')
    docker('exec',app,'mkdir','-p','/nakama/data/modules/dados')
    for entry in package:
        if entry.isfile() and entry.name.startswith('build/'):
            dest='/nakama/data/modules/'+entry.name[6:]
            docker('exec','-i',app,'sh','-ec','cat > "$1"','sh',dest,data=package.extractfile(entry).read())
    # Reutilizar o modelo do pacote sem executar as escritas de setup.py.
    template=read('setup.py').split('f"""')[1].split('"""')[0]
    cfg=template
    while '{key()}' in cfg:
        cfg=cfg.replace('{key()}',secrets.token_hex(24),1)
    cfg+='    - "CHAVE_SERVIDOR='+cfg.split('server_key: ')[1].splitlines()[0]+'"\n'
    cfg+='database:\n  address:\n    - "qa:'+password+'@db:5432/nakama?sslmode=disable"\n'
    mark('migracao isolada')
    docker('exec','-i',app,'sh','-ec','cat | /nakama/nakama migrate up --config /dev/stdin',data=cfg.encode())
    mark('inicializacao Nakama')
    server=sp.Popen(['docker','exec','-i',app,'sh','-ec','cat | /nakama/nakama --config /dev/stdin'],
                    stdin=sp.PIPE,stdout=sp.DEVNULL,stderr=sp.DEVNULL)
    server.stdin.write(cfg.encode())
    server.stdin.close()
    net=json.loads(docker('inspect','--format','{{json .NetworkSettings.Networks}}',app))
    assert list(net)==[group] and not docker('port',app)
    ip=net[group]['IPAddress']
    import urllib.request as web
    web.install_opener(web.build_opener(web.ProxyHandler({})))
    wait_ready(lambda: server.poll() is None and web.urlopen('http://'+ip+':7350/healthcheck',timeout=1).status==200)
    mark('duas contas e grupo')
    env=dict(cfg=cfg,ip=ip,__name__='qa',print=lambda *args:None)
    contas=read('contas.py').replace("msg=detail.get('message','')", "msg=detail.get('message','')\n        if 'reserva' in msg:raise LookupError((detail.get('code'),e.code,msg=='reserva incompat?vel',msg=='reserva vencida',len(msg)))")
    exec(contas[:contas.index('cfg=')]+contas[contas.index('base='):],env)
    dupla=read('dupla.py').split('from contas import *')[1]
    exec(dupla.split('pos(a,775)')[0],env)
    mark('presenca e ficha')
    exec("pos(a,775)"+dupla.split('pos(a,775)',1)[1].split("assert entrar(b,'treino')")[0],env)
    env['mark']=mark
    exec(CHECK,env)

CHECK="""
assert aid!=bid
original_pos=pos
def pos(u,x):
    # O modulo aceita uma gravacao por jogador a cada 200 ms.
    time.sleep(0.25)
    return original_pos(u,x)
def conferir(u,x,alvo,y,ficha):
    outros=pos(u,x)
    assert len(outros)==1
    o=outros[0]
    assert o['id']==alvo and o['pos']==[y,1,36,45] and o['ficha']==ficha
conferir(b,777,aid,775,fa)
conferir(a,778,bid,777,fb)
mark('OK presenca reciproca, posicoes, fichas e cache')
rpc(b,'sala_sair')
assert not pos(a,779)
mark('OK saida de B')
try:pos(b,780)
except LookupError as ex:mark(str(ex))
else:raise AssertionError()
time.sleep(1.2)
novo,uid=account('PVTesteB')
assert uid==bid and novo!=b
b=novo
assert rpc(b,'conta_estado')['avatar']['ficha']==fb
assert entrar(b,'casual')==sala
conferir(b,780,aid,779,fa)
conferir(a,781,bid,780,fb)
conferir(b,782,aid,781,fa)
mark('OK nova autenticacao, retorno, ficha persistida e ausencia de duplicatas')
rpc(a,'sala_sair')
assert not pos(b,783)
rpc(b,'sala_sair')
mark('OK saida de A e encerramento')
"""

def remote(raw,group_id):
    global group,app,db,label
    group=group_id
    app,db=group+'-app',group+'-db'
    label='pipaverse.qa='+group
    mark('identidade SSH, capacidade e conflitos')
    before=verify()
    mark('preflight OK')
    fallback='for c in $(docker ps -aq --filter label='+label+'); do docker rm -fv "$c"; done; docker network rm '+group
    run('systemd-run','--quiet','--collect','--unit='+group,'--on-active=4min','/bin/sh','-c',fallback)
    try:
        test(raw)
    finally:
        cleanup()
        assert before==production()
        mark('producao sem recriacao ou reinicio')

def local():
    assert __debug__
    raw=(Path(__file__).resolve().parent/'atual.tar').read_bytes()
    assert hashlib.sha256(raw).hexdigest()==DIGEST
    for host in ('api.pipa-verso.com',HOST+'.hstgr.cloud'):
        assert set(socket.gethostbyname_ex(host)[2])=={IP}
    mark('DNS da API e da Hostinger OK')
    group='pvqa'+secrets.token_hex(6)
    code=Path(__file__).read_text().rsplit('# LOCAL ONLY',1)[0]
    code+='\ntry:\n remote(base64.b64decode('+repr(base64.b64encode(raw))+'),'+repr(group)+')'
    code+="""
except BaseException as e:
 import traceback
 print('falha',type(e).__name__,[x.lineno for x in traceback.extract_tb(e.__traceback__) if x.filename=='<stdin>' or x.filename=='<string>'])
 sys.exit(1)
"""
    result=sp.run([*SSH,'python3 -B -'],input=code.encode(),stderr=sp.DEVNULL,timeout=190)
    sys.exit(result.returncode)

# LOCAL ONLY
if __name__=='__main__':
    local()
