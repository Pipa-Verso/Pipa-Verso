# Curvas quadro a quadro de um clipe do GTA IV (só ESTUDO: ângulos, raiz e pés) para montar as chaves das reações.
# Uso: python -I curvas_gta.py arquivo.wad clipe
import sys, os, math
FER = r"D:\Pipa Verse\referencia\gta4_anim\ferramentas"
sys.path.insert(0, FER); os.chdir(FER)
import numpy as np
import img, wad, analise as AN
wn, cn = sys.argv[1], sys.argv[2]
w = wad.Wad(img.load(wn, img.read_index())[0])
for hh, a in w.anims():
    if w.header(a)["name"].replace("pack:/", "").replace(".anim", "") == cn: break
else: sys.exit("clipe não achado")
r = AN.analyze(w, a, wn); c = r["_curvas_privadas"]; wp = c["wp"]
n = wp.shape[0]
h, rot, trans, mt, mr = AN.PZ.sample(w, a)
wp2, wq = AN.fk_world(rot, trans, mt, mr, n)
# mesmo alinhamento do analyze
_, fp, _ = AN.body_axes(wq[:1], "Char_Pelvis"); _, fc, _ = AN.body_axes(wq[:1], "Char_Spine3")
fwd = fp[0] + fc[0]; A = AN.qyaw(math.pi / 2 - math.atan2(fwd[1], fwd[0]))
wq = AN.qmul(np.broadcast_to(A, wq.shape), wq)
ANG = AN.angles(wp, wq)
I = AN.I
px, py, pz = AN.body_axes(wq, "Char_Pelvis")
yaw = np.degrees(np.unwrap(np.arctan2(py[:, 1], py[:, 0]))) - 90
pel = wp[:, I["Char_Pelvis"]]
K = ["tronco_inclinacao_frente", "coluna_flexao", "coluna_lateral", "coluna_torcao", "pescoco_flexao", "pescoco_lateral", "pescoco_rotacao",
     "quadril_flexao_L", "quadril_flexao_R", "joelho_flexao_L", "joelho_flexao_R", "tornozelo_dorsi_L", "tornozelo_dorsi_R",
     "ombro_flexao_L", "ombro_abducao_L", "cotovelo_flexao_L", "ombro_flexao_R", "ombro_abducao_R", "cotovelo_flexao_R"]
ab = {"tronco_inclinacao_frente": "incF", "coluna_flexao": "colF", "coluna_lateral": "colL", "coluna_torcao": "colT", "pescoco_flexao": "pesF",
      "pescoco_lateral": "pesL", "pescoco_rotacao": "pesR"}
cab = "q   pel_f  pel_d  pel_z  giro " + " ".join("%6s" % ab.get(k, k.replace("quadril_flexao", "qF").replace("joelho_flexao", "jF").replace("tornozelo_dorsi", "tD")
                                                    .replace("ombro_flexao", "oF").replace("ombro_abducao", "oA").replace("cotovelo_flexao", "cF")) for k in K)
cab += "  peE(f,d,z)          peD(f,d,z)          maoE(f,d,z)         maoD(f,d,z)"
print(r["clipe"], r["quadros"], "q", r["duracao_s"], "s | +frente +dir (m), giro + = anti-horário visto de cima; colL/pesL + = p/ direita; colT/pesR + = p/ direita")
print(cab)
def v3(b, i):
    p = wp[i, I[b]]; return "%+.2f %+.2f %.2f" % (p[1] - pel[0, 1], p[0] - pel[0, 0], p[2])
for i in range(n):
    print("%-3d %+.3f %+.3f %.3f %+5.1f " % (i, pel[i, 1] - pel[0, 1], pel[i, 0] - pel[0, 0], pel[i, 2], yaw[i] - yaw[0])
          + " ".join("%+6.1f" % ANG[k][i] for k in K) + "  " + "  ".join(v3(b, i) for b in ("Char_L_Foot", "Char_R_Foot", "Char_L_Hand", "Char_R_Hand")))
def yw(b):
    _, f, _ = AN.body_axes(wq, b); return np.degrees(np.unwrap(np.arctan2(f[:, 1], f[:, 0]))) - 90
yc, yh = yw("Char_Spine3"), yw("Char_Head")
print("giro no mundo (+ = anti-horário, p/ a esquerda do lutador): q: pelve peito cabeça")
for i in range(n): print("  %2d %+6.1f %+6.1f %+6.1f" % (i, yaw[i], yc[i], yh[i]))
print("contatos", r["contatos"])
