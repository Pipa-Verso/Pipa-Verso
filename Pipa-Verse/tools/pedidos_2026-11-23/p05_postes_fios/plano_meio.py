rt = json.load(open("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/Trafego/rede_trafego.json"))
SA, SB = [], []
for f in rt["faixas"]:
    p = np.array(f["pts"])
    for i in range(len(p) - 1): SA.append(p[i]); SB.append(p[i + 1])
SA, SB = np.array(SA), np.array(SB); kds = cKDTree((SA + SB) / 2)
def dist_faixa(x):
    idx = kds.query_ball_point(x, 60)
    if not idx: return 99.0
    A, B = SA[idx], SB[idx]; d = B - A; tt = np.clip(((x - A) * d).sum(1) / np.maximum((d * d).sum(1), 1e-9), 0, 1)
    return float(np.linalg.norm(A + d * tt[:, None] - x, axis=1).min())
cx = json.load(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12l/caixas.json"))
CC = np.array([b["c"] for b in cx]); kdc = cKDTree(CC[:, [0, 2]])
def em_predio(x, y, folga=0.4):
    for i in kdc.query_ball_point(x, 40):
        b = cx[i]; C = np.array(b["c"]); A = np.array([b["ax"], b["ay"], b["az"]]); L = np.linalg.norm(A, axis=1)
        if (L == 0).any(): continue
        U = A / L[:, None]; q = U @ (np.array([x[0], y + 1.0, x[1]]) - C)
        if np.all(np.abs(q) < L + np.array([folga, 0, folga])): return b["dono"]
    return None
