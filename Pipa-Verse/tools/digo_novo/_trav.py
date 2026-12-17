NOME="digo_puxar_linha"
import bpy
NOME = globals().get("NOME")
a = bpy.data.actions[NOME]; a.name = NOME + "_APROVADA"; a.use_fake_user = True
bpy.ops.wm.save_mainfile(); print("ok", a.name)
