# FASE 5 — paisagismo e mobiliário: palmeiras e arbustos do mapa aprovado (malhas compartilhadas), canteiros,
# postes de luz (PosteGLB do bairro) só nas calçadas externas, faixas de pedestre, balizadores.
# Nada acima do gramado (área de voo): palmeiras só fora do anel do campo.
import bpy, bmesh, sys, importlib, math, random
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\arena")
import arena_lib as L; importlib.reload(L)
import arena_arco as AR; importlib.reload(AR)
from arena_lib import *
from arena_arco import *

apagar(colecoes=("09_Paisagismo", "10_Mobiliario"))
c_pz = colecao("09_Paisagismo"); c_mb = colecao("10_Mobiliario")
raiz_pz = empty("Paisagismo", (0, 0, 0), c_pz); raiz_mb = empty("Mobiliario", (0, 0, 0), c_mb)
rnd = random.Random(7)
PALMAS = ["PalmeiraAsset"] if bpy.data.meshes.get("PalmeiraAsset") else [m for m in ("palmeira", "palmeira.001", "palmeira.002", "palmeira.003") if bpy.data.meshes.get(m)]
ARBUSTOS = [m for m in ("Mata_SM_FoliageBush_01_5497_lite", "Mata_SM_Bush_01_5512_lite") if bpy.data.meshes.get(m)]
cont = {"palma": 0, "arbusto": 0, "poste": 0}


def palma(x, y, z, escala=1.0):
    me = bpy.data.meshes[rnd.choice(PALMAS)]
    zmin = min(v.co.z for v in me.vertices[:200]) if len(me.vertices) else 0
    ob = bpy.data.objects.new(f"Palmeira_{cont['palma']:03d}", me); c_pz.objects.link(ob)
    ob.scale = (escala, escala, escala)
    ob.location = (x, y, z - (-4.34 if me.name == "palmeira" else -me.vertices[0].co.z * 0 - 4.4) * escala)
    ob.rotation_euler = (0, 0, rnd.uniform(0, 6.283))
    pendurar(ob, raiz_pz); cont["palma"] += 1
    return ob


def arbusto(x, y, z, escala=1.0):
    if not ARBUSTOS: return
    me = bpy.data.meshes[rnd.choice(ARBUSTOS)]
    ob = bpy.data.objects.new(f"Arbusto_{cont['arbusto']:03d}", me); c_pz.objects.link(ob)
    ob.scale = (escala, escala, escala); ob.location = (x, y, z + 0.19 * escala); ob.rotation_euler = (0, 0, rnd.uniform(0, 6.283))
    pendurar(ob, raiz_pz); cont["arbusto"] += 1


# base real das palmeiras: z mínimo de cada malha
BASE = {m: min(v.co.z for v in bpy.data.meshes[m].vertices) for m in PALMAS}


def palma(x, y, z, escala=1.0):
    nome = rnd.choice(PALMAS); me = bpy.data.meshes[nome]
    ob = bpy.data.objects.new(f"Palmeira_{cont['palma']:03d}", me); c_pz.objects.link(ob)
    ob.scale = (escala, escala, escala); ob.location = (x, y, z - BASE[nome] * escala)
    ob.rotation_euler = (0, 0, rnd.uniform(0, 6.283))
    pendurar(ob, raiz_pz); cont["palma"] += 1
    return ob


def vaso_palma(x, y, z, lado=1.6):
    canteiro(f"Canteiro_palma_{cont['palma']:03d}", c_pz, x - lado / 2, x + lado / 2, y - lado / 2, y + lado / 2, z, raiz_pz, alt=0.5, plantas=False)
    palma(x, y, z + 0.52, rnd.uniform(0.85, 1.05))


# ---- 1. anel da frente (sobre a plataforma, entre o anel e os portões): fileira de palmeiras em vasos
for g in range(214, 330, 8):
    if 254 <= g <= 286: continue
    p = ponto_arco(ANEL_A, ANEL_B, g, 3.5)
    vaso_palma(p.x, p.y, PLAT)
# duas fileiras ladeando o eixo portões → plataforma da frente
for y in (-70, -78, -86):
    for x in (-9, 9):
        vaso_palma(x, y, PLAT)

# ---- 2. praça de entrada: canteiros com palmeira nos dois lados das escadarias e canteiro baixo no centro
for x in (-38.6, 38.6):
    for y in (-110.5, -116.5):
        canteiro(f"Praca_Canteiro_{x}_{y}", c_pz, x - 2.4, x + 2.4, y - 2.4, y + 2.4, CALC_Z, raiz_pz, alt=0.6, semente=int(x + y))
        palma(x, y, CALC_Z + 0.62, 1.0)
canteiro("Praca_Canteiro_central", c_pz, -6, 6, -126, -122, CALC_Z, raiz_pz, alt=0.45, semente=3)
for x in (-60, -50, 50, 60):
    vaso_palma(x, -111, CALC_Z)

# ---- 3. canteiros com plantas nos terraços do fundo e ao lado das escadas do pátio/apoio
for g in range(82, 99, 3):
    if 87 < g < 93: continue
    for k in range(4):
        p = ponto_arco(CAMPO_A, CAMPO_B, g, 11.5 + k * 3.0)
        arbusto(p.x, p.y, PLAT + (k + 1) * 0.75 + 0.06, rnd.uniform(0.6, 0.9))
for x in (-97.5, 97.5):
    for y in (-68, -71):
        arbusto(x, y, CALC_Z, 0.8)

