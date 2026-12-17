import bpy, os
from mathutils import Matrix, Vector
exec(compile(open(r"D:\Pipa Verse\Pipa-Verse\tools\centro\prep_biblioteca2.py", encoding="utf-8").read().split("# ---- árvores")[0], "prep", "exec"))
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
def remove(n):
    me = bpy.data.meshes.get(n)
    if me:
        for o in list(me.users and [o for o in bpy.data.objects if o.data == me]): bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.meshes.remove(me)
for n in ("ArvGLB_palmeira", "Movel_lampada", "Movel_relogio", "Movel_ventilador", "Movel_tesoura_grande", "Movel_cabideiro_parede", "Movel_manequim", "Movel_cesto_quadrado"):
    remove(n)
importa_unico(os.path.join(RAIZ, "Elementos Cenario", "Arvores", "palm_tree_png_realistic.glb"), "ArvGLB_palmeira", 9.0)
L = os.path.join(RAIZ, "Elementos Lojas")
def por_maior(f, nome, dim, gira_x=False):
    me = importa_unico(os.path.join(L, f), nome, None)
    if gira_x: me.transform(Matrix.Rotation(1.5708, 4, 'X'))
    vs = [v.co for v in me.vertices]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs))); mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    s = dim / max(mx - mn)
    c = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
    me.transform(Matrix.Scale(s, 4) @ Matrix.Translation(-c)); me.update()
    d = (mx - mn) * s; print(f"  {nome} -> {d.x:.2f} {d.y:.2f} {d.z:.2f}")
por_maior("Loja de pipas/lampada 1.glb", "Movel_lampada", 1.2)
por_maior("Loja de pipas/relogio.glb", "Movel_relogio", 0.35, gira_x=True)
por_maior("Loja de pipas/ventilador.glb", "Movel_ventilador", 1.3)
por_maior("Loja de pipas/tesoura grande.glb", "Movel_tesoura_grande", 0.25)
por_maior("Loja de roupas/Cabideiro de parede.glb", "Movel_cabideiro_parede", 1.0)
# decimar o que passa de 30 mil faces
for me in [m for m in bpy.data.meshes if m.name.startswith(("Movel_", "ArvGLB_")) and len(m.polygons) > 30000]:
    ob = [o for o in bpy.data.objects if o.data == me][0]
    antes = len(me.polygons)
    md = ob.modifiers.new("dec", 'DECIMATE'); md.ratio = 24000 / antes
    dg = bpy.context.evaluated_depsgraph_get(); ev = ob.evaluated_get(dg)
    novo = bpy.data.meshes.new_from_object(ev); ob.modifiers.clear()
    me.clear_geometry(); 
    import bmesh
    bm = bmesh.new(); bm.from_mesh(novo); bm.to_mesh(me); bm.free(); bpy.data.meshes.remove(novo)
    print("  decimado", me.name, antes, "->", len(me.polygons))
for me in list(bpy.data.meshes):
    if me.users == 0: bpy.data.meshes.remove(me)
print("móveis:", sorted(m.name for m in bpy.data.meshes if m.name.startswith("Movel_")))
