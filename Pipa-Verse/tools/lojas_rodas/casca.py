# Casca comum das duas lojas (mesma receita da Reelo Pipas aprovada): parede da frente pintada na cor da marca, rodapé,
# faixa no topo, marquise em ACM, vitrine de vidro com porta dupla no alinhamento da parede e a loja por dentro (piso,
# paredes com lambri, teto, painéis de luz com luz de área). Coordenadas locais (ver rodas_lib): parede em y = 0.
import bpy, math
from mathutils import Vector
import rodas_lib as R
L = R.L

W2 = 5.0                       # meia largura da casa (10 m, igual à Casa_G121 da Reelo Pipas)
VX = 3.8                       # meia largura do vão de vidro
VH = 2.28                      # altura do vão (a parede pintada começa aqui, igual à Pipas)
RX0, RX1, RY0, RY1, RH = -4.8, 4.8, -3.8, -0.03, 3.0   # loja por dentro

def caixa(col, pai, n, x0, x1, y0, y1, z0, z1, m, bevel=0.0, rot=(0, 0, 0)):
    return L.caixa_bevel(n, col, pai, (x1 - x0, y1 - y0, z1 - z0), ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), m, bevel=bevel, seg=2 if bevel else 1, rot=rot)

def casca(nome, col, fa, M, parede, rodape, faixa, marquise, lambri, faixa_int, parede_int, piso, teto, alt=5.6):
    """M = dicionário de materiais (precisa de Aluminio, Vidro, Luz). Devolve (grupo pintura, grupo marquise, grupo loja)."""
    pw = L.vazio("Pintura_Parede", col, fa)
    caixa(col, pw, "Parede_Alta", -W2, W2, 0.0, 0.025, VH, alt, parede)   # alt: 5,6 nas casas; 4,35 no térreo do Centro
    caixa(col, pw, "Parede_Lateral_Esq", -W2, -VX, 0.0, 0.03, 0.0, VH, parede)
    caixa(col, pw, "Parede_Lateral_Dir", VX, W2, 0.0, 0.03, 0.0, VH, parede)
    caixa(col, pw, "Rodape_Esq", -W2 - 0.02, -VX, 0.0, 0.045, 0.0, 0.4, rodape)
    caixa(col, pw, "Rodape_Dir", VX, W2 + 0.02, 0.0, 0.045, 0.0, 0.4, rodape)
    caixa(col, pw, "Faixa_Topo", -W2, W2, 0.0, 0.04, alt - 0.18, alt, faixa)
    # marquise em ACM na cor da marca, alinhada à vitrine (laje + testeira)
    mq = L.vazio("Marquise", col, fa)
    caixa(col, mq, "Marquise_Laje", -VX - 0.2, VX + 0.2, 0.035, 1.46, 2.3, 2.4, marquise, bevel=0.01)
    caixa(col, mq, "Marquise_Frente", -VX - 0.2, VX + 0.2, 1.45, 1.56, 2.2, 2.46, marquise, bevel=0.02)
    for i, s in enumerate((-1, 1)):
        caixa(col, mq, f"Marquise_Lado_{i}", s * (VX + 0.2) - 0.05, s * (VX + 0.2) + 0.05, 0.035, 1.56, 2.2, 2.46, marquise, bevel=0.015)
    # spots embutidos embaixo da marquise (iluminam a calçada à noite)
    for k in range(5):
        x = -3.2 + k * 1.6
        L.cilindro(f"Marquise_Spot_{k}", col, mq, 0.05, 0.012, (x, 0.8, 2.295), M["Luz"], seg=16)
    # vitrine de vidro transparente (porta dupla no meio), sem interior raso: a loja de verdade fica atrás
    L.vitrine("Vitrine_Vidro_" + nome, col, fa, -VX, VX, 0.0, 0.1, VH, M["Aluminio"], M["Vidro"], piso, parede_int, teto, M["Luz"], porta=1.7, lados=False, interior=False)
    # loja por dentro
    lj = L.vazio("Loja_Interior", col, fa)
    caixa(col, lj, "Loja_Piso", RX0, RX1, RY0, 0.1, -0.01, 0.0, piso)
    caixa(col, lj, "Loja_Parede_Fundo", RX0, RX1, RY0 - 0.05, RY0, 0.0, RH, parede_int)
    caixa(col, lj, "Loja_Parede_Esq", RX1, RX1 + 0.05, RY0, RY1, 0.0, RH, parede_int)
    caixa(col, lj, "Loja_Parede_Dir", RX0 - 0.05, RX0, RY0, RY1, 0.0, RH, parede_int)
    caixa(col, lj, "Loja_Parede_Frente_A", RX0, -VX, RY1, RY1 + 0.02, 0.0, RH, parede_int)
    caixa(col, lj, "Loja_Parede_Frente_C", VX, RX1, RY1, RY1 + 0.02, 0.0, RH, parede_int)
    caixa(col, lj, "Loja_Parede_Frente_B", -VX, VX, RY1, RY1 + 0.02, VH, RH, parede_int)
    for n, a, b, c, d in (("Fundo", RX0, RX1, RY0, RY0 + 0.012), ("Esq", RX1 - 0.012, RX1, RY0, RY1), ("Dir", RX0, RX0 + 0.012, RY0, RY1)):
        caixa(col, lj, "Loja_Lambri_" + n, a, b, c, d, 0.0, 1.0, lambri)
        caixa(col, lj, "Loja_Faixa_" + n, a - (0.004 if n == "Esq" else 0), b + (0.004 if n == "Dir" else 0), c, d + (0.004 if n == "Fundo" else 0), 1.0, 1.06, faixa_int, bevel=0.004)
    caixa(col, lj, "Loja_Teto", RX0, RX1, RY0, RY1 + 0.02, RH, RH + 0.03, teto)
    for i, x in enumerate((-3.0, 0.0, 3.0)):
        p = caixa(col, lj, f"Loja_Painel_Luz_{i}", x - 0.6, x + 0.6, -2.5, -1.3, RH - 0.03, RH, M["Luz"])
        caixa(col, lj, f"Loja_Painel_Luz_{i}_Aro", x - 0.63, x + 0.63, -2.53, -1.27, RH - 0.015, RH, M["Aluminio"])
        lz = bpy.data.lights.get(f"{nome}_Luz_{i}") or bpy.data.lights.new(f"{nome}_Luz_{i}", 'AREA')
        lz.size = 1.2; lz.size_y = 1.2; lz.energy = 320.0; lz.color = (1.0, 0.96, 0.9)
        lo = bpy.data.objects.new(f"{nome}_Luz_{i}", lz); col.objects.link(lo); lo.parent = lj; lo.location = (x, -1.9, RH - 0.05)
    return pw, mq, lj

