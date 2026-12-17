# Laje Nova — gerador parte 2: prédios (um Empty por prédio, peças como filhos), com janelas/portas/caixas do 02_correcoes_0310.
import bpy, bmesh, math, random, sys, importlib
from mathutils import Vector, Matrix
D = r"D:\Pipa Verse\Pipa-Verse\tools\laje_nova"
if D not in sys.path: sys.path.insert(0, D)
import ln_base
from ln_geo import *
from ln_planta import *
from ln_base import M, srgb, limpar, pm

# ------------------------------------------------------------------ instâncias da Biblioteca_assets (malha compartilhada)
_BASE = {}
def base_lib(nome):
    if nome not in _BASE:
        o = bpy.data.objects[nome]
        bb = [o.matrix_world @ Vector(c) for c in o.bound_box]
        mn = Vector([min(v[i] for v in bb) for i in range(3)]); mx = Vector([max(v[i] for v in bb) for i in range(3)])
        _BASE[nome] = (o, Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z)), mx - mn)
    return _BASE[nome]

def inst(nome_obj, lib, pos, yaw, col, pai=None, esc=(1, 1, 1)):
    o, c, _ = base_lib(lib)
    ob = bpy.data.objects.new(nome_obj, o.data)
    col.objects.link(ob)
    M4 = Matrix.Translation(Vector(pos)) @ Matrix.Rotation(yaw, 4, 'Z') @ Matrix.Diagonal((*esc, 1)) @ Matrix.Translation(-c) @ o.matrix_world
    if pai: ob.parent = pai
    ob.matrix_world = M4
    return ob

def dentro(p, poly):
    x, y = p; ins = False
    for i in range(len(poly)):
        x1, y1 = poly[i - 1]; x2, y2 = poly[i]
        if (y1 > y) != (y2 > y) and x < (x2 - x1) * (y - y1) / (y2 - y1) + x1: ins = not ins
    return ins

def mat_parede(cor): return mat("LN_Parede_" + cor, srgb(cor), 0.9)

LONAS = ["c8402f", "2f8a4a", "e2b23a", "3a6fc8", "d9733a"]
NIVEIS_ACIMA = {Z_BAIXO: NIVEL_MEDIO, Z_MEDIO: NIVEL_ALTO, Z_ALTO: None}

