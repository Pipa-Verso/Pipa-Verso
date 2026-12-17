# O12J (15/11/2026): conferência da colisão nova × original, rodada DENTRO do Blender (MCP, ao vivo), com BVHTree.
# Mede, no espaço do mundo (escala do uso):
#  - chao_vert: raios de cima para baixo numa grade; onde a original tem chão (n·up > 0,7), diferença de altura do 1º toque;
#    pontos a menos de 3 cm (no plano) de um degrau ficam na conta "borda" (o contorno pode andar até 0,8 cm);
#  - o2n: pontos sorteados na superfície exposta da original → distância à nova (fundo enterrado embaixo do chão não conta);
#  - n2o: pontos sorteados na nova → distância à original (parede nova enterrada embaixo do chão conta à parte).
import bpy, bmesh, numpy as np, struct
from mathutils import Vector
from mathutils.bvhtree import BVHTree

def ler(f):
    b = open(f, 'rb').read(); nv = struct.unpack_from('i', b, 0)[0]
    v = np.frombuffer(b, np.float32, nv*3, 4).reshape(-1, 3).astype(np.float64); o = 4 + nv*12
    ni = struct.unpack_from('i', b, o)[0]; t = np.frombuffer(b, np.int32, ni, o+4).reshape(-1, 3)
    return v, t

def amostras(v, t, dens, maxn, rng):
    p = v[t]; ar = np.linalg.norm(np.cross(p[:,1]-p[:,0], p[:,2]-p[:,0]), axis=1)/2
    if ar.sum() <= 0: return np.zeros((0,3)), np.zeros(0, int)
    n = int(min(maxn, max(2000, ar.sum()*dens)))
    f = rng.choice(len(t), n, p=ar/ar.sum()); r1 = np.sqrt(rng.random(n)); r2 = rng.random(n)
    P = p[f,0]*(1-r1)[:,None] + p[f,1]*(r1*(1-r2))[:,None] + p[f,2]*(r1*r2)[:,None]
    return P, f

def _d(h):
    return 9.0 if h[3] is None else h[3]

def normais(v, t):
    p = v[t]; n = np.cross(p[:,1]-p[:,0], p[:,2]-p[:,0]); return n/np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:,None]

