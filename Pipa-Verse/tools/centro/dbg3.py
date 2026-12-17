import bpy
sc = bpy.context.scene
print("view", sc.view_settings.view_transform, sc.view_settings.look, sc.view_settings.exposure, "sol", bpy.data.objects["Sol_Centro"].data.energy)
sc.view_settings.view_transform = 'Standard'; sc.view_settings.look = 'None'
bpy.data.objects["Sol_Centro"].data.energy = 2.5
nt = sc.world.node_tree; [n for n in nt.nodes if n.bl_idname == "ShaderNodeBackground"][0].inputs[1].default_value = 0.6
CODE = open(r"D:\Pipa Verse\Pipa-Verse\tools\centro\foto_camera.py", encoding="utf-8").read()
exec(compile(CODE, "f", "exec"), {"bpy": bpy, "MODO": "MATERIAL", "VISTA": "persp", "FOTO": "m_sul3", "POS": (0, -330, 140), "ALVO": (0, -10, 10)})
