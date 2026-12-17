# T12b: conferência LEVE das ruas de ligação da cena (Rua_Vila_Norte fileID -8038164720248383529, Rua_Vila_Laje 6396188817756392402,
# biblioteca Cenario/ReeloCity/Malhas/Ruas_ligacao.asset, transform identidade na cena) contra o ASF do t12_regra (malha.json).
# Raster 0,25 m: célula dentro de um triângulo da rua e fora do ASF = asfalto que a regra não via. Lista os cabos sobre essa parte.
import re, sys, pickle, numpy as np, shapely
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-26/t02_t12_fios")
import t12_regra as R
from skimage.draw import polygon as rpoly
FMT = {0: 4, 1: 2, 2: 1, 3: 1, 4: 2, 5: 2, 6: 1, 7: 1, 8: 2, 9: 2, 10: 4, 11: 4}
QUER = {"-8038164720248383529": "Rua_Vila_Norte", "6396188817756392402": "Rua_Vila_Laje"}
tx = open(r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenario/ReeloCity/Malhas/Ruas_ligacao.asset", encoding="utf-8").read()
P_ = pickle.load(open("pontas.pkl", "rb")); RES = 0.25; saida = []
for m in re.finditer(r"--- !u!43 &(-?\d+)\n(.*?)(?=\n--- !u!|\Z)", tx, re.S):
    if m.group(1) not in QUER: continue
    b = m.group(2); nv = int(re.search(r"m_VertexCount: (\d+)", b).group(1)); st = 0
    for s_, o_, f_, d_ in re.findall(r"- stream: (\d+)\n\s+offset: (\d+)\n\s+format: (\d+)\n\s+dimension: (\d+)", b):
        if int(s_) == 0 and int(d_) & 15: st = max(st, int(o_) + FMT[int(f_)] * (int(d_) & 15))
    raw = np.frombuffer(bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]*)", b).group(1)), np.uint8); st = min(st, len(raw) // nv)
    V = np.frombuffer(raw[: nv * st].reshape(nv, st)[:, :12].tobytes(), np.float32).reshape(nv, 3).astype(np.float64)[:, [0, 2, 1]]
    fmt = int(re.search(r"m_IndexFormat: (\d+)", b).group(1)); I = np.frombuffer(bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]*)", b).group(1)), np.uint32 if fmt == 1 else np.uint16).astype(np.int64).reshape(-1, 3)
    x0, y0 = V[:, :2].min(0) - 1; x1, y1 = V[:, :2].max(0) + 1; W, H = int((x1 - x0) / RES) + 1, int((y1 - y0) / RES) + 1
    img = np.zeros((H, W), bool)
    for t in I:
        c = V[t]; rr, cc = rpoly((c[:, 1] - y0) / RES, (c[:, 0] - x0) / RES, img.shape); img[rr, cc] = True
    yy, xx = np.nonzero(img); X = x0 + (xx + 0.5) * RES; Y = y0 + (yy + 0.5) * RES
    dentro = shapely.contains_xy(R.ASF, X, Y); fora = np.zeros_like(img); fora[yy[~dentro], xx[~dentro]] = True
    a_tot, a_fora = img.sum() * RES * RES, fora.sum() * RES * RES
    cabos = []
    for k, v in P_.items():
        A, B = np.array(v["A"][:2]), np.array(v["B"][:2]); n = max(2, int(np.linalg.norm(B - A) / RES))
        t = np.linspace(0, 1, n); Q = A + (B - A) * t[:, None]; i = ((Q[:, 1] - y0) / RES).astype(int); j = ((Q[:, 0] - x0) / RES).astype(int)
        ok = (i >= 0) & (i < H) & (j >= 0) & (j < W)
        if ok.any() and fora[i[ok], j[ok]].sum() * np.linalg.norm(B - A) / n > R.ASF_TOL: cabos.append(k)
    linha = f"{QUER[m.group(1)]}: {nv} vértices, {len(I)} triângulos, x {V[:,0].min():.1f}..{V[:,0].max():.1f} y {V[:,1].min():.1f}..{V[:,1].max():.1f}; área {a_tot:.0f} m², FORA do ASF {a_fora:.1f} m²; cabos com > 0,30 m sobre a parte fora: {cabos}"
    print(linha); saida.append(linha)
open("ruas_ligacao.txt", "w", encoding="utf-8").write("\n".join(saida) + "\n")
