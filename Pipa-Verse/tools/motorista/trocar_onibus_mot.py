# Ônibus novo no arquivo do motorista (06/10): tira o Mot_Onibus velho (Caio + cabine improvisada) e as ações *_onibus,
# traz a coleção Onibus nova de carros_animados.blend, na origem do avatar, girada 180° (frente = frente do avatar, -Y).
import bpy
G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
w = bpy.context.window_manager.windows[0]; ar = [x for x in w.screen.areas if x.type == "VIEW_3D"][0]
with bpy.context.temp_override(window=w, area=ar):
    if bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
for t in G.animation_data.nla_tracks: t.mute = True
G.animation_data.action = None
v = bpy.data.collections.get("Mot_Onibus")
if v: bpy.data.batch_remove(ids=list(v.all_objects)); bpy.data.collections.remove(v)
acoes = [a for a in bpy.data.actions if a.name.endswith("_onibus") or "_onibus" in a.name]
print("ações velhas do ônibus apagadas:", len(acoes)); bpy.data.batch_remove(ids=acoes)
bpy.ops.outliner.orphans_purge(do_recursive=True)
CA = r"D:\Pipa Verse\Pipa-Verse\Animacoes\Blender\carros_animados.blend"
with bpy.data.libraries.load(CA, link=False) as (src, dst): dst.collections = ["Onibus"]
col = dst.collections[0]; col.name = "Mot_Onibus"; bpy.context.scene.collection.children.link(col)
raiz = bpy.data.objects["Veiculo_Onibus"]
for o in col.all_objects: o.animation_data_clear()
raiz.location = O; raiz.rotation_euler = (0, 0, 3.14159265)
for o in col.all_objects:
    if "_Pivo_" in o.name or "_Roda_" in o.name: o.rotation_euler = (0, 0, 0)
for k in ("Fusca", "Chevette", "Kia"): bpy.data.collections["Mot_" + k].hide_viewport = True
col.hide_viewport = False
bpy.app.driver_namespace["carro_motorista"] = "Onibus"
bpy.context.view_layer.update()
print("Mot_Onibus novo:", len(col.all_objects), "objetos; raiz", tuple(raiz.location))
