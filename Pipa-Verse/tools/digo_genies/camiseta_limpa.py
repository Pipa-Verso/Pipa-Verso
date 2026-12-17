# 30/10/2026 — camiseta do Digo refeita SEM simulação (pedido do Eduardo: "mangas e a parte de baixo da camisa mais
# retas, alinhadas, faz direito essa costura"). A simulação deixava ondinhas que entortavam a barra e o pesponto.
#  - manga = tubo reto em volta do eixo do braço do Digo: a forma da manga da peça base é levada para o eixo do Digo
#    (mesmo ângulo, mesma distância ao longo do braço, mesmo perfil e camadas), raio = braço do Digo + folga, igual nos
#    dois lados, boca perpendicular ao braço, barra junto; perto da axila volta suave para a forma do corpo;
#  - barra de baixo cai reta a partir da parte mais larga da barriga (por ângulo), com folga sobre a bermuda e a pele;
#  - fileiras da bainha retas e niveladas (na peça base cada fileira da barra tem altura constante).
import bpy, heapq, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import vestir_digo as V


def _quadro(d):
    d = d / np.linalg.norm(d); u = np.array([0, -1.0, 0]); u = u - (u @ d) * d; u /= np.linalg.norm(u)
    return d, u, np.cross(d, u)


def _distancia_barra_manga(me, PB, vals):
    """Distância pela malha (peça base) até a barra da manga (peça 11)."""
    viz = [[] for _ in range(len(PB))]
    for e in me.edges:
        a, b = e.vertices; l_ = float(np.linalg.norm(PB[a] - PB[b])); viz[a].append((b, l_)); viz[b].append((a, l_))
    g = np.full(len(PB), 9.0)
    for p in me.polygons:
        if vals[p.index] == 11:
            for i in p.vertices: g[i] = 0.0
    # a barra da manga é peça solta: a boca da manga (borda do corpo da manga, colada nela) também é ponto de partida
    from mathutils.kdtree import KDTree
    punho = np.where(g == 0)[0]; kd = KDTree(len(punho))
    for n, i in enumerate(punho): kd.insert(Vector(PB[i]), n)
    kd.balance()
    import bmesh
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
    for v in bm.verts:
        if v.is_boundary and g[v.index] > 0 and kd.find(Vector(PB[v.index]))[2] < 0.012: g[v.index] = 0.0
    bm.free()
    h = [(0.0, int(i)) for i in np.where(g == 0)[0]]; heapq.heapify(h)
    while h:
        d0, i = heapq.heappop(h)
        if d0 > g[i] or d0 > 0.6: continue
        for j, l_ in viz[i]:
            if d0 + l_ < g[j]: g[j] = d0 + l_; heapq.heappush(h, (g[j], j))
    return g


