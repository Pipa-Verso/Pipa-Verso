exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\p18.py", encoding="utf-8").read().split("# traseiras escondidas?")[0])
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\distorcao.py", encoding="utf-8").read().replace('if __name__ == "__fila__"', 'if False'))
ft, fo, jf, hzz = g["melhor_traseira"]; hzz += 0.002
globals().update(FRENTE_T=ft, FORA_T=fo, JOELHO_FORA=jf); corpo_v3(hzz, hy); frente_deitada(); tras_dobrada(); pescoco_cabeca(); cabeca_e_rabo(1.0); ajustar_rabo(1.0, voltas=6); pescoco_cabeca()
print("traseiras", distorcao(), "| dianteiras", distorcao(("braco", "antebraco", "mao", "dedosf")))
dg = bpy.context.evaluated_depsgraph_get(); me = g.evaluated_get(dg).to_mesh(); pior = {}
for v in g.data.vertices:
    zz = me.vertices[v.index].co.z
    if zz < 0.0005: n = _dom(v); pior[n] = min(pior.get(n, 1), zz)
g.evaluated_get(dg).to_mesh_clear(); print("encostando/abaixo (mm):", {k: round(x * 1000, 1) for k, x in pior.items()})
g["deitado"] = [A_PELVE, A_LOMBAR, A_TORAX, A_PESC, hy, hzz, INCL_D[0], SOBE_F[0]]; g["deitado_traseira"] = [ft, fo, jf]; g["raios_rabo_d"] = [RAIOS[j] for j in range(1, 7)]
bpy.ops.wm.save_mainfile()
from mathutils import Vector as V
arm.hide_set(True); OVERLAYS = False; SHADING = 'MATERIAL'
for vv in ("lado", "outro", "baixo", "rosto34", "tras", "cima"):
    COL="Gato"; VISTA=vv; NOME=f"df_{vv}"; OBJS=["Gato"]; FIXO=(V((-0.1, -0.3, 0.0)), V((0.1, 0.2, 0.2)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
