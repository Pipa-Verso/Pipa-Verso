# Variantes "lado plano" das três plantas de vaso (folhagem, palmeirinha, arbusto) para vasos encostados em parede:
# a folhagem é cortada por um plano a 0,26 m do caule (bisect, descartando o lado da parede), como uma planta
# aparada contra o muro. Mesmos .blend de origem (Cenario/blender_revisao), mesma exportação FBX que as originais.
# Saída: Resources/Visuals/foliage_<nome>_plano.fbx + Cenario/blender_revisao/foliage_<nome>_plano.blend
# Uso: blender -b --factory-startup -P tools/plantas_lado_plano.py
import bpy, bmesh, os, sys
from mathutils import Vector

RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
UNI = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse")
BLEND = os.path.join(UNI, "Cenario", "blender_revisao")
VISUALS = os.path.join(UNI, "Resources", "Visuals")
CORTE_X = -0.26          # plano de corte: tudo com X local < -0.26 (lado da parede) sai; o pote tem raio 0,29 no Unity antes da escala

def exportar(obj, caminho):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True); bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(filepath=caminho, use_selection=True, object_types={"MESH"},
                             apply_scale_options="FBX_SCALE_UNITS", add_leaf_bones=False, bake_anim=False, path_mode="COPY")

for nome in ("bush", "palm", "shrub"):
    bpy.ops.wm.open_mainfile(filepath=os.path.join(BLEND, f"foliage_{nome}.blend"))
    malhas = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    if not malhas: print("SEM MALHA", nome); continue
    bpy.ops.object.select_all(action="DESELECT")
    for o in malhas: o.select_set(True)
    bpy.context.view_layer.objects.active = malhas[0]
    if len(malhas) > 1: bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    antes = len(obj.data.vertices)
    bm = bmesh.new(); bm.from_mesh(obj.data)
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    # corta e descarta o lado da parede (X < CORTE_X)
    bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-4, plane_co=Vector((CORTE_X, 0, 0)), plane_no=Vector((-1, 0, 0)),
                           clear_outer=True, clear_inner=False)
    # folhas soltas que ficaram só com pedacinhos (< 3 vértices) somem
    bm.verts.ensure_lookup_table()
    bm.to_mesh(obj.data); bm.free()
    obj.data.update()
    obj.name = f"Foliage{nome.capitalize()}Plano"
    depois = len(obj.data.vertices)
    xs = [v.co.x for v in obj.data.vertices]
    print(f"{nome}: vertices {antes} -> {depois}, x min {min(xs):.3f} max {max(xs):.3f}")
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND, f"foliage_{nome}_plano.blend"))
    exportar(obj, os.path.join(VISUALS, f"foliage_{nome}_plano.fbx"))
print("PLANTAS_PLANAS_OK")