def contexto(nome, ox):
    """Só referência de escala (não exporta): casa de 2 andares, calçada, rua e um manequim de 1,70 m."""
    cx = L.colecao("_Contexto_" + nome); L.limpar_colecao(cx)
    m = {k: L.mat("CTX_" + k, v) for k, v in {"Casa": "#d9d2c5", "Laje": "#efe7d8", "Chao": "#b8b2a7", "Rua": "#3c3c3c", "Meio": "#9a958c"}.items()}
    def cb(n, x0, x1, y0, y1, z0, z1, k): return caixa(cx, None, n, x0 + ox, x1 + ox, y0, y1, z0, z1, m[k])
    cb("Casa_Lado_E", -W2 - 0.2, -W2, -8, 0.0, 0, 5.6, "Casa"); cb("Casa_Lado_D", W2, W2 + 0.2, -8, 0.0, 0, 5.6, "Casa")
    cb("Casa_Fundo", -W2, W2, -8.2, -8, 0, 5.6, "Casa"); cb("Casa_Laje", -W2 - 0.25, W2 + 0.25, -8.25, 0.15, 5.6, 5.85, "Laje")
    cb("Casa_Entrepiso", -W2, W2, -8, RY0 - 0.05, 3.0, 3.2, "Laje")
    cb("Calcada", -W2 - 2, W2 + 2, 0.1, 3.0, -0.12, 0.0, "Chao"); cb("Meio_Fio", -W2 - 2, W2 + 2, 2.9, 3.05, -0.14, 0.0, "Meio")
    cb("Rua", -W2 - 2, W2 + 2, 3.05, 11, -0.16, -0.14, "Rua")
    return cx
