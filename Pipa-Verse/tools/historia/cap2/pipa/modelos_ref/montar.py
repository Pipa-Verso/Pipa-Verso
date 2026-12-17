# 28/10/2026: monta no Blender (aberto na tela, pela fila bl.sh) as 49 pipas das referências do Eduardo, num arquivo só:
# cenarios/pipa_realista/Pipas_Modelos_Referencia.blend. Lê forma/<nome>.json (extrair.py) e segue o padrão da pipa aprovada
# em 17/10 (gerar_pipa.py): vela na frente (−Y) com espessura, bojo entre as varetas e vincos; varetas atrás; papel/plástico
# sempre na frente das varetas e da linha ("teto"); linha da armação nas bordas com a aba dobrada por trás; cabresto de 2
# pernas; rabiola de sacola amarrada numa linha. Pipas de nylon: varetas de fibra, borda de ataque em manga de dacron.
# Fitas, laços, bolinhas, biruta e rabos de tecido conforme cada referência.
import bpy, bmesh, math, json, os, random
import numpy as np
from mathutils import Vector, noise
from mathutils.geometry import delaunay_2d_cdt

AQUI = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/pipa/modelos_ref"
RAIZ = "D:/Pipa Verse/Pipa-Verse"
TEXA = RAIZ + "/cenarios/pipa_realista/tex_APROVADO_2026-10-17"          # texturas da pipa aprovada (bambu, linha, papel, sacola)
TEXI = RAIZ + "/cenarios/pipa_realista/tex_impermeavel_APROVADO_2026-10-18"
TEXM = RAIZ + "/cenarios/pipa_realista/modelos_ref/tex"
SAIDA = RAIZ + "/cenarios/pipa_realista/Pipas_Modelos_Referencia.blend"
SO = globals().get("SO")            # lista de nomes para montar só algumas (teste); None = todas

ORDEM = [l.split("\t")[0] for l in open(AQUI + "/ordem.txt", encoding="utf-8").read().split("\n") if l.strip()]
GRUPOS = {"r1.jpg": "Ref1_deltas_nylon", "r2.jpg": "Ref2_quadradas_seda", "r3.png": "Ref3_quadradas_seda", "r4.jpg": "Ref4_festival",
          "r5.jpg": "Ref5_festival", "r6.webp": "Ref6_quadradas_plastico"}

# ------------------------------------------------------------------ cena
if not SO:
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    for c in list(bpy.data.collections): bpy.data.collections.remove(c)
    for b in (bpy.data.meshes, bpy.data.materials, bpy.data.images, bpy.data.curves):
        for x in list(b):
            if x.users == 0: b.remove(x)

def img(caminho, cor=True, perto=False):
    i = bpy.data.images.load(caminho, check_existing=True)
    if not cor: i.colorspace_settings.name = 'Non-Color'
    return i

