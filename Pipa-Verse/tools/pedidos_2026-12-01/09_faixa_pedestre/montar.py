# Item 9 (lote 01/12) — monta as malhas novas de sinalização (branca e amarela) a partir do gerador corrigido.
# Chamado pelo rodar_gerador.py (precisa do contexto do gerador: z_ponto/malha). Não toca em Assets: grava saida/<rotulo>/*.bin
# que o aplicador tools/ue/rs/l09_faixas_aplicar.cs carrega nas MESMAS malhas (mesmo guid/.meta/material).
#
# Regra: só muda o que o gerador corrigido mudou. Região R = pernas cuja zona/faixa mudou (velho x novo) + tudo que difere entre as
# marcas velhas e novas, com 0,5 m de folga. Fora de R os triângulos da malha do jogo ficam IGUAIS (mesmos vértices); dentro de R
# entra a pintura do gerador novo; triângulos que cruzam a borda de R são refeitos (o pedaço de fora vem da própria malha do jogo).
import os, sys, struct, pickle, json, math, numpy as np, shapely
from shapely import wkb
from shapely.ops import unary_union
from shapely.prepared import prep
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-26\t09_t10_rua")
import malha_unity as MU
AQUI = os.path.dirname(os.path.abspath(__file__))
LN = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Cenario\ReeloCity\MalhaViaria\LN_R1"
ASSETS = {"branca": os.path.join(LN, "R1_MalhaViaria_Sinalizacao_branca.asset"), "amarela": os.path.join(LN, "R1_MalhaViaria_Sinalizacao_amarela.asset")}

def pol_tris(P):
    return shapely.polygons(P[:, :, [0, 2]])

