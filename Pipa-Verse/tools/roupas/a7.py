# farda do policial IDÊNTICA à foto (29/10, medidas tiradas da foto recortada; texto em português "POLÍCIA"):
# camisa: gola social, vista com 4 botões prateados, 2 bolsos 7,5 x 12,7 cm com lapela em V e botão, etiqueta POLÍCIA
# 6,7 x 3,7 cm sobre o bolso esquerdo, platinas com botão, cordão prateado TRANÇADO do ombro esquerdo com ponteira,
# manga larga e reta com barra virada, barra redonda; calça reta com vinco e barra redonda; boné com escudo de topo em bico.
import bpy, sys, importlib, numpy as np, bmesh; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, calca, bone, detalhes as dt, foto
for m in (camisa, calca, bone, dt, foto): importlib.reload(m)
from mathutils import Vector
AZUL = (0.035, 0.045, 0.085, 1)
for ob_ in bpy.data.collections['Corpo_M'].objects:
    if ob_.get('papel') == 'roupa': ob_.hide_viewport = True
P = dict(camisa.POLICIAL, manga=0.80, manga_reta=True, folga_aba=0.0045, pe_gola=0.026, folga_pescoco=0.007, aba_gola=0.042,
         abre_aba=0.004, z_gola_costas=1.178, z_gola_lados=1.184, z_gola_frente=1.140)
bm = camisa.base(P)
camisa.endireitar_boca(bm, P, trecho=0.065)
lay = bm.faces.layers.int.new('peca')
camisa.gola(bm, P)
for l in camisa.lacos_borda(bm):
    if sum(v.co.z for v in l) / len(l) < 0.9: camisa.barra_horizontal(bm, l)
camisa.barra_manga(bm, P, punho=0.014, fora=0.0009)


def so_tags(bm, tags):
    t = bmesh.new(); m = {}; lay_ = bm.faces.layers.int.get('peca')
    for f in bm.faces:
        if f[lay_] not in tags: continue
        vv = []
        for v in f.verts:
            if v not in m: m[v] = t.verts.new(v.co)
            vv.append(m[v])
        try: t.faces.new(vv)
        except ValueError: pass
    r = dt.bvh(t); t.free(); return r


# vista (3,4 cm) só no tecido; a gola passa por cima dela
alvo = so_tags(bm, {0})
O, D = dt.frente(-0.017, 0.017, P['z_barra'] + 0.004, 1.136, 4, 37)
dt.grade(bm, alvo, O, D, eleva=0.0011, tag=1)
vista = so_tags(bm, {1})
for v in set(v for f in bm.faces if f[lay] == 9 for v in f.verts):
    ax_ = abs(v.co.x)
    if ax_ > 0.040: continue
    h = vista.ray_cast(Vector((max(-0.016, min(0.016, v.co.x)), v.co.y - 0.05, v.co.z)), Vector((0, 1, 0)), 0.1)
    if h[0] is None or abs(h[0].y - v.co.y) > 0.02: continue
    w = 1.0 if ax_ < 0.016 else 1 - ((ax_ - 0.016) / 0.024) ** 2
    if v.co.y > h[0].y - 0.0015: v.co.y += (h[0].y - 0.0015 - v.co.y) * w
# etiqueta POLÍCIA 6,7 x 3,7 cm no peito direito do boneco (−X), entre a cava e os botões (lugar pedido pelo Eduardo)
O, D = dt.frente(-0.100, -0.033, 1.022, 1.059, 12, 7)   # 29/10: Eduardo pediu no peito direito, entre o 1º e o 2º botão
dt.grade(bm, alvo, O, D, eleva=0.0022, tag=6)
alvo = dt.bvh(bm)
# bolsos 7,5 x 12,7 cm (foto), x 5,5..13 cm do centro, z 0,836..0,963
for lado in (1, -1):
    x0, x1 = sorted((lado * 0.047, lado * 0.122))
    O, D = dt.frente(x0, x1, 0.836, 0.963, 16, 26)
    dt.grade(bm, alvo, O, D, eleva=0.0016, tag=3)
alvo = dt.bvh(bm)
# lapelas em V: topo 0,968; laterais descem até 0,932; ponta no meio em 0,898 (foto)
for lado in (1, -1):
    x0, x1 = sorted((lado * 0.044, lado * 0.125))
    NI, NJ = 17, 9
    O = []
    for i in range(NI):
        u = i / (NI - 1); zb = 0.932 - (0.932 - 0.898) * (1 - abs(u - 0.5) * 2)
        O.append([Vector((x0 + (x1 - x0) * u, -0.4, zb + (0.968 - zb) * j / (NJ - 1))) for j in range(NJ)])
    D = [[Vector((0, 1, 0))] * NJ for _ in range(NI)]
    dt.grade(bm, alvo, O, D, eleva=0.0034, tag=4)