def conferir(fo, fn, M, nome='malha', mostrar=False, rng_seed=1):
    """fo/fn: .bin original/nova (local); M: matriz 4x4 local→mundo (lista). Devolve dict com as medidas em metros."""
    rng = np.random.default_rng(rng_seed)
    M = np.array(M, float); R = M[:3,:3]; tr = M[:3,3]
    vo, to = ler(fo); vn, tn = ler(fn)
    vo = vo@R.T + tr; vn = vn@R.T + tr          # mundo (Unity: y para cima)
    up = np.array([0, 1., 0])
    bo = BVHTree.FromPolygons([Vector(x) for x in vo], to.tolist(), epsilon=0.0)
    bn = BVHTree.FromPolygons([Vector(x) for x in vn], tn.tolist(), epsilon=0.0)
    no = normais(vo, to); nn = normais(vn, tn)
    r = dict(nome=nome, triOrig=len(to), triNova=len(tn))
    # --- 1) chão: grade de raios para baixo
    lo = vo.min(0); hi = vo.max(0); area = (hi[0]-lo[0])*(hi[2]-lo[2])
    passo = max(0.10, np.sqrt(area/1000000.0))
    xs = np.arange(lo[0]+passo*0.37, hi[0], passo); zs = np.arange(lo[2]+passo*0.61, hi[2], passo)
    topo = hi[1] + 1.0; dif = []; borda = []; nchao = 0; piores = []
    def alto(b, x, z):
        h = b.ray_cast(Vector((x, topo, z)), Vector((0, -1, 0)), topo - lo[1] + 2)
        return h
    for x in xs:
        for z in zs:
            ho = alto(bo, x, z)
            if ho[0] is None or ho[1].y < 0.7: continue
            nchao += 1
            hn = alto(bn, x, z)
            d = abs(ho[0].y - hn[0].y) if hn[0] is not None else 99.0
            if d <= 0.02: dif.append(d); continue
            # perto de degrau? (a original muda > 3 cm a até 3 cm no plano)
            perto = False
            for dx, dz in ((0.03,0),(-0.03,0),(0,0.03),(0,-0.03),(0.021,0.021),(-0.021,0.021),(0.021,-0.021),(-0.021,-0.021)):
                h2 = alto(bo, x+dx, z+dz)
                if h2[0] is None or abs(h2[0].y - ho[0].y) > 0.03: perto = True; break
            (borda if perto else dif).append(d)
            if not perto: piores.append((round(d,3), round(x,2), round(ho[0].y,3), round(z,2)))
    dif = np.array(dif) if dif else np.zeros(1); borda = np.array(borda) if borda else np.zeros(0)
    r.update(chao_raios=nchao, chao_passo=round(passo,3), chao_max_cm=round(dif.max()*100,2), chao_p999_cm=round(np.percentile(dif,99.9)*100,2),
             chao_borda=len(borda), chao_borda_pct=round(100*len(borda)/max(1,nchao),3), chao_piores=sorted(piores)[-5:], chao_n_fora=len(piores))
    # --- 2) original exposta → nova
    P, f = amostras(vo, to, 25.0, 400000, rng)
    nu = no[f]@up; expo = np.ones(len(P), bool)
    for i in np.flatnonzero(nu < -0.2):               # fundo: enterrado se há chão da original logo acima (≤ 1,5 m)
        h = bo.ray_cast(Vector(P[i] + up*0.002), Vector(up), 1.5)
        if h[0] is not None: expo[i] = False
    d = np.array([ _d(bn.find_nearest(Vector(p))) for p in P[expo] ])
    chaoS = (nu[expo] > 0.7)
    r.update(o2n_n=int(expo.sum()), o2n_max_cm=round(d.max()*100,2) if len(d) else 0, o2n_p999_cm=round(np.percentile(d,99.9)*100,2) if len(d) else 0,
             o2n_pct_2cm=round(100*(d>0.02).mean(),3) if len(d) else 0,
             o2n_chao_max_cm=round(d[chaoS].max()*100,2) if chaoS.any() else 0)
    # --- 3) nova → original
    Q, g = amostras(vn, tn, 25.0, 400000, rng)
    e = np.array([ _d(bo.find_nearest(Vector(q))) for q in Q ])
    enterr = np.zeros(len(Q), bool)
    for i in np.flatnonzero(e > 0.02):               # parede nova enterrada: há chão da nova logo acima
        h = bn.ray_cast(Vector(Q[i] + up*0.01), Vector(up), 50.0)
        if h[0] is not None and h[1].y > 0.2: enterr[i] = True
    ev = e[~enterr]
    r.update(n2o_n=len(Q), n2o_max_cm=round(ev.max()*100,2) if len(ev) else 0, n2o_p999_cm=round(np.percentile(ev,99.9)*100,2) if len(ev) else 0,
             n2o_pct_2cm=round(100*(ev>0.02).mean(),3) if len(ev) else 0, n2o_enterrado_pct=round(100*enterr.mean(),3))
    if mostrar:
        for nm, V, T in ((nome+'_ORIGINAL', vo, to), (nome+'_NOVA_O12J', vn, tn)):
            me = bpy.data.meshes.new(nm); Vb = V[:, [0, 2, 1]]   # Unity (y cima) → Blender (z cima)
            me.from_pydata(Vb.tolist(), [], T[:, [0, 2, 1]].tolist()); me.update()
            ob = bpy.data.objects.new(nm, me); bpy.context.scene.collection.objects.link(ob)
    return r