# ---- 4. atrás das arquibancadas (passeio externo da plataforma): palmeiras espaçadas
for ga, gb, fundo in ((100, 215, 21.94), (-35, 80, 17.08)):
    g = ga + 6
    while g < gb - 4:
        p = ponto_arco(ARQ_IN_A, ARQ_IN_B, g, fundo + 6.0)
        # não cair sobre as escadas de trás (±25° do centro)
        gc = (ga + gb) / 2
        if abs(abs(g - gc) - 25) > 4:
            if abs(p.x) < EXT_A - 2:
                vaso_palma(p.x, p.y, PLAT)
        g += 9

# ---- 5. calçada externa: palmeiras e postes alternados; balizadores na calçada interna da praça
PLATA = [(-41, -95), (41, -95)] + elipse(EXT_A, EXT_B, -62, 242, 76)
COMPLEXO = casco(PLATA + [(-150, -116), (-100, -127), (-55, -132), (0, -133), (55, -132), (100, -127), (150, -116), (150, 5), (-150, 5)])
ext = reamostrar(deslocar(COMPLEXO, 19.0), 14.0)
cen = deslocar(COMPLEXO, 10.0)
me_poste = bpy.data.meshes.get("PosteGLB_Simples")
for i, (x, y) in enumerate(ext):
    if i % 2 == 0:
        palma(x, y, CALC_Z, rnd.uniform(0.85, 1.0))
    elif me_poste:
        ob = bpy.data.objects.new(f"Poste_{cont['poste']:02d}", me_poste); c_mb.objects.link(ob)
        ob.location = (x, y, CALC_Z)
        # braço (−X local) apontando para a rua: direção do centro da via mais próximo
        q = min(cen, key=lambda c: (c[0] - x) ** 2 + (c[1] - y) ** 2)
        ang = math.atan2(q[1] - y, q[0] - x)
        ob.rotation_euler = (0, 0, ang + math.pi)
        pendurar(ob, raiz_mb); cont["poste"] += 1
# calçada interna: postes também (lado do complexo), a cada 4º ponto, fora da praça central
inn = reamostrar(deslocar(COMPLEXO, 1.5), 28.0)
for x, y in inn:
    if me_poste and not (-60 < x < 60 and y < -100):
        ob = bpy.data.objects.new(f"Poste_{cont['poste']:02d}", me_poste); c_mb.objects.link(ob)
        ob.location = (x, y, CALC_Z)
        q = min(cen, key=lambda c: (c[0] - x) ** 2 + (c[1] - y) ** 2)
        ob.rotation_euler = (0, 0, math.atan2(q[1] - y, q[0] - x) + math.pi)
        pendurar(ob, raiz_mb); cont["poste"] += 1
# balizadores (0,9 m) ao longo da frente da praça
bm = bmesh.new()
borda = reamostrar(deslocar(COMPLEXO, 0.6), 2.5)
nb = 0
for x, y in borda:
    if y < -100 and -100 < x < 100:
        bm_cilindro(bm, x, y, CALC_Z, CALC_Z + 0.9, 0.11, 0.09, lados=8); nb += 1
objeto("Balizadores", bm, mat("ferro"), c_mb, raiz_mb)

# ---- 6. faixas de pedestre: em frente aos 3 lances da escadaria e nas 4 esquinas (perpendiculares à rua)
bm = bmesh.new()
a_in = deslocar(COMPLEXO, 3.0); a_out = deslocar(COMPLEXO, 17.0)
def zebra(p_in, p_out, larg=4.0):
    p_in, p_out = Vector(p_in), Vector(p_out); d = (p_out - p_in); Lz = d.length; d.normalize(); f = Vector((-d.y, d.x))
    n = int(larg / 0.8)
    for k in range(n):
        o = -larg / 2 + k * 0.8 + 0.2
        a = p_in + f * o; b = p_in + f * (o + 0.4)
        bm.faces.new([bm.verts.new((*a, RUA_Z + 0.006)), bm.verts.new((*(a + d * Lz), RUA_Z + 0.006)),
                      bm.verts.new((*(b + d * Lz), RUA_Z + 0.006)), bm.verts.new((*b, RUA_Z + 0.006))])
def ponto_mais_prox(poly, x, y): return min(poly, key=lambda c: (c[0] - x) ** 2 + (c[1] - y) ** 2)
for x in (-26.0, 0.0, 26.0, -120.0, 120.0):
    # projeta na borda sul: interpolação vertical simples
    y_in = max(p[1] for p in reamostrar(a_in, 1.0) if abs(p[0] - x) < 0.6 and p[1] < 0)
    y_out = max(p[1] for p in reamostrar(a_out, 1.0) if abs(p[0] - x) < 0.6 and p[1] < 0)
    zebra((x, y_in), (x, y_out), 6.0 if abs(x) < 30 else 4.0)
for y in (-60.0, 40.0):
    for sinal in (-1, 1):
        pts_in = [p for p in reamostrar(a_in, 1.0) if abs(p[1] - y) < 0.6 and p[0] * sinal > 0]
        pts_out = [p for p in reamostrar(a_out, 1.0) if abs(p[1] - y) < 0.6 and p[0] * sinal > 0]
        if pts_in and pts_out:
            xi = max(pts_in, key=lambda p: p[0] * sinal * -1)[0] if False else (min(p[0] for p in pts_in) if sinal < 0 else max(p[0] for p in pts_in))
            xo = (min(p[0] for p in pts_out) if sinal < 0 else max(p[0] for p in pts_out))
            zebra((xi, y), (xo, y), 4.0)
objeto("Faixas_pedestre", bm, mat("faixa_branca"), c_mb, raiz_mb)

print(cont, "balizadores", nb)
L.enquadrar((0, -60, 0), 210, 60, 0)