alvo = dt.bvh(bm)
# platinas: do pé da gola até a costura do ombro, 4 cm, botão perto da gola
for lado in (1, -1):
    O, Dd = [], []
    for i in range(4):
        O.append([Vector((lado * (0.060 + 0.090 * j / 9), 0.024 + 0.042 * i / 3, 1.40)) for j in range(10)]); Dd.append([Vector((0, 0, -1))] * 10)
    dt.grade(bm, alvo, O, Dd, eleva=0.0030, tag=5)
alvo = dt.bvh(bm)
# botões prateados: 4 na vista (alturas da foto), 1 em cada lapela logo acima da ponta, 1 em cada platina
botoes = [(Vector((0.002, -0.5, z)), Vector((0, 1, 0))) for z in (1.090, 0.988, 0.883, 0.768)]
botoes += [(Vector((lado * 0.0845, -0.5, 0.913)), Vector((0, 1, 0))) for lado in (1, -1)]
botoes += [(Vector((lado * 0.072, 0.045, 1.40)), Vector((0, 0, -1))) for lado in (1, -1)]
for p, d in botoes: dt.botao(bm, alvo, p, d, raio=0.0068, alto=0.0030, tag=7)


# cordão trançado: sai da ponta da platina esquerda, desce pela frente perto da cava até a altura do bolso (0,867)
# e volta por baixo do braço; ponteira de metal pendurada no laço
def caminho(pts_ctrl, n, folga):
    out = []
    for k in range(n):
        t = k / (n - 1); m = len(pts_ctrl) - 1; s = min(m - 1e-6, t * m); i = int(s); f = s - i
        q = pts_ctrl[i].lerp(pts_ctrl[i + 1], f * f * (3 - 2 * f))
        h = alvo.find_nearest(q); nn = h[1] if h[1].dot(q - Vector((0, 0.03, q.z))) > 0 else -h[1]
        out.append(h[0] + nn * folga)
    for _ in range(3): out = [out[0]] + [(out[i - 1] + out[i] * 2 + out[i + 1]) / 4 for i in range(1, len(out) - 1)] + [out[-1]]
    return out


# um laço só, em U: entra na platina pela frente, desce até 0,867, faz a curva e sobe por fora até a platina
ctrl = [Vector((0.124, 0.036, 1.142)), Vector((0.112, -0.030, 1.090)), Vector((0.112, -0.065, 1.000)), Vector((0.113, -0.072, 0.920)),
        Vector((0.115, -0.072, 0.874)), Vector((0.120, -0.071, 0.866)), Vector((0.124, -0.069, 0.880)), Vector((0.124, -0.067, 0.940)),
        Vector((0.122, -0.060, 1.020)), Vector((0.121, -0.024, 1.095)), Vector((0.134, 0.036, 1.142))]
def catmull(ps, n):
    out = []
    for k in range(n):
        t = k / (n - 1) * (len(ps) - 1); i = min(int(t), len(ps) - 2); f = t - i
        p0, p1, p2, p3 = ps[max(i - 1, 0)], ps[i], ps[i + 1], ps[min(i + 2, len(ps) - 1)]
        out.append(0.5 * ((2 * p1) + (-p0 + p2) * f + (2 * p0 - 5 * p1 + 4 * p2 - p3) * f * f + (-p0 + 3 * p1 - 3 * p2 + p3) * f ** 3))
    return out
# o cordão pende livre: curva no ar e só é empurrado para fora onde chegaria a menos de 6 mm do tecido (raio a partir do
# eixo do tronco); nunca colado no ponto "mais perto" (que pulava entre tronco e manga na cava)
laco = catmull(ctrl, 220)
for _ in range(8):
    novo = []
    for q in laco:
        d = Vector((q.x, q.y - 0.03, 0)).normalized()
        h = alvo.ray_cast(Vector((0, 0.03, q.z)) + d * 0.35, -d, 0.4)
        if h[0] is not None and (q - Vector((0, 0.03, q.z))).length < (h[0] - Vector((0, 0.03, q.z))).length + 0.0060:
            q = h[0] + d * 0.0060
        novo.append(q)
    laco = [novo[0]] + [(novo[i - 1] + novo[i] * 2 + novo[i + 1]) / 4 for i in range(1, len(novo) - 1)] + [novo[-1]]
