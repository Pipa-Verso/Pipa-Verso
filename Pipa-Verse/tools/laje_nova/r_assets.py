import bpy, re
from mathutils import Vector
ARQ = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City\Laje nova\Laje_Nova.blend"
ref = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
# arquivo novo: limpa a cena padrão
for o in list(bpy.data.objects):
    bpy.data.objects.remove(o, do_unlink=True)
with bpy.data.libraries.load(ref, link=False) as (src, dst):
    nomes = list(src.objects)
    quer = ["Poste_01", "Tree_01_A_LOD1", "Tree_02_B_LOD1", "Bush_01_LOD1", "Toldo_Casa_G133_lona", "Toldo_Casa_G133_estrutura", "Corrimao_1461", "EscadaLaje_2001"]
    quer += [n for n in nomes if re.match(r"Casa_G21_Janela", n)][:2] + [n for n in nomes if re.match(r"Casa_G4_Porta", n)][:2]
    quer += [n for n in nomes if re.match(r"Casa_G7_CaixaDagua", n)][:2]
    quer += [n for n in nomes if re.match(r"Vaso_0099", n)] + [n for n in nomes if re.match(r"Vaso_0098", n)]
    dst.objects = [n for n in quer if n in nomes]
    dst.meshes = [m for m in ("CaixaGLB", "PosteGLB_Simples", "PosteGLB_ComCaixa", "PlantaGLB_yucca_lite", "PlantaGLB_monstera_lite", "PlantaGLB_fejka", "PlantaGLB_dypsis") if m in src.meshes]
lib = bpy.data.collections.get("Biblioteca_assets") or bpy.data.collections.new("Biblioteca_assets")
if lib.name not in bpy.context.scene.collection.children:
    bpy.context.scene.collection.children.link(lib)
for o in dst.objects:
    if o:
        o.parent = None if o.parent and o.parent.name not in [x.name for x in dst.objects if x] else o.parent
        lib.objects.link(o)
for m in dst.meshes:
    if m and not any(o.data == m for o in bpy.data.objects if o.type == 'MESH'):
        o = bpy.data.objects.new("LIBM_" + m.name, m); lib.objects.link(o)
bpy.context.view_layer.update()
for o in sorted(lib.objects, key=lambda o: o.name):
    s = f"{o.name:34s} {o.type:5s} pai={(o.parent.name if o.parent else '-'):22s} loc={tuple(round(v,2) for v in o.matrix_world.translation)}"
    if o.type == 'MESH':
        bb = [o.matrix_world @ Vector(c) for c in o.bound_box]
        mn = [min(v[i] for v in bb) for i in range(3)]; mx = [max(v[i] for v in bb) for i in range(3)]
        s += f" dim={tuple(round(mx[i]-mn[i],2) for i in range(3))} z={round(mn[2],2)} f={len(o.data.polygons)} malha={o.data.name} mats={[m.name for m in o.data.materials if m][:3]}"
    print(s)
bpy.ops.wm.save_as_mainfile(filepath=ARQ)
print("salvo", ARQ)
