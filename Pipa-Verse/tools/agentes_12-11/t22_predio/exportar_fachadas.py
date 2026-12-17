# t22 — SÓ DEPOIS DO "APROVADO" do Eduardo. Rodar no Blender (MCP) com Torres_Fachada_APROVAR_2026-11-12.blend aberto.
# Por torre Tn: tools/agentes_12-11/t22_predio/unity/Torre_Tn_Fachada.fbx com Fachada_Tn, Fachada_Tn_LOD1 e Janelas_elev (só pilastras,
# faixas planas apagadas), nas coordenadas do mundo — mesmos eixos do exportar_elevadores_unity.py (encaixa no Elevador_Tn do Unity).
import bpy, os
SAI = r"D:\Pipa Verse\Pipa-Verse\tools\agentes_12-11\t22_predio\unity"; os.makedirs(SAI, exist_ok=True)
feitos = []
for T in ["T1", "T4", "T6", "T10", "T11", "T2", "T7"]:
    col = bpy.data.collections[f"Torre_{T}"]
    objs = [o for o in col.all_objects if o.name.startswith((f"Fachada_{T}", "Janelas_elev"))]
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    for o in objs:
        if o.name.startswith("Janelas_elev"): o.name = f"{T}_Pilastras"
    caminho = os.path.join(SAI, f"Torre_{T}_Fachada.fbx")
    bpy.ops.export_scene.fbx(filepath=caminho, use_selection=True, object_types={'MESH'}, use_mesh_modifiers=True, mesh_smooth_type='FACE',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', path_mode='STRIP')
    feitos.append(caminho)
result = {"fbx": feitos}
