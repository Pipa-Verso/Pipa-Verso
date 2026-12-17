# Pose sentada escolhida (45/58/80): quadril pela malha (corpo a 2 mm do chão); patas encaixadas; fotos de perto.
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\sentar_v3.py", encoding="utf-8").read().split("hy = QC.y; hz = 0.07")[0])
A_PELVE, A_LOMBAR, A_TORAX = 40, 55, 75; A_PESC = 60
hy = QC.y; hz = 0.045
BASE_ANG = (A_PELVE, A_LOMBAR, A_TORAX)
def com_fator(f, hz, hy):
    global A_PELVE, A_LOMBAR, A_TORAX
    A_PELVE, A_LOMBAR, A_TORAX = [a * f for a in BASE_ANG]; return corpo_v3(hz, hy)
for volta in range(12):
    lo, hi = 0.3, 1.0
    for _ in range(16):
        mid = (lo + hi) / 2
        if com_fator(mid, hz, hy).z > 0.198: hi = mid
        else: lo = mid
    FATOR_COLUNA = (lo + hi) / 2; o = com_fator(FATOR_COLUNA, hz, hy)
    globals()["PASSO_F"] = o.y - REST["mao.E"].translation.y - 0.012
    qc = (arm.pose.bones["coxa.E"].head + arm.pose.bones["coxa.D"].head) / 2
    for pt in [i / 100 for i in range(10, -8, -1)]:   # pata de trás: o mais à frente possível com quadril→jarrete >= 5 cm
        globals()["PASSO_T"] = pt; info = pernas(1.0)
        if min(info["TE"], info["TD"]) >= 0.05: break
    pescoco_cabeca()
    z = malha_min(CORPO_IDX); dz = -(z - 0.002) * 0.9; hz += dz
    if abs(dz) < 0.0003: break
o = com_fator(FATOR_COLUNA, hz, hy); info = pernas(1.0); pescoco_cabeca(); cabeca_e_rabo(1.0); m = ajustar_rabo(1.0, voltas=6); pescoco_cabeca()
P = arm.pose.bones
print(f"coluna {A_PELVE:.0f}/{A_LOMBAR:.0f}/{A_TORAX:.0f}° | quadril z {hz:.3f} | ombro z {o.z:.3f} | ombro→punho {info['FE']:.4f} (alcance 0.1567) | quadril→jarrete {info['TE']:.4f} | corpo mais baixo {malha_min(CORPO_IDX)*1000:.1f} mm | malha toda {malha_min(range(len(g.data.vertices)))*1000:.1f} mm | patas {(P['dedost.E'].head - P['dedosf.E'].head).y:.3f} m | frente recua {PASSO_F*100:.1f} cm, trás avança {PASSO_T*100:.1f} cm")
g["sentar5"] = [A_PELVE, A_LOMBAR, A_TORAX, A_PESC, hy, hz, PASSO_F, PASSO_T]; g["raios_rabo"] = [RAIOS[j] for j in range(1, 7)]
bpy.ops.wm.save_mainfile()
from mathutils import Vector as V
OVERLAYS = False; SHADING = 'MATERIAL'
for vv, fx in (("lado", (V((-0.1, -0.22, 0.0)), V((0.1, 0.18, 0.38)))), ("rosto34", (V((-0.1, -0.22, 0.0)), V((0.1, 0.18, 0.38)))), ("outro", (V((-0.1, -0.22, 0.0)), V((0.1, 0.18, 0.38)))), ("tres4", (V((-0.1, -0.22, 0.0)), V((0.1, 0.18, 0.38))))):
    COL="Gato"; VISTA=vv; NOME=f"s5_{vv}"; OBJS=["Gato"]; FIXO=fx
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
