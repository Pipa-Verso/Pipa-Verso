# 16/10/2026 (placas APROVADAS pelo Eduardo): exporta para o Unity as placas do plano, como aprovadas no Blender — sem a sapata
# (fundação enterrada), poste até 10 cm abaixo do chão, origem no pé do poste. Saída: tools/sinalizacao/fbx/<codigo>.fbx
# (o copiar para Assets/PipaVerse/Resources/Placas é feito à parte, com o Unity fora do Play). Frente da placa = −Y do Blender.
import bpy, os, sys, importlib.util
P = r"D:\Pipa Verse\Pipa-Verse\cenarios\Sinalização de transito\placas"
SAI = r"D:\Pipa Verse\Pipa-Verse\tools\sinalizacao\fbx"
PLACAS = {"R-1": ("Reg", "R-1_parada_obrigatoria"), "R-2": ("Reg", "R-2_"), "R-3": ("Reg", "R-3_"),
          "R-19_30": ("Reg", "R-19_30_"), "R-19_40": ("Reg", "R-19_40_"), "R-19_50": ("Reg", "R-19_50_"), "R-19_60": ("Reg", "R-19_60_"),
          "R-24a_dir": ("Reg", "R-24a_dir_"), "A-2a": ("Adv", "A-2a_"), "A-2b": ("Adv", "A-2b_"), "A-32b": ("Adv", "A-32b_")}
# a mesma função que o Eduardo viu e aprovou (aprovar_placas_blender.py)
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\sinalizacao\aprovar_placas_blender.py", encoding="utf-8").read()
i = src.index("import bmesh"); j = src.index("PLACAS = [") if "PLACAS = [" in src[i:] else None
ini = src.index("import bmesh"); fim = src.index("    return len(set(apagar)), len(descer)") + len("    return len(set(apagar)), len(descer)")
exec(src[ini:fim])
for cod, (pasta, pref) in PLACAS.items():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    arq = next(f for f in sorted(os.listdir(os.path.join(P, pasta))) if f.startswith(pref) and f.endswith('.obj'))
    bpy.ops.wm.obj_import(filepath=os.path.join(P, pasta, arq), forward_axis='Y', up_axis='Z')
    obs = [o for o in bpy.data.objects if o.type == 'MESH']
    for o in obs: tirar_sapata(o); o.location = (0, 0, 0); o.name = cod
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1: bpy.ops.object.join()
    bpy.ops.export_scene.fbx(filepath=os.path.join(SAI, cod + ".fbx"), use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True, object_types={'MESH'}, mesh_smooth_type='FACE', path_mode='COPY', embed_textures=False)
    print('FBX', cod, arq)
print('EXPORT ok')