def montar(g, out):
    velho = pickle.load(open(os.path.join(AQUI, "saida", "velho", "geo.pkl"), "rb"))
    Zv = [wkb.loads(z) for z in velho["ZONAS_FTP"]]; Zn = g["ZONAS_FTP"]
    assert len(Zv) == len(Zn), (len(Zv), len(Zn))
    pernas = []; partes = []
    for i, (a, b) in enumerate(zip(Zv, Zn)):
        if a.symmetric_difference(b).area > 0.01:
            pernas.append(i); partes += [a, b]
    novo_b, velho_b = g["marcas_b"], wkb.loads(velho["marcas_b"])
    novo_a, velho_a = g["marcas_a"], wkb.loads(velho["marcas_a"])
    for x in (novo_b.symmetric_difference(velho_b), novo_a.symmetric_difference(velho_a)):
        partes += [p for p in getattr(x, "geoms", [x]) if p.area > 0.01]
    R = unary_union(partes).buffer(0.5)
    # A Laje Nova NÃO está nesta malha (o recorte R1 tirou o bairro; lá a pintura é do gerar_r1, já certa): pedaço de R onde a malha
    # do jogo não tem a pintura velha do gerador (< 50 %) é região recortada -> fica de fora (não pinta nada por cima do R1).
    mj = MU.ler(ASSETS["branca"]); s0_ = mj["subs"][0]
    T_ = (mj["idx"][s0_["firstByte"] // 2:][:s0_["indexCount"]] + s0_["baseVertex"]).reshape(-1, 3)
    pj = pol_tris(mj["pos"][T_]); jogo_b = unary_union(pj[shapely.area(pj) > 1e-10])
    fica_R, fora_R = [], []
    for comp in getattr(R, "geoms", [R]):
        zona = comp if velho_b.intersection(comp).area > 1.0 else comp.buffer(10.0)
        og = velho_b.intersection(zona).area; jg = jogo_b.intersection(zona).area
        (fica_R if og < 1e-6 or jg >= 0.5 * og else fora_R).append(comp)
        if not (og < 1e-6 or jg >= 0.5 * og): print("item9: região recortada (Laje Nova R1), fica de fora: (%.0f, %.0f) %.0f m²" % (comp.centroid.x, comp.centroid.y, comp.area))
    R = unary_union(fica_R)
    pernas = [i for i in pernas if R.intersects(Zn[i].centroid)]
    Rp = prep(R)
    print("item9: pernas mudadas", len(pernas), "| região R %.0f m² em %d pedaços" % (R.area, len(getattr(R, "geoms", [R]))))
    # onde ficam as pernas mudadas (para conferir com a análise)
    lista = []
    for i in pernas:
        c = Zn[i].centroid; lista.append([round(c.x, 1), round(c.y, 1)])
    dz = g["Z_MARCA"] - g["Z_ASF"]
    rel = {"pernas_mudadas": lista, "R_m2": round(R.area, 1)}
    for nome, novo, dzk in (("branca", novo_b, dz), ("amarela", novo_a, dz + 0.001)):
        m = MU.ler(ASSETS[nome]); A = np.frombuffer(m["raw"].tobytes(), np.float32).reshape(m["nv"], -1).copy()
        subs = []
        for s in m["subs"]:
            ind = m["idx"][s["firstByte"] // 2:][:s["indexCount"]] + s["baseVertex"]; subs.append(ind.reshape(-1, 3))
        T0 = subs[0]; P = m["pos"][T0]; pols = pol_tris(P)
        cruza = np.array([Rp.intersects(p) for p in pols])
        fica = T0[~cruza]; sai = pols[cruza]
        validos = sai[shapely.area(sai) > 1e-10]
        resto = unary_union(validos).buffer(0.0005).buffer(-0.0005).difference(R) if len(validos) else shapely.Polygon()
        dentro = novo.intersection(R)
        peca = unary_union([resto, dentro])
        mm = g["malha"](peca, dzk)
        V = np.array(mm["v"], np.float64).reshape(-1, 3); T = np.array(mm["t"], np.int64).reshape(-1, 3)
        # Blender (x, y, z) -> Unity (x, z, y), sentido invertido (como exportar_malha_unity.py)
        Vu = np.stack([V[:, 0], V[:, 2], V[:, 1]], 1); Tu = T[:, ::-1]
        # vértices: os da malha usados pelos triângulos que ficam (+ submalha 1 intacta) e os novos
        usados = np.unique(np.concatenate([fica.ravel()] + [s.ravel() for s in subs[1:]])) if len(fica) else np.unique(np.concatenate([s.ravel() for s in subs[1:]]))
        mapa = -np.ones(m["nv"], np.int64); mapa[usados] = np.arange(len(usados))
        An = np.zeros((len(Vu), A.shape[1]), np.float32)
        An[:, 0:3] = Vu; An[:, 3:6] = (0, 1, 0); An[:, 6:10] = (1, 0, 0, -1); An[:, 10] = Vu[:, 0]; An[:, 11] = Vu[:, 2]
        Afin = np.vstack([A[usados], An])
        sub0 = np.vstack([mapa[fica], Tu + len(usados)]) if len(fica) else Tu + len(usados)
        sub_out = [sub0] + [mapa[s] for s in subs[1:]]
        assert all((s >= 0).all() for s in sub_out)
        caminho = os.path.join(out, "l09_%s.bin" % nome)
        with open(caminho, "wb") as f:
            f.write(struct.pack("<ii", len(Afin), Afin.shape[1])); f.write(Afin.astype(np.float32).tobytes())
            f.write(struct.pack("<i", len(sub_out)))
            for s in sub_out: f.write(struct.pack("<i", s.size)); f.write(s.astype(np.int32).tobytes())
        # prova a seco: fora de R a malha nova é igual à do jogo; dentro de R é a do gerador novo
        Pn = Afin[sub0][:, :, :3]; pn = pol_tris(Pn); pn = pn[shapely.area(pn) > 1e-10]
        nova = unary_union(pn).buffer(0.0005).buffer(-0.0005)
        jogo = unary_union(pols[shapely.area(pols) > 1e-10]).buffer(0.0005).buffer(-0.0005)
        fora_dif = nova.difference(R).symmetric_difference(jogo.difference(R)).area
        dentro_dif = nova.intersection(R).symmetric_difference(novo.intersection(R)).area
        yy = Pn[:, :, 1]
        rel[nome] = {"tri_antes": int(len(T0)), "tri_ficam": int(len(fica)), "tri_refeitos_sairam": int(cruza.sum()), "tri_novos": int(len(Tu)),
                     "vert_antes": int(m["nv"]), "vert_depois": int(len(Afin)), "fora_R_dif_m2": round(fora_dif, 4), "dentro_R_dif_m2": round(dentro_dif, 4),
                     "y_min": float(yy.min()), "y_max": float(yy.max())}
        print("item9:", nome, rel[nome])
    json.dump(rel, open(os.path.join(out, "montar.json"), "w"), indent=1, ensure_ascii=False)
