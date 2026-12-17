# Pose sentada final: arco entre (75,50,20) e (82,62,32) com o ombro a 0,198 m (pata da frente reta); quadril pela malha.
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\sentar_v3.py", encoding="utf-8").read().split("hy = QC.y; hz = 0.07")[0])
A_PESC = 72; CURVA_RABO = 18; globals()['CURVA_RABO'] = 18; A0 = (75, 50, 20); A1 = (82, 62, 32)
def ajustar(t_, hy, hz):
    globals().update(A_PELVE=A0[0] + (A1[0] - A0[0]) * t_, A_LOMBAR=A0[1] + (A1[1] - A0[1]) * t_, A_TORAX=A0[2] + (A1[2] - A0[2]) * t_)
    return corpo_v3(hz, hy)
hy = QC.y; hz = 0.05; tt = 0.5
for volta in range(10):
    lo, hi = 0.0, 1.0
    for _ in range(14):
        mid = (lo + hi) / 2
        if ajustar(mid, hy, hz).z > 0.198: hi = mid
        else: lo = mid
    tt = (lo + hi) / 2; o = ajustar(tt, hy, hz)
    globals()["PASSO_F"] = o.y - REST["mao.E"].translation.y - 0.012
    for pt in [i / 100 for i in range(12, -8, -1)]:
        globals()["PASSO_T"] = pt; info = pernas(1.0)
        if min(info["TE"], info["TD"]) >= 0.05: break
    pescoco_cabeca(); z = malha_min(CORPO_IDX); dz = -(z - 0.002) * 0.9; hz += dz
    if abs(dz) < 0.0004: break
o = ajustar(tt, hy, hz); info = pernas(1.0); pescoco_cabeca(); cabeca_e_rabo(1.0); m = ajustar_rabo(1.0, voltas=6); pescoco_cabeca()
P = arm.pose.bones
print(f"coluna {A_PELVE:.1f}/{A_LOMBAR:.1f}/{A_TORAX:.1f}° pescoço {A_PESC}° | quadril z {hz:.3f} | ombro z {o.z:.3f} | ombro→punho {info['FE']:.4f} (máx 0.1567) | quadril→jarrete {info['TE']:.3f} | patas {(P['dedost.E'].head - P['dedosf.E'].head).y:.3f} m | frente recua {PASSO_F*100:.1f} cm, trás avança {PASSO_T*100:.1f} cm")
print("corpo mais baixo", round(malha_min(CORPO_IDX)*1000, 1), "mm | malha toda", round(malha_min(range(len(g.data.vertices)))*1000, 1), "mm | rabo por trecho", {k: round(v*1000, 1) for k, v in m.items()})
dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh(); pior = {}
for v in g.data.vertices:
    zz = me.vertices[v.index].co.z
    if zz < 0: n = _dom(v); pior[n] = min(pior.get(n, 0), zz)
g.evaluated_get(dg).to_mesh_clear(); print("abaixo do chão por osso (mm):", {k: round(x * 1000, 1) for k, x in pior.items()})
g["sentar_final"] = [A_PELVE, A_LOMBAR, A_TORAX, A_PESC, hy, hz, PASSO_F, PASSO_T]; g["raios_rabo"] = [RAIOS[j] for j in range(1, 7)]
bpy.ops.wm.save_mainfile()
from mathutils import Vector as V
OVERLAYS = False; SHADING = 'MATERIAL'
for vv in ("lado", "rosto34", "tres4", "outro"):
    COL="Gato"; VISTA=vv; NOME=f"final_{vv}"; OBJS=["Gato"]; FIXO=(V((-0.1, -0.22, 0.0)), V((0.1, 0.18, 0.40)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
