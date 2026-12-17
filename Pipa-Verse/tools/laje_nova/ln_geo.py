# Laje Nova (05/10/2026): utilitários de geometria para o gerador do bairro.
# Planta em pixels da vista superior aprovada (1536x1024): X=(px-768)*S, Y=(512-py)*S, S=0,15 m/px.
import bpy, bmesh, math
from mathutils import Vector

S = 0.15

def P(px, py):
    return ((px - 768) * S, (512 - py) * S)

def colecao(nome, pai=None):
    c = bpy.data.collections.get(nome)
    if not c:
        c = bpy.data.collections.new(nome)
        (pai or bpy.context.scene.collection).children.link(c)
    return c

def mat(nome, cor, rough=0.8):
    m = bpy.data.materials.get(nome)
    if not m:
        m = bpy.data.materials.new(nome)
        m.use_nodes = True
    m.diffuse_color = (*cor, 1)
    b = m.node_tree.nodes.get("Principled BSDF")
    if b:
        b.inputs["Base Color"].default_value = (*cor, 1)
        b.inputs["Roughness"].default_value = rough
    return m

def objeto(nome, bm, mats, coll, pai=None):
    me = bpy.data.meshes.new(nome)
    bm.to_mesh(me); bm.free()
    for m in mats:
        me.materials.append(m)
    ob = bpy.data.objects.new(nome, me)
    coll.objects.link(ob)
    if pai:
        ob.parent = pai
    return ob

def vazio(nome, loc, coll, pai=None):
    e = bpy.data.objects.new(nome, None)
    e.empty_display_size = 1.5
    e.location = loc
    coll.objects.link(e)
    if pai:
        e.parent = pai
    return e

def _ccw(pts):
    a = sum(pts[i][0] * pts[i - 1][1] - pts[i - 1][0] * pts[i][1] for i in range(len(pts)))
    return pts if a < 0 else pts[::-1]  # soma acima = -2*área (convenção) -> garante CCW

def area(pts):
    return 0.5 * sum(pts[i - 1][0] * pts[i][1] - pts[i][0] * pts[i - 1][1] for i in range(len(pts)))

def prisma(bm, pts, z0, z1, mtop=0, mlado=1, base=False):
    """Polígono 2D (m) extrudado de z0 a z1. Topo com mtop, laterais com mlado."""
    if area(pts) < 0:
        pts = pts[::-1]
    vt = [bm.verts.new((x, y, z1)) for x, y in pts]
    vb = [bm.verts.new((x, y, z0)) for x, y in pts]
    f = bm.faces.new(vt); f.material_index = mtop
    n = len(pts)
    for i in range(n):
        j = (i + 1) % n
        g = bm.faces.new((vb[i], vb[j], vt[j], vt[i])); g.material_index = mlado
    if base:
        g = bm.faces.new(vb[::-1]); g.material_index = mlado
    return f

def caixa(bm, x0, y0, z0, x1, y1, z1, m=0, mtop=None):
    pts = [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
    prisma(bm, pts, z0, z1, m if mtop is None else mtop, m, base=True)

def caixa_rot(bm, c, comp, larg, z0, z1, ang, m=0):
    ca, sa = math.cos(ang), math.sin(ang)
    pts = []
    for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        lx, ly = sx * comp / 2, sy * larg / 2
        pts.append((c[0] + lx * ca - ly * sa, c[1] + lx * sa + ly * ca))
    prisma(bm, pts, z0, z1, m, m, base=True)

def cilindro(bm, c, r, z0, z1, m=0, seg=16):
    pts = [(c[0] + r * math.cos(2 * math.pi * i / seg), c[1] + r * math.sin(2 * math.pi * i / seg)) for i in range(seg)]
    prisma(bm, pts, z0, z1, m, m, base=True)

def catmull(pts, passo=1.0):
    """Suaviza polilinha (lista de (x,y[,z])) com Catmull-Rom, amostras a ~passo m."""
    if len(pts) < 3:
        return [tuple(p) for p in pts]
    P_ = [Vector(p) for p in pts]
    P_ = [P_[0] * 2 - P_[1]] + P_ + [P_[-1] * 2 - P_[-2]]
    out = []
    for i in range(1, len(P_) - 2):
        p0, p1, p2, p3 = P_[i - 1], P_[i], P_[i + 1], P_[i + 2]
        n = max(2, int((p2 - p1).length / passo))
        for k in range(n):
            t = k / n
            q = 0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3)
            out.append(tuple(q))
    out.append(tuple(P_[-2]))
    return out

def normais(pts):
    ns = []
    for i in range(len(pts)):
        a = Vector(pts[max(0, i - 1)][:2]); b = Vector(pts[min(len(pts) - 1, i + 1)][:2])
        d = (b - a).normalized()
        ns.append(Vector((-d.y, d.x)))
    return ns

def faixa(bm, pts, a, b, h, m=0, zfix=None):
    """Faixa sólida entre os desvios laterais a..b (m) ao longo da linha pts (x,y,z).
    Topo em z(pt)+h; fundo em z(pt) (ou zfix). Gera topo, laterais e pontas."""
    ns = normais(pts)
    top_a, top_b, bot_a, bot_b = [], [], [], []
    for p, n in zip(pts, ns):
        z = p[2]
        zb = z if zfix is None else zfix
        pa = Vector(p[:2]) + n * a; pb = Vector(p[:2]) + n * b
        top_a.append(bm.verts.new((pa.x, pa.y, z + h))); top_b.append(bm.verts.new((pb.x, pb.y, z + h)))
        bot_a.append(bm.verts.new((pa.x, pa.y, zb))); bot_b.append(bm.verts.new((pb.x, pb.y, zb)))
    for i in range(len(pts) - 1):
        for quad in ((top_a[i], top_b[i], top_b[i + 1], top_a[i + 1]),
                     (bot_a[i], top_a[i], top_a[i + 1], bot_a[i + 1]),
                     (top_b[i], bot_b[i], bot_b[i + 1], top_b[i + 1])):
            try:
                f = bm.faces.new(quad); f.material_index = m
            except ValueError:
                pass
    for i, s in ((0, 1), (len(pts) - 1, -1)):
        q = (bot_a[i], bot_b[i], top_b[i], top_a[i]) if s > 0 else (top_a[i], top_b[i], bot_b[i], bot_a[i])
        try:
            f = bm.faces.new(q); f.material_index = m
        except ValueError:
            pass
    bm.normal_update()

def comprimento(pts):
    return sum((Vector(pts[i + 1][:2]) - Vector(pts[i][:2])).length for i in range(len(pts) - 1))

def reamostrar(pts, passo):
    """Pontos a cada 'passo' m ao longo da polilinha (x,y,z)."""
    out = [pts[0]]; acum = 0.0; alvo = passo
    for i in range(len(pts) - 1):
        a, b = Vector(pts[i]), Vector(pts[i + 1])
        L = (Vector(b[:2]) - Vector(a[:2])).length
        while acum + L >= alvo and L > 0:
            t = (alvo - acum) / L
            out.append(tuple(a.lerp(b, t)))
            alvo += passo
        acum += L
    return out
