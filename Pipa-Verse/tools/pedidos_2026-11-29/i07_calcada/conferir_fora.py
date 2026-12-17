# I07 — o que sai do Preenchimento não pode abrir buraco FORA da peça nova: nas células (5 cm) cobertas pelos triângulos removidos
# e fora da peça, conta onde ANTES havia piso (y >= 0,10) e DEPOIS não há mais nenhum (de nenhuma malha de chão conhecida).
import numpy as np, os, sys
from shapely import wkt
import shapely
from malha_unity import ler
from analisar import tris_sub
from conferir import raster_tris, RES, OFF, A, AQUI
import gerar as G
def main(pasta):
    F = wkt.loads(open(os.path.join(AQUI, "novos", "poligono.wkt")).read())
    z = np.load(os.path.join(AQUI, "novos", "malha_nova.npz"))
    pre = ler(G.ARQ["preench"]); Pp = pre["pos"].astype(float)
    rem = []
    for k in range(len(pre["subs"])):
        if "pre_%d" % k in z.files: rem.append(tris_sub(pre, k)[z["pre_%d" % k]])
    rem = np.vstack(rem)
    caixa = (Pp[rem][:, :, 0].min(), Pp[rem][:, :, 0].max(), Pp[rem][:, :, 2].min(), Pp[rem][:, :, 2].max())
    REM = {}; raster_tris(Pp, rem, caixa, REM, "rem")
    # todas as faces de cima (mesmo as inclinadas) dos removidos, para não perder célula
    DEP = {}
    for nome, P, TT in [("ext", ler(os.path.join(pasta, "Bairro_Parque_Calcada_externa.asset")), None, None)][:0]: pass
    ext = ler(os.path.join(pasta, "Bairro_Parque_Calcada_externa.asset")); raster_tris(ext["pos"].astype(float) + OFF, tris_sub(ext, 0), caixa, DEP, "nova")
    cal = ler(os.path.join(pasta, "Calcadas_t18.asset"))
    for k in range(len(cal["subs"])): raster_tris(cal["pos"].astype(float), tris_sub(cal, k), caixa, DEP, "Calcadas")
    pn = ler(os.path.join(pasta, "Preenchimento_frestas_t18.asset"))
    for k in range(len(pn["subs"])): raster_tris(pn["pos"].astype(float), tris_sub(pn, k), caixa, DEP, "Preench")
    import glob
    for arq in glob.glob(A + "Cenario/ReeloCity/Recortes/Bairro_Parque_*.asset"):
        n = os.path.basename(arq); m = ler(arq)
        if m["nv"] == 0 or "Calcada_externa" in n: continue
        for k in range(len(m["subs"])): raster_tris(m["pos"].astype(float) + OFF, tris_sub(m, k), caixa, DEP, n)
    asf = ler(A + "Cenario/ReeloCity/MalhaViaria/LN_R1/R1_MalhaViaria_Asfalto.asset")
    for k in range(len(asf["subs"])): raster_tris(asf["pos"].astype(float), tris_sub(asf, k), caixa, DEP, "Asfalto")
    print("pisos conferidos:", len(set(v[1] for v in DEP.values())))
    fora = [k for k in REM if not F.buffer(-0.001).contains(shapely.Point((k[0] + .5) * RES, (k[1] + .5) * RES))]
    buraco = [k for k in fora if REM[k][0] >= 0.10 and (k not in DEP or DEP[k][0] < 0.10)]
    print({"celulas_removidas": len(REM), "fora_da_peca": len(fora), "buraco_aberto_fora": len(buraco),
           "ex": [((k[0] + .5) * RES, (k[1] + .5) * RES) for k in buraco[:10]]})
if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else os.path.join(AQUI, "novos"))
