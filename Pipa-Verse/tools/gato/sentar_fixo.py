# Pose sentada FIXA (valores que deram a pose boa nas fotos de 08/10): mede penetração e fotografa.
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\sentar_pose.py", encoding="utf-8").read().split("# busca:")[0])
ANGP, K, HY, HZ = 52.3, 20.7, 0.125, 0.102; INCL_CANELA[0] = 0.87
g["sentar"] = [ANGP, K, HY, HZ]; g["incl_canela"] = INCL_CANELA[0]
corpo(ANGP, K, HY, HZ); info = pernas(1.0); cabeca_e_rabo(1.0)
m = ajustar_rabo(1.0, voltas=6); print('rabo: mín por trecho (mm)', {k: round(v*1000,1) for k, v in m.items()}, '| altura do osso (mm)', {k: round(v*1000,1) for k, v in RAIOS.items()}); g['raios_rabo'] = [RAIOS[j] for j in range(1, 7)]
print("ombro→punho", {l: round(info['F' + l], 4) for l in 'ED'}, "| quadril→jarrete", {l: round(info['T' + l], 4) for l in 'ED'}, "alcance", round(COMP["coxa.E"] + COMP["perna.E"], 4))
dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh(); pior = {}
for v in g.data.vertices:
    z = me.vertices[v.index].co.z
    if z < 0.0005 and v.groups:
        n = _dom(v); pior[n] = min(pior.get(n, 1), z)
g.evaluated_get(dg).to_mesh_clear(); print("encostando/abaixo do chão por osso (mm):", {k: round(v * 1000, 1) for k, v in sorted(pior.items(), key=lambda kv: kv[1])})
bpy.ops.wm.save_mainfile()
from mathutils import Vector as V
OVERLAYS = False; SHADING = 'MATERIAL'
for v in ("lado", "rosto34", "tres4"):
    COL="Gato"; VISTA=v; NOME="sentado_" + v; OBJS=["Gato"]; FIXO=(V((-0.12, -0.3, 0.0)), V((0.12, 0.35, 0.38)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
