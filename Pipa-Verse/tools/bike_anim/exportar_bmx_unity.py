# Exporta para o Unity (só com as aprovações): poses pedalar_bmx_APROVADA (em pé, rápido) e pedalar_sentado_bmx_APROVADA
# (sentado, devagar), com dedos; as 4 BMX em FBX (peças separadas, no repouso: pedivela a 0°, selim/canote ajustados pelo
# tubo, cubo traseiro da Preta corrigido) e as cores dos materiais. Não muda nenhuma ação aprovada.
import bpy, sys, json, os
from mathutils import Matrix
UN = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
src = open(r"D:/Pipa Verse/Pipa-Verse/Animacoes/CMU/exportar_pose_json.py", encoding="utf-8").read()
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
a = '"RightUpLeg", "RightLeg", "RightFoot", "RightToeBase"]'
src = src.replace(a, a + ' + ' + repr(DEDOS))
for arq, acao in (("pose_pedalar_bmx", "pedalar_bmx_APROVADA"), ("pose_pedalar_sentado_bmx", "pedalar_sentado_bmx_APROVADA")):
    sys.argv = ["blender", "--", UN + "Resources/" + arq + ".json", acao]
    exec(compile(src, "exportar_pose_json.py", "exec"), {"__name__": "__main__"})
pasta = UN + "Objetos/BMX/"; os.makedirs(pasta, exist_ok=True)
def M(l): return Matrix([l[i * 4:i * 4 + 4] for i in range(4)])
cores = {}
azul_hub = [o for o in bpy.data.objects["BMX_Azul"].children if o.name.startswith("Hear hub")][0]
for cor in ("Azul", "Vermelha", "Lilas", "Preta"):
    R = bpy.data.objects["BMX_" + cor]
    guard = {}
    for o in R.children:
        if o.animation_data and o.animation_data.action: guard[o.name] = o.animation_data.action; o.animation_data.action = None
    loc0, rot0 = R.location.copy(), R.rotation_euler.copy()
    R.location = (0, 0, 0); R.rotation_euler = (0, 0, 0); bpy.context.view_layer.update()
    for o in R.children:
        m = M(o["repouso"])
        if o.name.startswith("Hear hub") and cor == "Preta": m = M(azul_hub["repouso"])        # cubo fora do lugar no asset
        o.matrix_world = R.matrix_world @ m
    bpy.context.view_layer.update()
    for o in bpy.context.selected_objects: o.select_set(False)
    R.select_set(True)
    for o in R.children: o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = R
    bpy.ops.export_scene.fbx(filepath=pasta + f"BMX_{cor}.fbx", use_selection=True, object_types={'EMPTY', 'MESH'}, axis_forward='-Z', axis_up='Y',
                             bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', bake_anim=False, path_mode='COPY', embed_textures=False, mesh_smooth_type='FACE')
    for o in R.children:
        for m in o.data.materials:
            if m and m.use_nodes:
                b = [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED']
                img = [n.image for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image]
                if b: cores[m.name] = dict(cor=[round(c, 4) for c in b[0].inputs["Base Color"].default_value], metal=round(b[0].inputs["Metallic"].default_value, 3),
                                           aspereza=round(b[0].inputs["Roughness"].default_value, 3), textura=bool(img))
    R.location, R.rotation_euler = loc0, rot0
    for n, ac in guard.items(): bpy.data.objects[n].animation_data.action = ac
    print("FBX", cor, len(R.children), "peças")
json.dump(cores, open(pasta + "materiais_bmx.json", "w"), indent=1, ensure_ascii=False)
import shutil
shutil.copy(r"D:/Pipa Verse/Pipa-Verse/Elementos Cenario/Bikes/bmx-bikes/textures/bike.png", pasta + "bike.png")
print("materiais:", sorted(cores))
bpy.context.scene.frame_set(0)