def fazer(o, folga_manga=0.014, folga_quadril=0.008, L_manga=0.115, baixo='Bermuda_Digo_M', longa=False, folga_punho=0.006):
    """longa=True (moletom): eixo do ombro ao pulso, manga esticada na proporção do braço do Digo até o punho ficar no
    pulso, folga afinando até o punho canelado (folga_punho)."""
    me = o.data; kb = me.shape_keys.key_blocks
    C0 = np.array([v.co[:] for v in kb['Digo'].data]); PB = np.array([v.co[:] for v in kb['Base'].data]); C = C0.copy()
    pele = bpy.data.objects['Digo_genies_6_pele']; mp = pele.data; mp.calc_loop_triangles()
    SB = np.array([v.co[:] for v in mp.shape_keys.key_blocks['Base'].data])
    SD = np.array([v.co[:] for v in mp.shape_keys.key_blocks['Digo'].data])
    bvp = BVHTree.FromPolygons([Vector(p) for p in SD], [tuple(t.vertices) for t in mp.loop_triangles])
    vals = np.array([x.value for x in me.attributes['peca'].data]); rel = {}
    g = _distancia_barra_manga(me, PB, vals)

    # ---------------- mangas
    perfis = {}
    for lado in (1, -1):
        m_b = (SB[:, 0] * lado > 0.17) & (SB[:, 0] * lado < (0.47 if longa else 0.33)) & (SB[:, 2] > (0.85 if longa else 0.95))  # braço (de cima)
        cb = SB[m_b].mean(0); db = np.linalg.svd(SB[m_b] - cb)[2][0]; db = db if db[0] * lado > 0 else -db
        cd = SD[m_b].mean(0); dd = np.linalg.svd(SD[m_b] - cd)[2][0]; dd = dd if dd[0] * lado > 0 else -dd
        db, ub, wb = _quadro(db); dd, ud, wd = _quadro(dd)
        esc_t = float(np.polyfit((SB[m_b] - cb) @ db, (SD[m_b] - cd) @ dd, 1)[0])
        manga = (PB[:, 0] * lado > 0) & (g < L_manga + 0.02)
        Q = PB[manga] - cb; tb = Q @ db; rv = Q - np.outer(tb, db); rb = np.linalg.norm(rv, axis=1)
        ang = np.arctan2(rv @ wb, rv @ ub)
        Sq = SD - cd; ts = Sq @ dd; rs = np.linalg.norm(Sq - np.outer(ts, dd), axis=1)
        braco = (SD[:, 0] * lado > 0.15) & (rs < 0.12) & (ts < ((0.47 - 0.17) * 1.3 if longa else 9))
        tgrid = np.linspace(tb.min() * esc_t - 0.01, tb.max() * esc_t + 0.01, 30)
        rbr = np.array([rs[braco & (np.abs(ts - t_) < 0.008)].max() if (braco & (np.abs(ts - t_) < 0.008)).any() else np.nan
                        for t_ in tgrid])
        ok_ = ~np.isnan(rbr); rbr = np.interp(tgrid, tgrid[ok_], rbr[ok_])
        perfis[lado] = dict(cd=cd, dd=dd, ud=ud, wd=wd, esc_t=esc_t, manga=manga, tb=tb, ang=ang, rb=rb, tgrid=tgrid, rbr=rbr)
    tg = perfis[1]['tgrid']; rmed = (perfis[1]['rbr'] + np.interp(tg, perfis[-1]['tgrid'], perfis[-1]['rbr'])) / 2
    for lado in (1, -1):
        P_ = perfis[lado]; tb, rb, ang, tgrid = P_['tb'], P_['rb'], P_['ang'], P_['tgrid']
        alvo_r = np.interp(tgrid, tg, rmed) + folga_manga
        if longa:                                    # punho canelado justo no pulso (últimos 5 cm)
            fim = tb.max() * P_['esc_t']; wp = np.clip((tgrid - (fim - 0.06)) / 0.04, 0, 1)
            alvo_r = alvo_r * (1 - wp) + (np.interp(tgrid, tg, rmed) + folga_punho) * wp
        meio = len(alvo_r) // 3                     # da metade do braço até a boca o raio não cresce (sem sino)
        for k in range(meio + 1, len(alvo_r)): alvo_r[k] = min(alvo_r[k], alvo_r[k - 1])
        alvo_r = np.convolve(np.pad(alvo_r, 3, mode='edge'), np.ones(7) / 7, 'valid')
        # raio de fora da manga base por faixa de t (a bainha por dentro mantém a proporção)
        tb_bins = np.linspace(tb.min() - 1e-4, tb.max() + 1e-4, 14); ib = np.clip(np.digitize(tb, tb_bins) - 1, 0, 12)
        rout = np.array([np.percentile(rb[ib == k], 90) if (ib == k).sum() > 2 else np.nan for k in range(13)])
        okr = ~np.isnan(rout); tc = (tb_bins[:-1] + tb_bins[1:]) / 2
        rout_t = np.interp(tb, tc[okr], np.convolve(np.pad(rout[okr], 1, mode='edge'), np.ones(3) / 3, 'valid'))
        td = tb * P_['esc_t']
        rnew = rb / rout_t * np.interp(td, tgrid, alvo_r)
        novo = P_['cd'] + np.outer(td, P_['dd']) + (rnew * np.cos(ang))[:, None] * P_['ud'] + (rnew * np.sin(ang))[:, None] * P_['wd']
        w = np.clip((L_manga - g[P_['manga']]) / 0.05, 0, 1); w = w * w * (3 - 2 * w)
        C[P_['manga']] = C0[P_['manga']] * (1 - w[:, None]) + novo * w[:, None]
        rel['manga_' + ('esq' if lado > 0 else 'dir')] = dict(braco_mm=round(float(rmed[-6]) * 1000, 1), boca_mm=round(float(alvo_r[-4]) * 1000, 1))

    # ---------------- barra de baixo: abaixo da parte mais larga da barriga cai reta (por ângulo)
    zb0 = PB[:, 2].min(); cy = float(np.median(C0[C0[:, 2] < 0.85, 1])); NA = 36
    rel3 = C[:, :2] - [0.0, cy]; rr = np.hypot(rel3[:, 0], rel3[:, 1]); th = np.arctan2(rel3[:, 1], rel3[:, 0])
    tronco = (g > L_manga + 0.015) & (C[:, 2] < 0.98)
    z_ini = C[tronco, 2].min(); passo = 0.015
    zs = np.arange(z_ini, 0.98 + passo, passo); NZ = len(zs)
    ia = ((th + np.pi) / (2 * np.pi) * NA).astype(int) % NA
    iz = np.clip(np.round((C[:, 2] - z_ini) / passo).astype(int), 0, NZ - 1)
    Rg = np.full((NZ, NA), np.nan)
    for a in range(NA):
        for k in range(NZ):
            m_ = tronco & (ia == a) & (iz == k)
            if m_.sum() >= 2: Rg[k, a] = np.percentile(rr[m_], 90)
    bo = bpy.data.objects[baixo]; mb = bo.data; mb.calc_loop_triangles()      # peça de baixo (bermuda ou calça)
    BD = np.array([v.co[:] for v in mb.shape_keys.key_blocks['Digo'].data])
    bvb = BVHTree.FromPolygons([Vector(p) for p in BD], [tuple(t.vertices) for t in mb.loop_triangles])

    def raio_ultimo(bvh, a_, z_, alcance=0.27):
        # última batida até 27 cm do eixo: tronco/quadril/bermuda, sem pegar o braço pendurado ao lado
        ang_ = -np.pi + (a_ + 0.5) * 2 * np.pi / NA; dv = Vector((np.cos(ang_), np.sin(ang_), 0.0)); q = Vector((0.0, cy, z_)); r = 0.0
        for _ in range(8):
            resta = alcance - float(np.hypot(q.x, q.y - cy))
            if resta <= 0: break
            loc = bvh.ray_cast(q, dv, resta)[0]
            if loc is None: break
            r = float(np.hypot(loc.x, loc.y - cy)); q = loc + dv * 1e-4
        return r
    Tg = np.ones((NZ, NA))
    for a in range(NA):
        col = Rg[:, a]; ok_ = ~np.isnan(col)
        if ok_.sum() < 4: continue
        col = np.interp(np.arange(NZ), np.where(ok_)[0], col[ok_])
        # raio exigido: o pano onde está, ou bermuda + folga, ou pele + 12 mm (o maior)
        # abaixo da parte mais larga da barriga o pano pode também recolher até o necessário (o quadril Heavy abria a
        # barra em saia): bermuda + folga ou pele + 12 mm; acima fica onde está
        kb_ = int(np.argmax(np.where((zs > 0.76) & (zs < 0.90), col, -1)))     # mais largo da barriga (0,76-0,90)
        req = np.array([max(raio_ultimo(bvb, a, zs[k]) + folga_quadril, raio_ultimo(bvp, a, zs[k]) + 0.012) if k < kb_ else col[k]
                        for k in range(NZ)])
        # perfil = envoltório côncavo de fora (cadeia monótona por cima) até 0,95: desce reto/suave da barriga ao
        # quadril, sem quina e sem saia
        kmax = kb_
        topo = max(kmax + 1, int(np.searchsorted(zs, 0.92))); pts = np.c_[zs[:topo], req[:topo]]; hull = []
        for q in pts:
            while len(hull) >= 2 and (hull[-1][0] - hull[-2][0]) * (q[1] - hull[-2][1]) - (hull[-1][1] - hull[-2][1]) * (q[0] - hull[-2][0]) >= 0:
                hull.pop()
            hull.append(q)
        hull = np.array(hull); alvo = req.copy(); alvo[:topo] = np.maximum(req[:topo], np.interp(zs[:topo], hull[:, 0], hull[:, 1]))
        Tg[:, a] = alvo / col
    for _ in range(3):
        Tg = (np.roll(Tg, 1, 1) + 2 * Tg + np.roll(Tg, -1, 1)) / 4
        Tp = np.vstack([Tg[:1], Tg, Tg[-1:]]); Tg = (Tp[:-2] + 2 * Tp[1:-1] + Tp[2:]) / 4
    fa = (th + np.pi) / (2 * np.pi) * NA - 0.5; a0 = np.floor(fa).astype(int) % NA; a1 = (a0 + 1) % NA; ta = fa - np.floor(fa)
    fz = np.clip((C[:, 2] - z_ini) / passo, 0, NZ - 1); z0 = np.floor(fz).astype(int); z1 = np.minimum(z0 + 1, NZ - 1); tz = fz - z0
    Ti = (Tg[z0, a0] * (1 - ta) + Tg[z0, a1] * ta) * (1 - tz) + (Tg[z1, a0] * (1 - ta) + Tg[z1, a1] * ta) * tz
    wt = np.clip((g - (L_manga - 0.005)) / 0.03, 0, 1) * np.clip((0.98 - C[:, 2]) / 0.05, 0, 1)
    k_ = 1 + (Ti - 1) * wt
    C[:, 0] = rel3[:, 0] * k_; C[:, 1] = cy + rel3[:, 1] * k_
    rel['barra_abertura_max_%'] = round(float((k_.max() - 1) * 100), 1)

    # ---------------- fileiras da bainha retas e niveladas
    faixa = PB[:, 2] < zb0 + 0.06
    nivel = float(np.median(C0[PB[:, 2] < zb0 + 0.002, 2]))
    wb_ = np.clip(1 - (PB[:, 2] - zb0 - 0.045) / 0.015, 0, 1)
    C[faixa, 2] = C[faixa, 2] * (1 - wb_[faixa]) + (nivel + (PB[faixa, 2] - zb0)) * wb_[faixa]

    # ---------------- nada encosta na pele (3 mm) nem na bermuda (4 mm)
    # ---------------- axilas: a costura de baixo da manga encontra o tronco amassada (vinha da deformação Heavy):
    # alisa a posição numa zona de 5 cm em volta do ponto da axila (sem mexer nas bordas), Taubin (não encolhe)
    import bmesh
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
    borda = np.array([v.is_boundary for v in bm.verts]); bm.free()
    Ed = np.array([e.vertices[:] for e in me.edges]); grau = np.bincount(Ed.ravel(), minlength=len(C)).astype(float); grau[grau == 0] = 1
    zona = np.zeros(len(C))
    for lado in (1, -1):
        cand = np.where((C[:, 0] * lado > 0.14) & (C[:, 0] * lado < 0.26) & (g > L_manga - 0.035) & (g < L_manga + 0.045) & (C[:, 2] > 0.9))[0]
        if not len(cand): continue
        A_ = C[cand[np.argmin(C[cand, 2])]]                     # ponto mais baixo da cava = axila
        d_ = np.linalg.norm(C - A_, axis=1)
        zona = np.maximum(zona, np.clip(1 - (d_ - 0.03) / 0.03, 0, 1))
    zona[borda] = 0
    for _ in range(30):
        for f_ in (0.5, -0.53):
            Sm = np.zeros_like(C); np.add.at(Sm, Ed[:, 0], C[Ed[:, 1]]); np.add.at(Sm, Ed[:, 1], C[Ed[:, 0]])
            C = C + (f_ * zona)[:, None] * (Sm / grau[:, None] - C)
    rel['axila_pontos'] = int((zona > 0).sum())
    n_p = n_b = 0
    for i, p in enumerate(C):
        loc, nor, _, dist = bvp.find_nearest(Vector(p))
        folga_pele = 0.005 if zona[i] > 0 else 0.003
        if loc is not None and dist < 0.03 and (Vector(p) - loc).dot(nor) < folga_pele:
            C[i] = np.array(loc + nor * folga_pele); n_p += 1
        if C[i, 2] < 0.87:
            loc, nor, _, dist = bvb.find_nearest(Vector(C[i]))
            if loc is not None and dist < 0.02:
                fora_ = Vector((loc.x, loc.y - cy, 0.0)); nor = nor if nor.dot(fora_) >= 0 else -nor
                if (Vector(C[i]) - loc).dot(nor) < 0.004: C[i] = np.array(loc + nor * 0.004); n_b += 1
    rel['encostados_pele'] = n_p; rel['encostados_bermuda'] = n_b
    # ---------------- conferência pelo lado da pele (triângulo da camiseta que passa por cima de um ponto da pele):
    # de cada ponto da pele coberta, raio para fora pela normal; camiseta a menos de 5 mm (ou atrás) sai, com vizinhos
    from mathutils.kdtree import KDTree
    mp.calc_normals_split() if hasattr(mp, 'calc_normals_split') else None
    NS = np.zeros((len(SD), 3))
    for t in mp.loop_triangles:
        a, b, c = SD[list(t.vertices)]; n = np.cross(b - a, c - a); NS[list(t.vertices)] += n
    NS /= np.maximum(np.linalg.norm(NS, axis=1, keepdims=True), 1e-12)
    me.calc_loop_triangles(); TC = np.array([t.vertices[:] for t in me.loop_triangles])
    total = 0
    for _ in range(4):
        bvc = BVHTree.FromPolygons([Vector(p) for p in C], [tuple(t) for t in TC])
        kdc = KDTree(len(C))
        for i, p in enumerate(C): kdc.insert(Vector(p), i)
        kdc.balance()
        D = np.zeros_like(C); peso = np.zeros(len(C)); n_ = 0
        cob = np.where((SD[:, 2] > 0.66) & (SD[:, 2] < 1.16))[0]
        for i in cob:
            p = Vector(SD[i]); n = Vector(NS[i])
            hit = bvc.ray_cast(p - n * 0.004, n, 0.04)
            falta = 0.0
            if hit[0] is not None:
                d = (hit[0] - p).dot(n)
                if d < 0.005: falta = 0.005 - d
            if falta <= 0: continue
            n_ += 1
            for (_co, j, dist) in kdc.find_range(hit[0], 0.025):
                w = (1 - dist / 0.025) ** 2
                if w * falta > peso[j]: D[j] = NS[i] * falta * w; peso[j] = w * falta
        if not n_: break
        C = C + D; total += n_
    rel['pele_por_baixo_corrigidos'] = total
    rel['erro_base_mm'] = V.levar_para_base(o, C, passos=80)
    rel['maior_mexida_mm'] = round(float(np.linalg.norm(C - C0, axis=1).max()) * 1000, 1)
    return rel
