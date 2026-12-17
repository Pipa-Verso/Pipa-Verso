# O12J: roda a reconstrução em todas as malhas exportadas (o12j/malhas/<chave>.bin) usando os usos (o12j/usos.tsv)
# para saber a escala e o "para cima" local. Grava o12j/novas/<chave>.bin e o12j/processar.tsv.
import numpy as np, os, sys, json, time, traceback
from multiprocessing import Pool
D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12j/"

def info_usos():
    u = {}
    for l in open(D+"usos.tsv", encoding='utf-8').read().splitlines()[1:]:
        c = l.split('\t'); M = np.array([float(x) for x in c[3:15]]).reshape(3,4)
        u.setdefault(c[0], {'nome': c[1], 'caminhos': [], 'M': []})
        u[c[0]]['caminhos'].append(c[2]); u[c[0]]['M'].append(M)
    return u

def um(args):
    k, nome, Ms = args
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    from ler import ler
    from remesh2 import remesh
    from npz2bin import gravar
    try:
        v, t = ler(D+"malhas/"+k+".bin")
        Rs = [M[:,:3] for M in Ms]
        escala = max(np.linalg.norm(R, axis=0).max() for R in Rs)
        ups = [np.linalg.solve(R, [0,1.,0]) for R in Rs]; ups = [x/np.linalg.norm(x) for x in ups]
        modo = 'auto' if min(ups[0]@x for x in ups) > 0.999 else 'planos'
        modo = os.environ.get('MODO_FORCA') or modo
        V, T, st = remesh(v, t, up=ups[0], escala=escala, modo=modo, PLANO=float(os.environ.get('PLANO','0.006')))
        gravar(D+"novas/"+k+".bin", V, T)
        st.update(chave=k, nome=nome, escala=round(float(escala),4), usos=len(Ms))
        return {kk: (float(x) if isinstance(x, (np.floating,)) else (bool(x) if isinstance(x,np.bool_) else x)) for kk,x in st.items()}
    except Exception as e:
        return dict(chave=k, nome=nome, erro=repr(e), tb=traceback.format_exc()[-600:])

if __name__ == '__main__':
    os.makedirs(D+"novas", exist_ok=True)
    u = info_usos()
    so = sys.argv[1:]  # opcional: só estas chaves
    feitos = set()
    if os.path.exists(D+"processar.jsonl") and not so:
        for l in open(D+"processar.jsonl", encoding='utf-8'):
            try: feitos.add(json.loads(l)['chave'])
            except: pass
    tarefas = [(k, x['nome'], x['M']) for k, x in u.items() if (not so or k in so) and k not in feitos]
    tarefas.sort(key=lambda a: -os.path.getsize(D+"malhas/"+a[0]+".bin"))
    t0 = time.time()
    with Pool(int(os.environ.get('NPROC','6'))) as pool, open(D+"processar.jsonl", 'a', encoding='utf-8') as f:
        for r in pool.imap_unordered(um, tarefas):
            f.write(json.dumps(r, ensure_ascii=False)+"\n"); f.flush()
            print(round(time.time()-t0), r.get('nome'), r.get('triAntes'), '->', r.get('triDepois'), r.get('modo'), r.get('erro',''), flush=True)
