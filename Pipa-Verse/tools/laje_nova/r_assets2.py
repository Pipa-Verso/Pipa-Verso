import bpy
from mathutils import Vector, Matrix
ref = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
with bpy.data.libraries.load(ref, link=False) as (src, dst):
    ab = [m for m in src.meshes if m.startswith("AbGLB")]
    dst.meshes = [m for m in ab if m not in bpy.data.meshes]
print("AbGLB", ab)
lib = bpy.data.collections["Biblioteca_assets"]
for m in dst.meshes:
    if m: lib.objects.link(bpy.data.objects.new("LIBM_" + m.name, m))
# remove sobras inúteis
for n in ("Casa_G7_CaixaDagua_9", "Casa_G7_CaixaDagua_9.001", "Casa_G21_Janela_14", "Casa_G4_PortaSacada_02", "EscadaLaje_2001"):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)
# nomes LIB_ e normalização: pivô no centro da base, base em z=0
ren = {"Bush_01_LOD1": "LIB_Arbusto", "Tree_01_A_LOD1": "LIB_Arvore_A", "Tree_02_B_LOD1": "LIB_Arvore_B", "Poste_01": "LIB_Poste_rua",
       "LIBM_PosteGLB_ComCaixa": "LIB_Poste_rua_caixa", "LIBM_CaixaGLB": "LIB_CaixaDagua", "Casa_G21_Janela_13": "LIB_Janela",
       "Casa_G4_PortaSacada_01": "LIB_Porta_sacada", "Toldo_Casa_G133_lona": "LIB_Toldo_lona", "Toldo_Casa_G133_estrutura": "LIB_Toldo_estrutura",
       "Corrimao_1461": "LIB_Corrimao_1461", "Vaso_0098_monstera": "LIB_Vaso_monstera", "Vaso_0099_dypsis": "LIB_Vaso_dypsis",
       "LIBM_PlantaGLB_fejka": "LIB_Vaso_fejka", "LIBM_PlantaGLB_yucca_lite": "LIB_Vaso_yucca"}
for a, b in ren.items():
    o = bpy.data.objects.get(a)
    if o: o.name = b
for n in ("Vaso_0098_arbusto", "Vaso_0099_palmeirinha"):
    e = bpy.data.objects.get(n)
    if e:
        for c in list(e.children):
            mw = c.matrix_world.copy(); c.parent = None; c.matrix_world = mw
        bpy.data.objects.remove(e, do_unlink=True)
bpy.context.view_layer.update()
x = 0.0
for o in sorted(lib.objects, key=lambda o: o.name):
    if o.type != 'MESH': continue
    if o.name.startswith("LIB_Toldo"):   # toldo: estrutura e lona andam juntas, pivô da estrutura
        continue
    rot_esc = o.matrix_world.to_3x3()
    bb = [rot_esc @ Vector(c) for c in o.bound_box]
    mn = Vector([min(v[i] for v in bb) for i in range(3)]); mx = Vector([max(v[i] for v in bb) for i in range(3)])
    piv = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z))
    o.matrix_world = Matrix.Translation(Vector((x, -30, 0)) - piv) @ rot_esc.to_4x4()
    o["dim"] = [round(v, 3) for v in (mx - mn)]
    print(f"{o.name:28s} dim={o['dim']} malha={o.data.name} faces={len(o.data.polygons)}")
    x += max(mx.x - mn.x, 2) + 2
e = bpy.data.objects["LIB_Toldo_estrutura"]; l = bpy.data.objects["LIB_Toldo_lona"]
d = Vector((x + 3, -30, 0)) - e.matrix_world.translation
for o in (e, l): o.matrix_world = Matrix.Translation(d) @ o.matrix_world
bpy.ops.wm.save_mainfile()