def lote(chaves=None, saida="D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12j/conferencia.jsonl", limite_s=240):
    """confere no Blender as malhas já processadas que ainda não estão em conferencia.jsonl (até limite_s por chamada)"""
    import json, os, time
    D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12j/"
    feitos = set()
    if os.path.exists(saida):
        for l in open(saida, encoding='utf-8'):
            try: feitos.add(json.loads(l)['chave'])
            except Exception: pass
    usos = {}
    for l in open(D+"usos.tsv", encoding='utf-8').read().splitlines()[1:]:
        c = l.split('\t'); usos.setdefault(c[0], (c[1], [float(x) for x in c[3:15]]))
    proc = [json.loads(l) for l in open(D+"processar.jsonl", encoding='utf-8')]
    t0 = time.time(); n = 0
    with open(saida, 'a', encoding='utf-8') as f:
        for r in proc:
            k = r['chave']
            if k in feitos or 'erro' in r or (chaves and k not in chaves): continue
            if time.time()-t0 > limite_s: break
            m = usos[k][1]; M = [m[0:4], m[4:8], m[8:12], [0,0,0,1]]
            try: x = conferir(D+"malhas/"+k+".bin", D+"novas/"+k+".bin", M, usos[k][0])
            except Exception as e: x = dict(erro=repr(e))
            x['chave'] = k; f.write(json.dumps(x, default=float)+"\n"); f.flush(); n += 1; feitos.add(k)
    falta = sum(1 for r in proc if r['chave'] not in feitos and 'erro' not in r)
    return dict(conferidas_agora=n, faltam=falta, seg=round(time.time()-t0))

def _tri_obj(ob, avaliado=True):
    """vértices (mundo) e triângulos do objeto, com modificadores"""
    dg = bpy.context.evaluated_depsgraph_get()
    oe = ob.evaluated_get(dg) if avaliado else ob
    me = oe.to_mesh(); me.calc_loop_triangles()
    V = np.empty(len(me.vertices)*3); me.vertices.foreach_get('co', V); V = V.reshape(-1,3)
    T = np.empty(len(me.loop_triangles)*3, dtype=np.int32); me.loop_triangles.foreach_get('vertices', T); T = T.reshape(-1,3)
    M = np.array(ob.matrix_world); V = V@M[:3,:3].T + M[:3,3]
    oe.to_mesh_clear()
    return V, T

def medir_zona(orig, nova, zmin=-1e9, zmax=1e9, n=300000, semente=3):
    """distâncias (m) entre as superfícies, só nos pontos com zmin <= z <= zmax (Blender: z para cima)"""
    rng = np.random.default_rng(semente)
    vo, to = _tri_obj(orig, False); vn, tn = _tri_obj(nova, True)
    bo = BVHTree.FromPolygons([Vector(x) for x in vo], to.tolist(), epsilon=0.0)
    bn = BVHTree.FromPolygons([Vector(x) for x in vn], tn.tolist(), epsilon=0.0)
    def filtra(V, T):
        c = V[T].mean(1)[:,2]; m = (c >= zmin-0.3) & (c <= zmax+0.3); return T[m]
    P, _ = amostras(vo, filtra(vo, to), 1e6, n, rng); P = P[(P[:,2] >= zmin) & (P[:,2] <= zmax)]
    Q, _ = amostras(vn, filtra(vn, tn), 1e6, n, rng); Q = Q[(Q[:,2] >= zmin) & (Q[:,2] <= zmax)]
    a = np.array([_d(bn.find_nearest(Vector(p))) for p in P]); b = np.array([_d(bo.find_nearest(Vector(q))) for q in Q])
    return dict(triNova=len(tn), o2n_max_cm=round(a.max()*100,2), o2n_p999_cm=round(np.percentile(a,99.9)*100,2),
                n2o_max_cm=round(b.max()*100,2), n2o_p999_cm=round(np.percentile(b,99.9)*100,2), n_o=len(P), n_n=len(Q))
