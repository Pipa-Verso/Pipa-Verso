# 14/10/2026: prepara o skate_genies.blend — importa o skate do pacote (SkateBoard_V1.fbx) em 2,2× (shape 0,81 m), tira a
# animação "cartoon" e os colisores, nomeia "Skate" e informa eixos/medidas (nose, tail, parafusos dos trucks, topo do shape).
import bpy, os
from mathutils import Vector
FBX = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\SkateBoard\Meshes\SkateBoard_V1.fbx"
for o in list(bpy.data.objects):
    if o.name.startswith("Skate") or o.name.startswith("SkateBoard") or o.name.startswith("Wheel") or o.name.startswith("Skating_Board"):
        bpy.data.objects.remove(o, do_unlink=True)
antes = set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=FBX, global_scale=1.0, use_anim=False, automatic_bone_orientation=False)
novos = [o for o in bpy.data.objects if o not in antes]
raiz = [o for o in novos if o.parent is None]
print("importados:", [(o.name, o.type) for o in novos])
R = raiz[0]; R.name = "Skate"; R.scale = (2.2, 2.2, 2.2); R.location = (0, 0, 0); R.rotation_euler = (0, 0, 0)
bpy.context.view_layer.update()
# medidas no mundo
xs=[];ys=[];zs=[]; rodas=[]
for o in novos:
    if o.type != 'MESH': continue
    for c in o.bound_box:
        w = o.matrix_world @ Vector(c); xs.append(w.x); ys.append(w.y); zs.append(w.z)
    if o.name.startswith("Wheels"):
        c = sum((o.matrix_world @ Vector(v) for v in o.bound_box), Vector()) / 8; rodas.append((o.name, tuple(round(k, 3) for k in c)))
print(f"bounds mundo x[{min(xs):.3f},{max(xs):.3f}] y[{min(ys):.3f},{max(ys):.3f}] z[{min(zs):.3f},{max(zs):.3f}]")
print("rodas (centro):", rodas)
for o in novos:
    if o.type == 'ARMATURE': print("armature:", o.name, "ossos", len(o.data.bones), "escala", tuple(o.scale), "rot", tuple(round(a, 3) for a in o.rotation_euler))
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
print("salvo", bpy.data.filepath)
