# 16/10/2026: o Eduardo aprovou o empurrão por trás; o agente parou antes de renomear. Renomeia e salva no arquivo único.
import bpy
a = bpy.data.actions.get("reacao_empurrao_costas")
if a and "reacao_empurrao_costas_APROVADA" not in bpy.data.actions: a.name = "reacao_empurrao_costas_APROVADA"; a.use_fake_user = True
bpy.ops.wm.save_mainfile(); print("RENOMEADA", [n for n in bpy.data.actions.keys() if "empurrao" in n])