dt.tubo(bm, laco, raio=0.0032, seg=10, tag=8)      # trança = normal map
fundo = min(laco, key=lambda p: p.z)
dt.tubo(bm, [fundo + Vector((0, -0.002, -0.003 - 0.0045 * k)) for k in range(6)], raio=0.0026, seg=10, tag=8)   # ponteira
o = camisa.objeto('Camisa_policial', bm, 'Policial', AZUL)
cores = {0: AZUL, 1: AZUL, 3: AZUL, 4: AZUL, 5: AZUL, 9: AZUL, 10: AZUL, 11: AZUL, 6: (0.30, 0.31, 0.34, 1), 7: (0.75, 0.75, 0.78, 1), 8: (0.8, 0.8, 0.82, 1)}
o.data.materials.clear(); ordem = sorted(cores)
for k in ordem:
    m = bpy.data.materials.get(f'ver_pol_{k}') or bpy.data.materials.new(f'ver_pol_{k}'); m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = cores[k]
    b.inputs['Metallic'].default_value = 1.0 if k in (7, 8) else 0.0; b.inputs['Roughness'].default_value = 0.3 if k in (7, 8) else 0.8
    m.use_backface_culling = False; o.data.materials.append(m)
la = o.data.attributes.get('peca')
for p in o.data.polygons: p.material_index = ordem.index(la.data[p.index].value) if la.data[p.index].value in ordem else 0
print('camisa policial', len(o.data.vertices), 'vért', sum(len(p.vertices) - 2 for p in o.data.polygons), 'tri')
# calça reta com vinco na frente e atrás, barra redonda
Pc = dict(calca.POLICIAL, vinco=0.0014)
bm = calca.base(Pc); bm.faces.layers.int.new('peca')
for l in camisa.lacos_borda(bm):
    z = sum(v.co.z for v in l) / len(l)
    if z < 0.5: camisa.barra_horizontal(bm, l, esp=0.0032, fundo=0.025)
    else: camisa.bainha(bm, l, comp=0.010)
dt.faixa_corte(bm, (0, 0, 0), (0, 0, 1), Pc['z_cos'] - 0.036, Pc['z_cos'] + 0.001, eleva=0.0015, tag=3)
alvo = dt.bvh(bm)
for a in (-62, -118, -10, -170, 55, 125):
    dt.passante(bm, alvo, a, Pc['z_cos'] - 0.040, Pc['z_cos'] + 0.002)
oc = camisa.objeto('Calca_policial', bm, 'Policial', AZUL)
print('calça policial', len(oc.data.vertices), 'vért', sum(len(p.vertices) - 2 for p in oc.data.polygons), 'tri')
# boné com escudo de topo em bico (mesmo contorno da arte)
Pb = dict(bone.POLICIAL); cr = bone.cranio_bvh()
bm = bmesh.new(); bm.faces.layers.int.new('peca')
vs, topo = bone.copa(bm, Pb, cr)
bone.dobra_copa(bm, vs)
bone.aba(bm, Pb, vs); bone.botao_topo(bm, topo)
alvo = dt.bvh(bm)


def larg_escudo(v): return 1.0 if v > 0.74 else max(0.04, (v / 0.74) ** 0.55)
def topo_escudo(u): return 1.0 - 0.13 * abs(2 * u - 1) ** 1.3


NU, NV = 15, 18
O = []
for i in range(NU):
    u = i / (NU - 1); col = []
    for j in range(NV):
        v = topo_escudo(u) * j / (NV - 1)
        col.append(Vector((0.030 * (2 * u - 1) * larg_escudo(v), -0.4, 1.436 + 0.058 * v)))
    O.append(col)
D = [[Vector((0, 1, 0))] * NV for _ in range(NU)]
dt.grade(bm, alvo, O, D, eleva=0.0018, tag=6)
ob = camisa.objeto('Bone_policial', bm, 'Policial', AZUL)
ob.data.materials.clear()
for k, cc in ((0, AZUL), (6, (0.30, 0.31, 0.34, 1))):
    m = bpy.data.materials.get(f'ver_polb_{k}') or bpy.data.materials.new(f'ver_polb_{k}'); m.use_nodes = True
    m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = cc; m.use_backface_culling = False; ob.data.materials.append(m)
lb = ob.data.attributes.get('peca')
for p in ob.data.polygons: p.material_index = 1 if lb.data[p.index].value == 6 else 0
print('boné policial', len(ob.data.vertices), 'vért', sum(len(p.vertices) - 2 for p in ob.data.polygons), 'tri')
for x in bpy.data.collections['Policial'].objects: x.location.x = 1.2

exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/roupas/arte_previa.py", encoding="utf-8").read())
