# camisa do gari completa (geometria): base + gola + bainhas + vista embutida + faixas refletivas (tronco e mangas)
import bpy, sys, importlib, numpy as np; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, detalhes as dt, foto; importlib.reload(camisa); importlib.reload(dt); importlib.reload(foto)
from mathutils import Vector
P = dict(camisa.GARI, folga_aba=0.0045, pe_gola=0.026, folga_pescoco=0.007, aba_gola=0.042, abre_aba=0.004,
         z_gola_costas=1.178, z_gola_lados=1.184, z_gola_frente=1.140)
bm = camisa.base(P)
camisa.endireitar_boca(bm, P, trecho=0.065)
lay = bm.faces.layers.int.new('peca')
camisa.gola(bm, P)
for f in bm.faces:
    if f[lay] == 0 and min(v.co.z for v in f.verts) > 1.125 and all(abs(v.co.x) < 0.11 for v in f.verts): pass
for l in camisa.lacos_borda(bm):
    z = sum(v.co.z for v in l) / len(l)
    if z < 0.9: camisa.barra_horizontal(bm, l)   # barra da camisa (a boca da manga tem barra própria)
camisa.barra_manga(bm, P)
# vista embutida (frente, do pé da gola à barra), 3 cm, um pouco à direita do centro (lado do botão)
# a vista assenta só no tecido (sem a gola) e a gola passa POR CIMA dela (pontas não podem ser furadas pela vista)
import bmesh as _b
def so_tags(bm, tags):
    t = _b.new(); m = {}; lay_ = bm.faces.layers.int.get('peca')
    for f in bm.faces:
        if f[lay_] not in tags: continue
        vv = []
        for v in f.verts:
            if v not in m: m[v] = t.verts.new(v.co)
            vv.append(m[v])
        try: t.faces.new(vv)
        except ValueError: pass
    r = dt.bvh(t); t.free(); return r
alvo = so_tags(bm, {0})
O, D = dt.frente(-0.016, 0.016, P['z_barra'] + 0.004, 1.136, 4, 37)
dt.grade(bm, alvo, O, D, eleva=0.0012, tag=1)
vista = so_tags(bm, {1})
gola_v = set(v for f in bm.faces if f[lay] == 9 for v in f.verts)
from mathutils import Vector as _V
# a gola passa por cima da vista: em cada ponto da gola, a vista logo atrás dele (raio local, x preso na largura
# dela) + 1,5 mm; entrada suave dos lados (sem degrau na ponta da gola)
for v in gola_v:
    ax_ = abs(v.co.x)
    if ax_ > 0.040: continue
    xr = max(-0.015, min(0.015, v.co.x))
    h = vista.ray_cast(_V((xr, v.co.y - 0.05, v.co.z)), _V((0, 1, 0)), 0.1)
    if h[0] is None or abs(h[0].y - v.co.y) > 0.02: continue
    w = 1.0 if ax_ < 0.016 else 1 - ((ax_ - 0.016) / 0.024) ** 2
    alvo = h[0].y - 0.0015
    if v.co.y > alvo: v.co.y = v.co.y + (alvo - v.co.y) * w
# faixas refletivas (limão / prata / limão, 5 cm) feitas do próprio tecido: tronco na altura da foto e perto da boca da manga
from mathutils import Vector
dt.faixa_refletiva(bm, (0, 0, 0), (0, 0, 1), 0.773, 0.827, filtro=lambda co: camisa.braco(np.array(co)) is None, tags_base=(0, 1))
for lado in (1, -1):
    S, ax, L = camisa.eixo_braco(lado)
    s1 = P['manga'] * L - 0.014; s0 = s1 - 0.040
    dt.faixa_refletiva(bm, Vector(S), Vector(ax), s0, s1, filtro=lambda co, lado=lado: co.x * lado > 0.17)
o = camisa.objeto('Camisa_gari', bm, 'Gari', (0.85, 0.22, 0.04, 1))
# cor por peça, só para ver
LAR = (0.85, 0.22, 0.04, 1)
cores = {0: LAR, 1: (0.80, 0.20, 0.04, 1), 2: (0.75, 0.95, 0.10, 1), 9: LAR, 10: LAR, 11: LAR, 12: (0.62, 0.64, 0.66, 1)}
ordem = sorted(cores); mats = []
for k in ordem:
    c = cores[k]
    m = bpy.data.materials.get(f'ver_gari_{k}') or bpy.data.materials.new(f'ver_gari_{k}'); m.use_nodes = True
    m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = c; m.use_backface_culling = False
    mats.append(m)
o.data.materials.clear()
for m in mats: o.data.materials.append(m)
la = o.data.attributes.get('peca')
for p in o.data.polygons: p.material_index = ordem.index(la.data[p.index].value) if la.data[p.index].value in ordem else 0
print('camisa', len(o.data.vertices), 'vért', sum(len(p.vertices)-2 for p in o.data.polygons), 'tri')
foto.ver('a4_frente', ['Corpo_F', 'Gari'], 'frente')
foto.ver('a4_34', ['Corpo_F', 'Gari'], '34')
foto.ver('a4_costas', ['Corpo_F', 'Gari'], 'costas')
foto.ver('a4_manga', ['Corpo_F', 'Gari'], 'frente', perto=((0.26, 0.0, 1.0), 0.35))
