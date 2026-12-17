# FASE 2 — arquibancadas curvas: esquerda (24 filas, maior) e direita (18 filas). Filas 0,81 × 0,375 (3 pisos × 2 espelhos),
# muro frontal 1,125 m, assentos coloridos, corredores radiais com degraus 0,27 × 0,1875, passeio no topo, escadas de acesso
# por trás, cobertura de ripas de madeira só sobre as últimas filas (lado de fora, nada sobre o campo).
import bpy, bmesh, sys, importlib, math, random
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\arena")
import arena_lib as L; importlib.reload(L)
import arena_arco as AR; importlib.reload(AR)
from arena_lib import *
from arena_arco import *

apagar(colecoes=("01_Arquibancadas",))
col = colecao("01_Arquibancadas")
A, B = ARQ_IN_A, ARQ_IN_B
MURO = 6 * ESP
CORES = ["assento_amarelo", "assento_azul", "assento_laranja"]


def arquibancada(nome, g0, g1, filas, filas_cob):
    raiz = empty(nome, (*ponto_arco(A, B, (g0 + g1) / 2, 0), PLAT), col)
    n = int((g1 - g0) / 1.5)
    topo_off = filas * FILA_PROF
    z_topo = PLAT + MURO + (filas - 1) * FILA_ALT
    fundo = topo_off + 2.5
    # corpo escalonado
    perfil = [(0.0, PLAT), (0.0, PLAT + MURO)]
    for i in range(filas):
        z = PLAT + MURO + i * FILA_ALT
        perfil += [(i * FILA_PROF, z), ((i + 1) * FILA_PROF, z)]
    perfil += [(fundo, z_topo), (fundo, PLAT)]
    # remove pontos repetidos consecutivos
    limpo = [perfil[0]]
    for p in perfil[1:]:
        if abs(p[0] - limpo[-1][0]) > 1e-6 or abs(p[1] - limpo[-1][1]) > 1e-6: limpo.append(p)
    bm = bmesh.new(); loft_arco(bm, A, B, g0, g1, n, limpo, 0)
    objeto(nome + "_Corpo", bm, mat("concreto"), col, raiz)
    # corredores radiais
    nset = max(2, round((g1 - g0) / 12.0))
    passo = (g1 - g0) / nset
    corredores = [g0 + passo * k for k in range(1, nset)]
    bm = bmesh.new()
    for g in corredores:
        for i in range(filas):
            z = PLAT + MURO + i * FILA_ALT; o = i * FILA_PROF
            if i < filas - 1:
                caixa_radial(bm, A, B, g, o + PISO, o + 2 * PISO, z, z + ESP, 1.2, 0)
                caixa_radial(bm, A, B, g, o + 2 * PISO, o + 3 * PISO, z, z + 2 * ESP, 1.2, 0)
    objeto(nome + "_Corredores", bm, mat("concreto_escuro"), col, raiz)
    # assentos por setor
    bm = bmesh.new(); mats = [mat(c) for c in CORES]
    lim = [g0] + corredores + [g1]
    for s in range(len(lim) - 1):
        ga = lim[s] + (0.9 if s > 0 else 0.5)
        gb = lim[s + 1] - (0.9 if s < len(lim) - 2 else 0.5)
        ns = max(2, int((gb - ga) / 1.5))
        for i in range(filas):
            z = PLAT + MURO + i * FILA_ALT; o = i * FILA_PROF
            cor = (s + i // 6) % 3
            loft_arco(bm, A, B, ga, gb, ns, [(o + 0.30, z), (o + 0.72, z), (o + 0.72, z + 0.42), (o + 0.30, z + 0.42)], cor)
            loft_arco(bm, A, B, ga, gb, ns, [(o + 0.64, z + 0.42), (o + 0.72, z + 0.42), (o + 0.72, z + 0.82), (o + 0.64, z + 0.82)], cor)
    objeto(nome + "_Assentos", bm, mats, col, raiz)
    # guardas
    pts = [(*ponto_arco(A, B, g0 + (g1 - g0) * k / n, 0.05), PLAT + MURO) for k in range(n + 1)]
    guarda(nome + "_Guarda_frente", col, pts, raiz, altura=1.05, passo=1.5)
    pts = [(*ponto_arco(A, B, g0 + (g1 - g0) * k / n, fundo - 0.05), z_topo) for k in range(n + 1)]
    guarda(nome + "_Guarda_topo", col, pts, raiz, altura=1.05, passo=1.5)
    # escadas das pontas: do passeio do anel até a 1ª fila
    for g, sinal, letra in ((g0, 1, "a"), (g1, -1, "b")):
        t = tangente_arco(A, B, g) * sinal
        pe = ponto_arco(A, B, g, 1.0) - t * (6 * PISO + 0.3)
        escada(nome + "_Escada_ponta_" + letra, col, pe, t, 1.6, PLAT, PLAT + MURO, raiz, muretas=False, guarda_lados=("esq", "dir"))
    # escadas de trás: 2 lances tangenciais com patamar, do passeio externo até o passeio do topo
    H = z_topo - PLAT
    n_total = round(H / ESP); n1 = n_total // 2
    zm = PLAT + n1 * ESP
    for k, gc in enumerate(((g0 + g1) / 2 - 25, (g0 + g1) / 2 + 25)):
        sinal = 1 if k == 0 else -1
        t = tangente_arco(A, B, gc) * sinal
        f = Vector((-t.y, t.x))
        off = fundo + 1.0
        pe = ponto_arco(A, B, gc, off) - t * (n_total * PISO / 2 + 1.0)
        ob1, c1 = escada(nome + f"_Escada_tras_{k}_lance1", col, pe, t, 1.8, PLAT, zm, raiz, muretas=False)
        pat0 = pe + t * c1; pat1 = pat0 + t * 1.8
        bm = bmesh.new()
        poly = [pat0 - f * 0.9, pat1 - f * 0.9, pat1 + f * 0.9, pat0 + f * 0.9]
        bm_prisma(bm, [(p.x, p.y) for p in poly], PLAT, zm, 0)
        objeto(nome + f"_Escada_tras_{k}_patamar", bm, mat("concreto"), col, raiz)
        ob2, c2 = escada(nome + f"_Escada_tras_{k}_lance2", col, pat1, t, 1.8, zm, z_topo, raiz, muretas=False)
        p2 = pat1 + t * c2
        # chegada: laje do topo do lance até a parede do fundo (ponte radial)
        p3 = ponto_arco(A, B, gc + sinal * 0.0, fundo)
        bm = bmesh.new()
        q0 = p2 - t * 0.0
        poly = [p2 - f * 0.9, p2 + t * 1.8 - f * 0.9, p2 + t * 1.8 + f * 0.9, p2 + f * 0.9]
        bm_prisma(bm, [(p.x, p.y) for p in poly], PLAT, z_topo, 0)
        objeto(nome + f"_Escada_tras_{k}_chegada", bm, mat("concreto"), col, raiz)
        # guarda do lado de fora
        lf = f * (-0.95 if True else 0.95)
        # lado de fora = mais longe do centro da arena
        teste = (pe + f).length > (pe - f).length
        lf = f * 0.95 if teste else -f * 0.95
        pts = [(*(pe + lf), PLAT + 0.92), (*(pat0 + lf), zm + 0.92), (*(pat1 + lf), zm + 0.92), (*(p2 + lf), z_topo + 0.92), (*(p2 + t * 1.8 + lf), z_topo + 0.92)]
        guarda(nome + f"_Escada_tras_{k}_guarda", col, pts, raiz, altura=0.92, pontos_z=True)
    # cobertura parcial
    o_in = (filas - filas_cob) * FILA_PROF
    o_out = fundo + 1.5
    z_tras = z_topo + 4.2
    z_frente = z_topo + 5.6
    bm = bmesh.new()
    nr = int((g1 - g0) / 0.55)
    for k in range(nr + 1):
        g = g0 + (g1 - g0) * k / nr
        caixa_radial(bm, A, B, g, o_in, o_out, z_frente, z_frente + 0.18, 0.18, 0, z_tras, z_tras + 0.18)
    objeto(nome + "_Cobertura_ripas", bm, mat("madeira"), col, raiz)
    bm = bmesh.new()
    for off, zz in ((o_in + 0.6, z_frente - 0.35), ((o_in + o_out) / 2, (z_frente + z_tras) / 2 - 0.35), (o_out - 0.6, z_tras - 0.35)):
        loft_arco(bm, A, B, g0, g1, n, [(off - 0.15, zz), (off + 0.15, zz), (off + 0.15, zz + 0.35), (off - 0.15, zz + 0.35)], 0)
    npil = max(2, round((g1 - g0) / 9.0))
    for k in range(npil + 1):
        g = g0 + (g1 - g0) * k / npil
        p = ponto_arco(A, B, g, fundo - 0.6)
        bm_caixa(bm, p.x - 0.25, p.x + 0.25, p.y - 0.25, p.y + 0.25, z_topo, z_tras + 0.1, 0)
        caixa_radial(bm, A, B, g, fundo - 0.6, o_in + 0.6, z_tras - 0.6, z_tras - 0.3, 0.3, 0, z_frente - 0.6, z_frente - 0.3)
    objeto(nome + "_Cobertura_estrutura", bm, mat("aco"), col, raiz)
    # ---- fachada de trás: pilares de concreto a cada ~7°, mural de triângulos entre eles e portões escuros no térreo
    gc = (g0 + g1) / 2
    escadas_g = (gc - 25, gc + 25)
    npil = max(2, round((g1 - g0) / 7.0)); gs = [g0 + (g1 - g0) * k / npil for k in range(npil + 1)]
    bm = bmesh.new()
    for g in gs:
        if min(abs(g - e) for e in escadas_g) < 6.5: continue
        caixa_radial(bm, A, B, g, fundo - 0.05, fundo + 0.6, PLAT, z_topo + 1.2, 0.9, 0)
    objeto(nome + "_Fachada_Pilares", bm, mat("concreto"), col, raiz)
    rnd = random.Random(len(nome) * 7 + filas)
    bm = bmesh.new(); mats = [mat(m) for m in MURAIS]
    nseg = int((g1 - g0) / 1.4); off = fundo + 0.03
    for k in range(nseg):
        ga, gb = g0 + (g1 - g0) * k / nseg, g0 + (g1 - g0) * (k + 1) / nseg
        pa, pb = ponto_arco(A, B, ga, off), ponto_arco(A, B, gb, off)
        for j in range(4):
            za = PLAT + 3.0 + (z_topo - PLAT - 3.2) * j / 4; zb = PLAT + 3.0 + (z_topo - PLAT - 3.2) * (j + 1) / 4
            v = [bm.verts.new((pa.x, pa.y, za)), bm.verts.new((pb.x, pb.y, za)), bm.verts.new((pb.x, pb.y, zb)), bm.verts.new((pa.x, pa.y, zb))]
            tris = [(0, 1, 2), (0, 2, 3)] if rnd.random() < 0.5 else [(0, 1, 3), (1, 2, 3)]
            for t in tris:
                f = bm.faces.new([v[i] for i in t]); f.material_index = rnd.randrange(len(mats))
    objeto(nome + "_Fachada_Mural", bm, mats, col, raiz)
    bm = bmesh.new()
    for a_, b_ in zip(gs, gs[1:]):
        gm = (a_ + b_) / 2
        if min(abs(gm - e) for e in escadas_g) < 7.5: continue
        caixa_radial(bm, A, B, gm, fundo - 0.02, fundo + 0.06, PLAT, PLAT + 2.6, 3.0, 0)
    objeto(nome + "_Fachada_Portoes", bm, mat("ferro"), col, raiz)
    raiz["filas"] = filas; raiz["g0"] = g0; raiz["g1"] = g1; raiz["z_topo"] = round(z_topo, 3); raiz["fundo_off"] = round(fundo, 3)
    print(nome, "filas", filas, "topo z", round(z_topo, 2), "fundo off", round(fundo, 2), "corredores", len(corredores))


arquibancada("Arquibancada_Esq", 100, 215, 24, 8)
arquibancada("Arquibancada_Dir", -35, 80, 18, 6)
L.enquadrar((0, -10, 5), 260, 55, 20)