def etapa_predios():
    col = limpar("LN_Predios")
    rnd = random.Random(11)
    rects = {p[0]: (P(p[1], p[4]), P(p[3], p[2])) for p in PREDIOS}   # (min, max) em metros
    # Empties primeiro (pé do prédio), depois update — regra do matrix_world
    vazios = {}
    for nome, x0, y0, x1, y1, zb, nand, cor, frente, ex in PREDIOS:
        (ax, ay), (bx, by) = rects[nome]
        vazios[nome] = vazio("Predio_" + nome, ((ax + bx) / 2, (ay + by) / 2, zb), col)
    bpy.context.view_layer.update()
    m_band, m_tel, m_lajeR, m_rod, m_sol, m_ac = M("pilar"), mat("LN_Terracota", srgb("c46a42")), mat("LN_Laje_telhado", srgb("9d9382")), M("muro"), mat("LN_Solar", srgb("23324f"), 0.3), M("concreto")
    n_jan = 0
    for nome, x0, y0, x1, y1, zb, nand, cor, frente, ex in PREDIOS:
        (ax, ay), (bx, by) = rects[nome]
        e = vazios[nome]; e["andares"] = nand; e["cota_base"] = zb
        e["acesso_telhado"] = "publico" if "a" in ex else "privado"
        e["uso"] = "loja" if "l" in ex else "residencia"
        H = nand * PE_DIREITO; zt = zb + H
        plat = GUARDA if "a" in ex else 0.6
        bm = bmesh.new()
        caixa(bm, ax, ay, zb - 0.6, bx, by, zt, 0, mtop=2)                                    # corpo (desce 0,6 para não flutuar)
        caixa(bm, ax - 0.05, ay - 0.05, zb - 0.6, bx + 0.05, by + 0.05, zb + 0.45, 3)         # rodapé
        for k in range(1, nand + 1):                                                          # cintas de laje por andar
            z = zb + k * PE_DIREITO
            caixa(bm, ax - 0.1, ay - 0.1, z - 0.3, bx + 0.1, by + 0.1, z, 1)
        t = 0.25                                                                              # platibanda
        for (cx0, cy0, cx1, cy1) in ((ax, ay, bx, ay + t), (ax, by - t, bx, by), (ax, ay + t, ax + t, by - t), (bx - t, ay + t, bx, by - t)):
            caixa(bm, cx0, cy0, zt, cx1, cy1, zt + plat, 1)
        if "t" in ex:
            caixa(bm, ax + t, ay + t, zt, bx - t, by - t, zt + 0.04, 4)
        if "s" in ex:
            for i in range(3):
                c = Vector(((ax + bx) / 2 - 2 + i * 2, (ay + by) / 2))
                caixa_rot(bm, c, 1.0, 1.7, zt + 0.3, zt + 0.42, 0, 5)
        for i in range(rnd.randint(0, 2)):                                                    # condensadoras / casinhas
            cx = rnd.uniform(ax + 1.2, bx - 1.2); cy = rnd.uniform(ay + 1.2, by - 1.2)
            caixa(bm, cx - 0.45, cy - 0.3, zt, cx + 0.45, cy + 0.3, zt + 0.75, 6)
        corpo = objeto(f"{nome}_Corpo", bm, [mat_parede(cor), m_band, m_lajeR, m_rod, m_tel, m_sol, m_ac], col, e)
        corpo.matrix_world = Matrix.Identity(4)
        # fachadas: (ponto médio, normal, comprimento, direção)
        fach = {"S": (Vector(((ax + bx) / 2, ay)), Vector((0, -1)), bx - ax, Vector((1, 0))),
                "N": (Vector(((ax + bx) / 2, by)), Vector((0, 1)), bx - ax, Vector((-1, 0))),
                "L": (Vector((bx, (ay + by) / 2)), Vector((1, 0)), by - ay, Vector((0, 1))),
                "O": (Vector((ax, (ay + by) / 2)), Vector((-1, 0)), by - ay, Vector((0, -1)))}
        acima = NIVEIS_ACIMA.get(zb)
        for lado, (c, n, L, d) in fach.items():
            teste = c + n * 1.2
            if any(o != nome and r[0][0] < teste.x < r[1][0] and r[0][1] < teste.y < r[1][1] for o, r in rects.items() if PREDIOS[[p[0] for p in PREDIOS].index(o)][5] == zb):
                continue                                                                      # parede colada em outro prédio
            if acima and dentro(teste, pm(acima)):
                continue                                                                      # encostada no muro de contenção
            yaw = math.atan2(n.y, n.x) + math.pi / 2
            k = max(1, int((L - 1.0) / 2.8)); passo = L / k
            for f in range(nand):
                for i in range(k):
                    s = -L / 2 + passo * (i + 0.5)
                    if f == 0 and lado == frente and abs(s) < 1.6:
                        continue
                    p = c + d * s + n * 0.02
                    lib = "LIBM_AbGLB_janela_casa"
                    if f == 0 and "l" in ex and lado == frente:
                        lib = "LIBM_AbGLB_porta_loja"
                        inst(f"{nome}_Vitrine_{lado}{i}", lib, (p.x, p.y, zb), yaw, col, e); n_jan += 1
                        continue
                    inst(f"{nome}_Janela_{lado}{f}{i}", lib, (p.x, p.y, zb + f * PE_DIREITO + 0.95), yaw, col, e, (1.1, 1.1, 1.15)); n_jan += 1
            if lado == frente:
                p = c + n * 0.02
                inst(f"{nome}_Porta", "LIBM_AbGLB_porta_predio" if "l" not in ex else "LIBM_AbGLB_porta_loja", (p.x, p.y, zb), yaw, col, e, (0.92, 1, 0.93))
                e["porta"] = [round(v, 2) for v in (p.x, p.y, zb)]
                if "l" in ex:                                                                 # toldo de lona da loja (2,4 m livre)
                    bm = bmesh.new(); lw = min(L - 1.0, 6.0)
                    a0 = c + n * 0.05; a1 = c + n * 1.6
                    v = [bm.verts.new((*(a0 + d * -lw / 2), zb + 2.85)), bm.verts.new((*(a0 + d * lw / 2), zb + 2.85)),
                         bm.verts.new((*(a1 + d * lw / 2), zb + 2.45)), bm.verts.new((*(a1 + d * -lw / 2), zb + 2.45))]
                    bm.faces.new(v)
                    w = [bm.verts.new((*(a1 + d * -lw / 2), zb + 2.45)), bm.verts.new((*(a1 + d * lw / 2), zb + 2.45)),
                         bm.verts.new((*(a1 + d * lw / 2), zb + 2.2)), bm.verts.new((*(a1 + d * -lw / 2), zb + 2.2))]
                    bm.faces.new(w)
                    objeto(f"{nome}_Toldo", bm, [mat("LN_Lona_" + LONAS[sum(map(ord, nome)) % 5], srgb(LONAS[sum(map(ord, nome)) % 5]), 0.7)], col, e).matrix_world = Matrix.Identity(4)
        if "c" in ex or "r" in ex:                                                            # caixa d'água: diâmetro 0,9 + 0,1·H (1,0–2,2 m)
            dia = max(1.0, min(2.2, 0.9 + 0.1 * (H + 1)))
            p = (bx - dia / 2 - 0.7, by - dia / 2 - 0.7, zt)
            if "r" in ex:
                bm = bmesh.new(); cilindro(bm, p[:2], dia / 2, zt, zt + dia * 0.65, 0, 20)
                objeto(f"{nome}_CaixaDagua", bm, [mat("LN_Caixa_vermelha", srgb("c0392b"), 0.5)], col, e).matrix_world = Matrix.Identity(4)
            else:
                inst(f"{nome}_CaixaDagua", "LIB_CaixaDagua", p, rnd.uniform(0, 6.28), col, e, (dia / 2.19,) * 3)
    print("predios", len(PREDIOS), "aberturas", n_jan)

ETAPAS = {"predios": etapa_predios}
