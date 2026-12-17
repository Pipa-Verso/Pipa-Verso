import bpy, sys, math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\biomecanica.py", encoding="utf-8").read())
G = bpy.data.objects["Genies"]; ad = G.animation_data; acao = ad.action; ad.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
bpy.context.view_layer.update()
bio = Biomecanica(G)
ad.action = acao
pior, fora = bio.conferir_acao("segurar_rabiola", passo=59)
print(Biomecanica.resumo(pior, fora))
print({k: v[0] for k, v in pior.items()})
bpy.context.scene.frame_set(0)
CORPO = bpy.data.objects["Default"]; P = G.pose.bones; W = G.matrix_world
def PH(b): return W @ P[b].head
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\colisao.py", encoding="utf-8").read())
for mb, r in medir_todos().items():
    print(f"{mb}: dentro do corpo {r['corpo'][0]*1000:.1f} mm ({r['corpo'][2]} vért.), dentro do outro membro {r['membro'][0]*1000:.1f} mm ({r['membro'][2]} vért.)")
# contato de cada dedo na linha
dg = bpy.context.evaluated_depsgraph_get(); ev = CORPO.evaluated_get(dg); me = ev.to_mesh(); vs = [CORPO.matrix_world @ v.co for v in me.vertices]; ev.to_mesh_clear()
ln = bpy.data.objects["rabiola_linha"]; lv = [ln.matrix_world @ v.co for v in ln.data.vertices]
bl = BVHTree.FromPolygons(lv, [tuple(p.vertices) for p in ln.data.polygons])
GRP = {g.index: g.name for g in CORPO.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in CORPO.data.vertices]
for osso in ("RightHandThumb3Bind", "RightHandIndex3Bind", "LeftHandIndex2Bind", "LeftHandMiddle2Bind", "LeftHandRing2Bind", "LeftHandPinky2Bind"):
    m = min((bl.find_nearest(vs[i], 0.05)[3] or 9) if bl.find_nearest(vs[i], 0.05)[0] is not None else 9 for i, d in enumerate(DONO) if d == osso)
    print(f"  pele {osso} × superfície da linha: {m*1000:.2f} mm")
