# fotos em corte: um cubo grande corta (Boolean, só na tela) a porta do motorista (x > 0,47) ou o teto (z > 1,1);
# os modificadores saem no fim — nada muda nas malhas
import bpy, os
from mathutils import Vector
CARRO = bpy.app.driver_namespace.get("carro_motorista", "Fusca"); TAG = bpy.app.driver_namespace.get("tag_foto", "v1")
col = bpy.data.collections["Mot_" + CARRO]
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
CORTE_X = bpy.app.driver_namespace.get("corte_x", 0.47); CORTE_Z = bpy.app.driver_namespace.get("corte_z", 1.10)
sc = bpy.context.scene; sc.frame_set(bpy.app.driver_namespace.get("quadro_foto", 0))
w = bpy.context.window_manager.windows[0]; ar = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in ar.regions if x.type == 'WINDOW'][0]
sp = ar.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d; sp.lens = 50
def cubo(nome, centro, tam):
    me = bpy.data.meshes.new(nome); import bmesh; bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(nome, me); bpy.context.scene.collection.objects.link(o); o.location = centro; o.scale = tam; o.display_type = 'WIRE'; o.hide_render = True
    return o
def cortar(cortador):
    mods = []
    for o in col.all_objects:
        if o.type != 'MESH' or not o.data.polygons or o.hide_get(): continue
        m = o.modifiers.new("corte_foto", 'BOOLEAN'); m.operation = 'DIFFERENCE'; m.object = cortador; m.solver = 'FLOAT'; mods.append((o, m))
    cortador.hide_set(True); return mods
def descortar(mods, cortador):
    for o, m in mods: o.modifiers.remove(m)
    bpy.data.objects.remove(cortador)
def foto(nome, loc, dist, d):
    rv.view_perspective = 'PERSP'; rv.view_location = O + Vector(loc); rv.view_distance = dist; rv.view_rotation = Vector(d).normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=ar, region=r): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\fotos", f"{CARRO.lower()}_{nome}_{TAG}.png"))
c = cubo("corte_lado", O + Vector((CORTE_X + 5, 0, 2)), (10, 20, 10)); mods = cortar(c)
foto("corte_lado", (0.27, -0.35, 0.75), 2.3, (1, 0.05, 0.08)); foto("corte_lado_mao", (0.27, -0.5, 0.85), 1.1, (1, -0.25, 0.25))
foto("corte_pes", (0.27, -0.7, 0.35), 1.2, (1, 0.1, 0.35))
descortar(mods, c)
c = cubo("corte_teto", O + Vector((0, 0, CORTE_Z + 5)), (10, 20, 10)); mods = cortar(c)
foto("corte_cima", (0.27, -0.4, 0.75), 2.0, (0.15, 0.25, 1)); foto("corte_motorista_ve", (0.27, -0.3, 1.0), 1.0, (-0.1, 0.9, 0.5))
descortar(mods, c)