def mat_base(nome, rug=0.6, cor=None, tex_cor=None, tex_rug=None, tex_n=None, forca_n=1.0, esc_n=(1, 1), obj_n=None, sheen=0.0, metal=0.0, coat=0.0, interp_cor='Linear'):
    """Principled com textura de cor/rugosidade por UV e normal por UV (esc_n) ou pelas coordenadas do objeto (obj_n = metros por ladrilho)."""
    if nome in bpy.data.materials: return bpy.data.materials[nome]
    m = bpy.data.materials.new(nome); m.use_nodes = True; nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    b.inputs["Roughness"].default_value = rug; b.inputs["Metallic"].default_value = metal
    for k, v in (("Sheen Weight", sheen), ("Coat Weight", coat)):
        if k in b.inputs: b.inputs[k].default_value = v
    tc = nt.nodes.new("ShaderNodeTexCoord")
    if cor is not None: b.inputs["Base Color"].default_value = (*cor, 1)
    if tex_cor:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = tex_cor; t.interpolation = interp_cor
        nt.links.new(tc.outputs["UV"], t.inputs["Vector"]); nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
        if cor is not None:                                    # textura neutra × cor
            mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs["Factor"].default_value = 1.0
            mx.inputs[7].default_value = (*cor, 1); nt.links.new(t.outputs["Color"], mx.inputs[6]); nt.links.new(mx.outputs[2], b.inputs["Base Color"])
    if tex_rug:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = tex_rug
        nt.links.new(tc.outputs["UV"], t.inputs["Vector"]); nt.links.new(t.outputs["Color"], b.inputs["Roughness"])
    if tex_n:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = tex_n; nm = nt.nodes.new("ShaderNodeNormalMap"); nm.inputs["Strength"].default_value = forca_n
        mp = nt.nodes.new("ShaderNodeMapping")
        if obj_n:
            sp = nt.nodes.new("ShaderNodeSeparateXYZ"); cb = nt.nodes.new("ShaderNodeCombineXYZ")
            nt.links.new(tc.outputs["Object"], sp.inputs[0]); nt.links.new(sp.outputs["X"], cb.inputs["X"]); nt.links.new(sp.outputs["Z"], cb.inputs["Y"])
            nt.links.new(cb.outputs[0], mp.inputs["Vector"]); mp.inputs["Scale"].default_value = (1 / obj_n, 1 / obj_n, 1)
        else:
            nt.links.new(tc.outputs["UV"], mp.inputs["Vector"]); mp.inputs["Scale"].default_value = (esc_n[0], esc_n[1], 1)
        nt.links.new(mp.outputs["Vector"], t.inputs["Vector"]); nt.links.new(t.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    return m

N_PAPEL = img(f"{TEXA}/papel_normal.png", False)
N_PLAST = img(f"{TEXI}/plastico_normal_classica.png", False)
N_NYLON = img(f"{TEXM}/nylon_normal.png", False)
M_BAMBU = mat_base("Ref_vareta_bambu", tex_cor=img(f"{TEXA}/vareta_cor.png"), tex_rug=img(f"{TEXA}/vareta_rug.png", False), tex_n=img(f"{TEXA}/vareta_normal.png", False))
M_LINHA = mat_base("Ref_linha", rug=0.88, tex_cor=img(f"{TEXA}/linha_cor.png"), tex_n=img(f"{TEXA}/linha_normal.png", False))
M_FIBRA = mat_base("Ref_vareta_fibra", rug=0.28, cor=(0.025, 0.025, 0.028), coat=0.4)
M_MANGA = mat_base("Ref_manga_dacron", rug=0.72, cor=(0.03, 0.03, 0.035), tex_n=N_NYLON, forca_n=0.6, obj_n=0.05, sheen=0.3)
def m_tecido(nome, cor, tipo="nylon"):
    if tipo == "plastico":                                   # sacola da pipa aprovada (5 = preta); outras cores = sacola neutra × cor
        if nome == "preto": return mat_base("Ref_sacola_preto", rug=0.3, tex_cor=img(f"{TEXA}/sacola_5_cor.png"), tex_n=N_PAPEL, forca_n=0.7, esc_n=(3, 3))
        return mat_base(f"Ref_sacola_{nome}", rug=0.3, cor=cor, tex_cor=img(RAIZ + "/cenarios/pipa_realista/tex/sacola_neutra_cor.png"), tex_n=N_PAPEL, forca_n=0.7, esc_n=(3, 3))
    return mat_base(f"Ref_fita_{nome}", rug=0.55, cor=cor, tex_n=N_NYLON, forca_n=0.5, obj_n=0.05, sheen=0.35)
def m_faixas(nome, cores, interp='Closest'):
    """Fita listrada: imagem de 1 px por cor, U ao longo da fita (repetindo)."""
    chave = f"Ref_faixas_{nome}"
    if chave in bpy.data.materials: return bpy.data.materials[chave]
    im = bpy.data.images.new(chave, len(cores), 1); px = []
    for c in cores: px += [*(v ** 2.2 for v in c), 1]
    im.pixels.foreach_set(px); im.pack()
    return mat_base(chave, rug=0.55, tex_cor=im, tex_n=N_NYLON, forca_n=0.5, obj_n=0.05, sheen=0.35, interp_cor=interp)

# ------------------------------------------------------------------ geometria básica
def objeto(nome, verts, faces, uvs, mat, col, liso=True, mats=None):
    me = bpy.data.meshes.new(nome); me.from_pydata([tuple(v) for v in verts], [], [tuple(f) for f in faces])
    if uvs is not None:
        uv = me.uv_layers.new(name="UV"); lu = np.empty(len(me.loops) * 2, np.float32)
        vi = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", vi); lu[:] = np.asarray(uvs, np.float32)[vi].ravel()
        uv.data.foreach_set("uv", lu)
    if liso: me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    me.materials.append(mat)
    for m in mats or []: me.materials.append(m)
    o = bpy.data.objects.new(nome, me); col.objects.link(o); return o

def tubo(nome, pts, raio, col, mat, lados=10, perfil=None, ref_dir=None, tampa=True, v_esc=20.0):
    """Tubo ao longo de pts (Vector). perfil: [(a,b)] em metros (senão círculo). ref_dir: direção da 'largura' do perfil."""
    pts = [Vector(p) for p in pts]
    if perfil is None: perfil = [(raio * math.cos(2 * math.pi * k / lados), raio * math.sin(2 * math.pi * k / lados)) for k in range(lados)]
    n = len(perfil); vs, uvs, fs = [], [], []; comp = 0.0
    for i, p in enumerate(pts):
        a = pts[max(i - 1, 0)]; b = pts[min(i + 1, len(pts) - 1)]; t = (b - a).normalized()
        if i: comp += (p - pts[i - 1]).length
        r = Vector(ref_dir) if ref_dir is not None else (Vector((0, 1, 0)) if abs(t.y) < 0.9 else Vector((1, 0, 0)))
        e1 = (r - t * r.dot(t)).normalized(); e2 = t.cross(e1).normalized()
        for k, (pa, pb) in enumerate(perfil):
            vs.append(p + e1 * pa + e2 * pb); uvs.append((k / n, comp * v_esc))
    for i in range(len(pts) - 1):
        for k in range(n): fs.append((i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k))
    if tampa: fs.append(tuple(reversed(range(n)))); fs.append(tuple(range((len(pts) - 1) * n, len(pts) * n)))
    return objeto(nome, vs, fs, uvs, mat, col)

def fita(nome, caminho, normais, larg, col, mat, nx_por_m=60, u_esc=1.0, espessura=0.0003, afina=None):
    """Tira plana de 'larg' ao longo do caminho (largura na direção 'normais[i]'), U = metros × u_esc."""
    vs, uvs, fs = [], [], []; comp = 0.0
    for i, p in enumerate(caminho):
        if i: comp += (p - caminho[i - 1]).length
        w = larg * (afina(i / (len(caminho) - 1)) if afina else 1.0)
        for j, s in enumerate((-0.5, 0.0, 0.5)):
            vs.append(p + normais[i] * (s * w)); uvs.append((comp * u_esc, j / 2))
    for i in range(len(caminho) - 1):
        for j in range(2): fs.append((i * 3 + j, i * 3 + j + 1, (i + 1) * 3 + j + 1, (i + 1) * 3 + j))
    o = objeto(nome, vs, fs, uvs, mat, col)
    if espessura: s = o.modifiers.new("espessura", 'SOLIDIFY'); s.thickness = espessura; s.offset = 0.0
    return o

PERFIL_BAMBU = []
_r, _hw, _hh = 0.0022 * 0.45, 0.0025 - 0.0022 * 0.45, 0.0011 - 0.0022 * 0.45
for cx, cy, a0 in ((_hw, _hh, 0), (-_hw, _hh, 90), (-_hw, -_hh, 180), (_hw, -_hh, 270)):
    for k in range(4): a = math.radians(a0 + 90 * k / 3); PERFIL_BAMBU.append((cx + _r * math.cos(a), cy + _r * math.sin(a)))

# ------------------------------------------------------------------ uma pipa
def pnp(px, pz, poli):
    """Ponto dentro do polígono (vetorizado)."""
    x, z = poli[:, 0], poli[:, 1]; x2, z2 = np.roll(x, -1), np.roll(z, -1); dentro = np.zeros(px.shape, bool)
    for i in range(len(x)):
        c = ((z[i] > pz) != (z2[i] > pz)) & (px < (x2[i] - x[i]) * (pz - z[i]) / (z2[i] - z[i] + 1e-12) + x[i]); dentro ^= c
    return dentro

def dist_polilinhas(px, pz, linhas):
    d = np.full(px.shape, 9.0)
    for l in linhas:
        l = np.asarray(l)
        for a, b in zip(l[:-1], l[1:]):
            ab = b - a; L2 = ab @ ab + 1e-12; t = np.clip(((px - a[0]) * ab[0] + (pz - a[1]) * ab[1]) / L2, 0, 1)
            d = np.minimum(d, np.hypot(px - a[0] - ab[0] * t, pz - a[1] - ab[1] * t))
    return d

def montar(d, col):
    nome = d["nome"]; mat = d["material"]; L = d["largura"]; cores = {k: tuple(v) for k, v in d["cores"].items()}
    cont = np.array(d["contorno"]); uvm = d["uv"]; rnd = random.Random(hash(nome) % 10000)
    meia = L / 2
    DIED = (0.05 if mat == "nylon" else 0.07) * meia                     # diedro: as pontas vão para trás (o arco da vareta)
    def died(x): return DIED * (min(abs(x), meia) / meia) ** 2
    VE = 0.0022 if mat != "nylon" else (0.003 if L < 1.5 else 0.004)      # espessura da vareta
    Y0 = 0.0003                                                            # frente das varetas (atrás da vela)
    # --- vela: triangulação de Delaunay com pontos internos (~1 cm)
    h = max(0.006, min(0.014, L / 85))
    xs = np.arange(cont[:, 0].min(), cont[:, 0].max(), h); zs = np.arange(cont[:, 1].min(), cont[:, 1].max(), h * 0.866)
    gx, gz = np.meshgrid(xs, zs); gx[1::2] += h / 2; gx, gz = gx.ravel(), gz.ravel()
    dentro = pnp(gx, gz, cont); gx, gz = gx[dentro], gz[dentro]
    db = dist_polilinhas(gx, gz, [np.vstack([cont, cont[:1]])]); gx, gz = gx[db > h * 0.55], gz[db > h * 0.55]
    pts2 = [Vector((float(a), float(b))) for a, b in cont] + [Vector((float(a), float(b))) for a, b in zip(gx, gz)]
    nb = len(cont); arestas = [(i, (i + 1) % nb) for i in range(nb)]
    vco, _e, faces, _ov, _oe, _of = delaunay_2d_cdt(pts2, arestas, [], 1, 1e-7)
    P = np.array([[v.x, v.y] for v in vco])
    F = np.array([f for f in faces if len(f) == 3])
    cen = P[F].mean(1); F = F[pnp(cen[:, 0], cen[:, 1], cont)]
    # varetas em 2D (para o bojo e o teto)
    V = d["varetas"]; linhas_v = [np.array(v["pts"]) for v in V]
    larg_v = [0.005 if v["tipo"] == "bambu" else (0.008 if v["tipo"] == "manga" else VE) for v in V]
    camada = []
    for k, v in enumerate(V):                                              # vertical na frente, o resto atrás dela
        vert = abs(linhas_v[k][0][0]) < 1e-4 and abs(linhas_v[k][-1][0]) < 1e-4
        camada.append(0 if (vert or v["tipo"] == "manga") else 1)
    px, pz = P[:, 0], P[:, 1]
    dbord = dist_polilinhas(px, pz, [np.vstack([cont, cont[:1]])])
    dvar = np.full(len(P), 9.0); teto = np.full(len(P), 9.0)
    for k, l in enumerate(linhas_v):
        dk = dist_polilinhas(px, pz, [l]); dvar = np.minimum(dvar, dk)
        yf = Y0 + camada[k] * VE + died(0) * 0                              # frente desta vareta (o diedro entra depois, igual para todos)
        teto = np.minimum(teto, (yf - 0.0003) + 0.45 * np.maximum(0, dk - (larg_v[k] / 2 + 0.0008)))
    if mat != "nylon":                                                      # a linha da armação corre na borda
        teto = np.minimum(teto, (Y0 + 0.0004 - 0.0004 - 0.0003) + 0.45 * np.maximum(0, dbord - 0.0012))
        teto = np.minimum(teto, (Y0 + 0.0012 - 0.0004) + 0.45 * np.maximum(0, dbord - 0.0140))   # a aba (12 mm por trás) fica atrás do papel
    dlivre = np.minimum(dvar, dbord)
    f = np.clip((dlivre - 0.004) / (0.06 * L), 0, 1); f = f * f * (3 - 2 * f)
    bojo = (0.010 if mat == "nylon" else 0.006) * (L / 0.6) ** 0.7 * f
    rug = np.array([0.0009 * noise.noise(Vector((a * 9, b * 9, 3))) + 0.00035 * noise.noise(Vector((a * 40, b * 40, 7))) for a, b in P])
    if mat == "plastico": rug *= 1.6
    vinc = np.array([0.0012 * max(0.0, 1 - abs(noise.noise(Vector((a * 4, b * 4, 11)))) * 6) for a, b in P]) * (0.4 if mat == "nylon" else 1)
    y = np.minimum(bojo + (rug + vinc) * np.clip(dlivre / 0.015, 0, 1), teto)
    y = y + np.array([died(a) for a in px])
    verts = [Vector((a, b_, c)) for a, b_, c in zip(px, y, pz)]
    uvs = [((a - uvm["x0"]) / uvm["sx"], (c - uvm["z0"]) / uvm["sz"]) for a, c in zip(px, pz)]
    # faces viradas para a frente (−Y)
    fs = []
    for t in F:
        a, b_, c = (verts[i] for i in t)
        fs.append(tuple(t) if (b_ - a).cross(c - a).y < 0 else (t[0], t[2], t[1]))
    tex = img(d["tex"]); trug = img(d["tex_rug"], False)
    if mat == "seda": mv = mat_base(f"{nome}_seda", tex_cor=tex, tex_rug=trug, tex_n=N_PAPEL, forca_n=0.6, esc_n=(uvm["sx"] / 0.54, uvm["sz"] / 0.54))
    elif mat == "plastico": mv = mat_base(f"{nome}_plastico", tex_cor=tex, tex_rug=trug, tex_n=N_PLAST, forca_n=0.8, esc_n=(uvm["sx"] / 0.54, uvm["sz"] / 0.64), coat=0.3)
    else: mv = mat_base(f"{nome}_nylon", tex_cor=tex, tex_rug=trug, tex_n=N_NYLON, forca_n=0.5, obj_n=0.05, sheen=0.3)
    vela = objeto(f"{nome}_vela", verts, fs, uvs, mv, col)
    s = vela.modifiers.new("espessura", 'SOLIDIFY'); s.thickness = {"seda": 0.00025, "nylon": 0.0003, "plastico": 0.0002}[mat]; s.offset = 1.0
    # --- varetas
    for k, v in enumerate(V):
        l = linhas_v[k]; n = max(2, int(np.linalg.norm(np.diff(l, axis=0), axis=1).sum() / 0.01))
        seg = np.r_[0, np.cumsum(np.linalg.norm(np.diff(l, axis=0), axis=1))]; ss = np.linspace(0, seg[-1], n)
        xx, zz = np.interp(ss, seg, l[:, 0]), np.interp(ss, seg, l[:, 1])
        if v["tipo"] == "bambu":
            cam = [Vector((a + 0.0006 * math.sin(i / n * 3.1 + k), Y0 + camada[k] * VE + VE / 2 + died(a), c)) for i, (a, c) in enumerate(zip(xx, zz))]
            tubo(f"{nome}_vareta_{k}", cam, 0, col, M_BAMBU, perfil=PERFIL_BAMBU, ref_dir=(1, 0, 0) if abs(l[-1][0] - l[0][0]) < 0.02 else (0, 0, 1), v_esc=1 / 0.75)
        elif v["tipo"] == "manga":
            r = 0.004; cam = [Vector((a, Y0 + r + died(a), c)) for a, c in zip(xx, zz)]
            tubo(f"{nome}_manga_{k}", cam, r, col, M_MANGA, lados=12)
            tubo(f"{nome}_vareta_{k}", cam, VE / 2 * 0.9, col, M_FIBRA, lados=10)
        else:
            r = VE / 2; cam = [Vector((a, Y0 + camada[k] * VE + r + died(a), c)) for a, c in zip(xx, zz)]
            tubo(f"{nome}_vareta_{k}", cam, r, col, M_FIBRA, lados=12)
    # --- amarração nos cruzamentos da vertical com as outras (voltas de linha em X)
    esp = next((linhas_v[k] for k in range(len(V)) if camada[k] == 0 and V[k]["tipo"] != "manga"), None)
    if esp is not None:
        for k, l in enumerate(linhas_v):
            if camada[k] == 0 or len(l) < 2: continue
            i = int(np.argmin(np.abs(l[:, 0]))); zc = l[i][1]
            if abs(l[i][0]) > 0.01: continue
            for v_ in range(8 if mat != "nylon" else 0):
                dd = Vector((1, 0, 1 if v_ % 2 == 0 else -1)).normalized(); o2 = dd.cross(Vector((0, 1, 0))).normalized()
                c0 = Vector((0, Y0 + VE, zc)) + o2 * ((v_ // 2 - 1.5) * 0.0008)
                hx, hy = 0.005 * 0.78 + 0.0004, VE + 0.0004 * 1.15
                anel = [c0 + dd * (math.copysign(abs(math.cos(a)) ** 0.22, math.cos(a)) * hx) + Vector((0, 1, 0)) * (math.copysign(abs(math.sin(a)) ** 0.22, math.sin(a)) * hy)
                        for a in np.linspace(0, 2 * math.pi, 25)]
                tubo(f"{nome}_amarracao_{k}_{v_}", anel, 0.0004, col, M_LINHA, lados=6, tampa=False)
            if mat == "nylon":                                           # pipa de fibra: conector de plástico preto no cruzamento
                c0 = Vector((0, Y0 + VE * 1.0, zc))
                tubo(f"{nome}_conector_{k}", [c0 + Vector((0, -0.004, 0)), c0 + Vector((0, 0.008, 0))], 0.0065, col, M_FIBRA, lados=14)
    # --- linha da armação + aba (seda / plástico)
    if mat != "nylon":
        c = np.vstack([cont, cont[:1]]); cen0 = cont.mean(0)
        pts = [Vector((a, Y0 + 0.0004 + died(a), b_)) for a, b_ in c[::2]]
        tubo(f"{nome}_linha_armacao", pts + [pts[0]], 0.0004, col, M_LINHA, lados=8, tampa=False)
        # aba: o papel dá a volta na linha e cola 12 mm para dentro, por trás
        vs, uvs_, fs_ = [], [], []
        cc = c[::3]
        for i, (a, b_) in enumerate(cc):
            a2, b2 = cc[(i + 1) % len(cc)]; a0, b0 = cc[i - 1]
            t = np.array([a2 - a0, b2 - b0]); t /= np.linalg.norm(t) + 1e-9; nrm = np.array([-t[1], t[0]])
            if np.dot(cen0 - [a, b_], nrm) < 0: nrm = -nrm
            for s_, yy in ((0.0, Y0 + 0.0012), (0.006, Y0 + 0.0014), (0.012, Y0 + 0.0013)):
                q = np.array([a, b_]) + nrm * s_; vs.append(Vector((q[0], yy + died(q[0]), q[1]))); uvs_.append(((q[0] - uvm["x0"]) / uvm["sx"], (q[1] - uvm["z0"]) / uvm["sz"]))
        m_ = len(cc)
        for i in range(m_):
            j = (i + 1) % m_
            for r_ in range(2): fs_.append((i * 3 + r_, i * 3 + r_ + 1, j * 3 + r_ + 1, j * 3 + r_))
        ab = objeto(f"{nome}_aba", vs, fs_, uvs_, mv, col); ab.modifiers.new("espessura", 'SOLIDIFY').thickness = 0.00025
    for k, l in enumerate(d["linhas"]):                                    # tensores (pipa quadrada: da ponta da vertical aos cantos)
        l = np.array(l); pts = []
        for a, b_ in zip(l[:-1], l[1:]):
            for t in np.linspace(0, 1, 30, endpoint=False): q = a + (b_ - a) * t; pts.append(Vector((q[0], Y0 + 0.0008 + died(q[0]), q[1])))
        pts.append(Vector((l[-1][0], Y0 + 0.0008 + died(l[-1][0]), l[-1][1])))
        tubo(f"{nome}_tensor_{k}", pts, 0.0004, col, M_LINHA, lados=8)
    # --- cabresto: 2 pernas da vertical até o nó na frente
    zt = max(p[1] for l in linhas_v for p in l) if V else d["altura"]
    alt = d["altura"]; zc_ = min(alt * 0.62, zt - 0.05); zb_ = alt * 0.2
    K = Vector((0.0, -0.45 * alt, alt * 0.45))
    for nm_, a in (("cima", Vector((0, -0.0012, zc_))), ("baixo", Vector((0, -0.0012, zb_)))):
        pts = [a.lerp(K, t) + Vector((0.0015 * math.sin(t * math.pi), 0, -0.006 * math.sin(t * math.pi))) for t in np.linspace(0, 1, 24)]
        tubo(f"{nome}_cabresto_{nm_}", pts, 0.0004, col, M_LINHA, lados=8)
    tubo(f"{nome}_cabresto_no", [K + Vector((math.cos(a) * 0.0018, math.sin(a) * 0.0012, math.sin(a * 2) * 0.0008)) for a in np.linspace(0, 2 * math.pi, 13)], 0.0005, col, M_LINHA, lados=6, tampa=False)
    # --- caudas
    def p3(x, z, dy=0.0): return Vector((x, died(x) + dy, z))
    for ci, ca in enumerate(d["caudas"]):
        tipo = ca["tipo"]; ex, ez = ca["em"]; comp = ca["comp"]; cs = [cores[c] for c in ca["cores"]]
        if tipo in ("fita", "tubo"):
            larg = ca.get("larg", 0.07); faixa = ca.get("faixa", larg * 1.15)
            n = int(comp / 0.012); cam, nrms = [], []
            fase = rnd.uniform(0, 6.28); amp = comp * 0.12
            for i in range(n + 1):
                s_ = i / n
                cam.append(p3(ex + amp * math.sin(s_ * 4.2 + fase) * s_ ** 0.7, ez - comp * 0.86 * s_, -0.05 * comp * s_ ** 2 + 0.002))
                tw = s_ * (2.5 if tipo == "fita" else 1.2) * math.pi + fase
                nrms.append(Vector((math.cos(tw), math.sin(tw) * 0.6, 0)).normalized())
            mf = m_faixas(f"{nome}_{ci}", cs)
            fita(f"{nome}_rabo_{ci}", cam, nrms, larg, col, mf, u_esc=1 / (faixa * len(cs)), afina=(lambda t: 1.0) if tipo == "fita" else (lambda t: 1 - 0.3 * t))
        elif tipo == "fitas":
            lacos = ca.get("lacos", [])
            for j, c in enumerate(cs):
                n = max(8, int(comp / 0.008)); cam, nrms = [], []; fase = rnd.uniform(0, 6.28)
                dx = (j - (len(cs) - 1) / 2) * 0.012
                for i in range(n + 1):
                    s_ = i / n
                    cam.append(p3(ex + dx * (0.3 + s_) + 0.035 * math.sin(s_ * 11 + fase) * s_, ez - comp * s_, 0.003 + 0.02 * comp * math.sin(s_ * 7 + fase) * s_))
                    tw = s_ * 6 * math.pi + fase; nrms.append(Vector((math.cos(tw), math.sin(tw), 0)).normalized())
                fita(f"{nome}_fita_{ci}_{j}", cam, nrms, 0.011 if L < 1.2 else 0.014, col, m_tecido(ca["cores"][j], c), afina=lambda t: 1 - 0.25 * t, espessura=0.00025)
            for k, cl in enumerate(lacos):
                p = p3(ex, ez - comp * (k + 1) / (len(lacos) + 1.3), -0.004); laco(f"{nome}_laco_{ci}_{k}", p, 0.022, col, m_tecido(cl, cores[cl]))
        elif tipo == "biruta":
            n = 40; larg = ca.get("larg", 0.05); topo = p3(ex, ez - 0.12, 0.004)
            for k in range(3):                                         # 3 pernas de linha da vela até a boca da biruta
                a = p3(ex + (k - 1) * 0.04, ez + 0.01, 0.002); b_ = topo + Vector((math.cos(k * 2.1) * larg / 2, math.sin(k * 2.1) * larg / 2, 0))
                tubo(f"{nome}_biruta_linha_{k}", [a.lerp(b_, t) for t in np.linspace(0, 1, 8)], 0.0004, col, M_LINHA, lados=6)
            vs, uvs_, fs_ = [], [], []; lados = 20
            for i in range(n + 1):
                s_ = i / n; r = larg / 2 * (1 - 0.55 * s_); c0 = topo + Vector((0.01 * math.sin(s_ * 5), 0.01 * s_, -comp * s_))
                for k in range(lados): a = 2 * math.pi * k / lados; vs.append(c0 + Vector((math.cos(a) * r, math.sin(a) * r, 0))); uvs_.append((s_ * comp / (0.03 * len(cs)), k / lados))
            for i in range(n):
                for k in range(lados): fs_.append((i * lados + k, i * lados + (k + 1) % lados, (i + 1) * lados + (k + 1) % lados, (i + 1) * lados + k))
            ob = objeto(f"{nome}_biruta", vs, fs_, uvs_, m_faixas(f"{nome}_{ci}", cs), col); ob.modifiers.new("espessura", 'SOLIDIFY').thickness = 0.0003
            for k in range(7):                                         # franjas amarelas no fim
                b0 = topo + Vector((math.cos(k) * larg * 0.2, math.sin(k) * larg * 0.2, -comp))
                cam = [b0 + Vector((0.006 * math.sin(t * 9 + k), 0, -0.22 * t)) for t in np.linspace(0, 1, 20)]
                fita(f"{nome}_biruta_franja_{k}", cam, [Vector((1, 0, 0))] * len(cam), 0.006, col, m_tecido("amar", cores["amar"]), espessura=0.0002)
        elif tipo == "rabiola":
            nr = 160; cam = [p3(ex + 0.05 * math.sin(s_ * 5 + 1) * s_, ez - comp * s_, 0.03 * math.sin(s_ * 3) * s_ + Y0 + VE / 2) for s_ in np.linspace(0, 1, nr + 1)]
            tubo(f"{nome}_rabiola_linha", cam, 0.0004, col, M_LINHA, lados=8)
            NT = ca.get("tiras", 40); msac = m_tecido(ca["cores"][0], cs[0], "plastico")
            for k in range(NT):
                s0 = (k + 1) / (NT + 1); i = int(s0 * nr); c0 = cam[i]; t = (cam[min(i + 1, nr)] - cam[max(i - 1, 0)]).normalized()
                giro = rnd.uniform(0, math.pi); lado = Vector((math.cos(giro), math.sin(giro), 0)); lado = (lado - t * lado.dot(t)).normalized(); cima = t.cross(lado).normalized()
                vs, uvs_, fs_ = [], [], []; nx, ny = 14, 4
                for a in range(nx + 1):
                    ua = a / nx * 2 - 1; lg = 0.034 * (0.18 + 0.82 * abs(ua) ** 0.6)
                    for b in range(ny + 1):
                        vb = b / ny - 0.5; p = c0 + lado * (ua * 0.065) + t * (vb * lg) + t * (-0.012 * ua * ua)
                        p += cima * (0.004 * noise.noise(Vector((ua * 6, vb * 6, k))) + 0.006 * ua * math.sin(vb * 3)); vs.append(p); uvs_.append((a / nx, b / ny * 0.4))
                for a in range(nx):
                    for b in range(ny): fs_.append((a * (ny + 1) + b, (a + 1) * (ny + 1) + b, (a + 1) * (ny + 1) + b + 1, a * (ny + 1) + b + 1))
                ob = objeto(f"{nome}_rabiola_tira_{k:02d}", vs, fs_, uvs_, msac, col); ob.modifiers.new("espessura", 'SOLIDIFY').thickness = 0.0003
                tubo(f"{nome}_rabiola_no_{k:02d}", [c0 + lado * math.cos(a) * 0.0028 + cima * math.sin(a) * 0.0028 for a in np.linspace(0, 2 * math.pi, 13)], 0.0005, col, M_LINHA, lados=6, tampa=False)
    for x, z, c in d.get("bolas", []):                                     # bolinhas / pompons nas pontas
        bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, radius=0.011 if L < 0.8 else 0.014, location=p3(x, z, -0.006))
        b = bpy.context.object; b.name = f"{nome}_bolinha"; b.data.materials.append(m_tecido(c, cores[c])); bpy.ops.object.shade_smooth()
        for c_ in b.users_collection: c_.objects.unlink(b)
        col.objects.link(b)
    for x, z, c in d.get("lacos", []): laco(f"{nome}_laco_ponta", p3(x, z, -0.005), 0.035, col, m_tecido(c, cores[c]))

def laco(nome, p, tam, col, mat):
    """Laço de fita: duas orelhas (alças achatadas) e o nó no meio."""
    for s in (-1, 1):
        cam = [p + Vector((s * tam * 0.5 * (1 - math.cos(a)), 0, tam * 0.28 * math.sin(a))) for a in np.linspace(0, 2 * math.pi, 26)]
        fita(f"{nome}_{'e' if s < 0 else 'd'}", cam, [Vector((0, 1, 0))] * len(cam), tam * 0.42, col, mat, espessura=0.00025)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=8, radius=tam * 0.13, location=p)
    b = bpy.context.object; b.name = nome + "_no"; b.scale = (1, 0.7, 1.2); b.data.materials.append(mat); bpy.ops.object.shade_smooth()
    for c_ in b.users_collection: c_.objects.unlink(b)
    col.objects.link(b)

# ------------------------------------------------------------------ todas, em fileiras por referência
raiz = bpy.data.collections.get("Pipas_Referencia") or bpy.data.collections.new("Pipas_Referencia")
if raiz.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(raiz)
z_fileira = 0.0; LAYOUT = {}
dados = [json.load(open(f"{AQUI}/forma/{n}.json", encoding="utf-8")) for n in ORDEM]
for ref in GRUPOS:
    grupo = [d for d in dados if d["ref"] == ref]
    if not grupo: continue
    alto = max(d["altura"] + max([c["comp"] for c in d["caudas"]] + [0.0]) * 0.9 for d in grupo)
    x = 0.0
    for d in grupo:
        LAYOUT[d["nome"]] = (x + d["largura"] / 2, z_fileira + alto + 0.25 - d["altura"], GRUPOS[ref]); x += d["largura"] + 0.45
    z_fileira += alto + 0.8
for d in dados:
    if SO and d["nome"] not in SO: continue
    gx, gz, gnome = LAYOUT[d["nome"]]
    g = bpy.data.collections.get(gnome) or bpy.data.collections.new(gnome)
    if g.name not in raiz.children: raiz.children.link(g)
    velho = bpy.data.collections.get(d["nome"])
    if velho:
        for o in list(velho.objects): bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(velho)
    col = bpy.data.collections.new(d["nome"]); g.children.link(col)
    montar(d, col)
    vazio = bpy.data.objects.new("Pipa_" + d["nome"], None); vazio.empty_display_size = 0.1; col.objects.link(vazio); vazio.location = (gx, 0, gz)
    for o in col.objects:
        if o is not vazio: o.parent = vazio
    print("montada", d["nome"], len(col.objects), "objetos")
# conferência: triângulos
dg = bpy.context.evaluated_depsgraph_get(); tris = 0
for o in bpy.data.objects:
    if o.type == 'MESH': e = o.evaluated_get(dg); me = e.to_mesh(); tris += sum(len(p.vertices) - 2 for p in me.polygons); e.to_mesh_clear()
print("objetos", len(bpy.data.objects), "triângulos", tris)
bpy.ops.wm.save_as_mainfile(filepath=SAIDA)
print("salvo", SAIDA)
