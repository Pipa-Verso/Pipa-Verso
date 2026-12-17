# FASE 1 — chão: terreno, plataforma da arena (z 3,15), gramado oval, passeio do anel, praça de entrada, ruas e calçadas.
import bpy, bmesh, sys, importlib, math
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\arena")
import arena_lib as L; importlib.reload(L)
from arena_lib import *

# limpeza de sobras da biblioteca que não serão usadas (traves de futebol, empties vazios)
for n in ("Trave_1", "arvore_palmeira", "arvore_media", "arvore_grande", "Degrau_C778"):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
apagar(colecoes=("00_Chao", "07_Ruas"))
c_chao = colecao("00_Chao"); c_ruas = colecao("07_Ruas")

# ---- contorno da plataforma (anti-horário): frente com recuo do terraço dos portões, laterais dos pátios, fundo elíptico
PLATA = [(-41, -95), (41, -95)] + elipse(EXT_A, EXT_B, -62, 242, 76)[:-1] + [(EXT_A * math.cos(math.radians(242)), EXT_B * math.sin(math.radians(242)))]
PRACA = [(-150, -116), (-100, -127), (-55, -132), (0, -133), (55, -132), (100, -127), (150, -116), (150, 5), (-150, 5)]
COMPLEXO = casco(PLATA + PRACA)
L.PLATA, L.PRACA, L.COMPLEXO = PLATA, PRACA, COMPLEXO

# ---- terreno base
bm = bmesh.new(); bm_caixa(bm, -320, 320, -280, 260, -0.6, RUA_Z - 0.01, 0)
objeto("Terreno", bm, mat("terra"), c_chao)

# ---- plataforma maciça (lados = muro de arrimo de concreto escuro, tampo piso bege)
bm = bmesh.new(); bm_prisma(bm, PLATA, RUA_Z - 0.3, PLAT, mi=1, mi_topo=0)
objeto("Plataforma_arena", bm, [mat("piso_bege"), mat("concreto_escuro")], c_chao)

# ---- gramado oval + faixa laranja + passeio do anel (sobre o tampo)
e_campo = elipse(CAMPO_A, CAMPO_B, 0, 360, 96)[:-1]
bm = bmesh.new(); bm_prisma(bm, e_campo, PLAT - 0.02, PLAT + 0.02, mi=0)
objeto("Campo_grama", bm, mat("grama"), c_chao)
bm = bmesh.new(); bm_faixa(bm, elipse(CAMPO_A, CAMPO_B, 0, 360, 96), elipse(CAMPO_A + 1.5, CAMPO_B + 1.5, 0, 360, 96), PLAT + 0.012, 0)
objeto("Anel_faixa_laranja", bm, mat("piso_laranja"), c_chao)
bm = bmesh.new(); bm_faixa(bm, elipse(CAMPO_A + 1.5, CAMPO_B + 1.5, 0, 360, 96), elipse(ANEL_A, ANEL_B, 0, 360, 96), PLAT + 0.008, 0)
objeto("Anel_passeio", bm, mat("piso_claro"), c_chao)

# ---- praça de entrada (laje no nível da calçada) com faixas laranja em grelha
bm = bmesh.new(); bm_prisma(bm, COMPLEXO, RUA_Z - 0.05, CALC_Z, mi=0)
objeto("Praca_entrada", bm, mat("piso_bege"), c_chao)
bm = bmesh.new()
for x in range(-75, 76, 25):
    bm_caixa(bm, x - 0.6, x + 0.6, -128, -107.5, CALC_Z, CALC_Z + 0.006, 0)
for y in (-127, -117.5):
    bm_caixa(bm, -76, 76, y - 0.6, y + 0.6, CALC_Z, CALC_Z + 0.006, 0)
objeto("Praca_faixas", bm, mat("piso_laranja"), c_chao)

# ---- calçada interna (3 m), rua (14 m), calçada externa (4 m) em volta do complexo
C0 = reamostrar(COMPLEXO, 6.0)
def anel(d0, d1): return deslocar(COMPLEXO, d0), deslocar(COMPLEXO, d1)
a, b = anel(0.0, 3.0); bm = bmesh.new(); bm_faixa_solida(bm, a + [a[0]], b + [b[0]], RUA_Z - 0.05, CALC_Z, 0)
objeto("Calcada_interna", bm, mat("calcada"), c_ruas)
a, b = anel(3.0, 17.0); bm = bmesh.new(); bm_faixa(bm, a + [a[0]], b + [b[0]], RUA_Z, 0)
objeto("Rua_asfalto", bm, mat("asfalto"), c_ruas)
a, b = anel(17.0, 21.0); bm = bmesh.new(); bm_faixa_solida(bm, a + [a[0]], b + [b[0]], RUA_Z - 0.05, CALC_Z, 0)
objeto("Calcada_externa", bm, mat("calcada"), c_ruas)
# guia (meio-fio) amarela/branca não: só a borda já marca. Linha tracejada central
a, b = anel(9.9, 10.1); bm = bmesh.new()
pa, pb = a + [a[0]], b + [b[0]]
for i in range(len(pa) - 1):
    p, q = Vector(pa[i]), Vector(pa[i + 1]); r, s = Vector(pb[i]), Vector(pb[i + 1]); Lseg = (q - p).length; k = max(1, int(Lseg / 6))
    for j in range(k):
        t0, t1 = j / k, (j + 0.5) / k
        f = bm.faces.new([bm.verts.new((*(p + (q - p) * t0), RUA_Z + 0.004)), bm.verts.new((*(p + (q - p) * t1), RUA_Z + 0.004)),
                          bm.verts.new((*(r + (s - r) * t1), RUA_Z + 0.004)), bm.verts.new((*(r + (s - r) * t0), RUA_Z + 0.004))])
objeto("Rua_tracejado", bm, mat("faixa_branca"), c_ruas)

print("plataforma", len(PLATA), "pts; complexo", len(COMPLEXO), "pts; limites",
      min(p[0] for p in COMPLEXO), max(p[0] for p in COMPLEXO), min(p[1] for p in COMPLEXO), max(p[1] for p in COMPLEXO))
L.enquadrar((0, -20, 0), 330, 0, 0, ortho=True)
