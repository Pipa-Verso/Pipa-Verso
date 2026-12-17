import bpy
ns = bpy.app.driver_namespace; ns["_pend"] = []; ns["_toca_gta4"] = False          # para o tocador antes de renomear
for velho in ("reacao_empurrao_esquerda", "reacao_empurrao_direita", "reacao_grogue_laco", "reacao_flinch"):
    a = bpy.data.actions.get(velho); novo = velho + "_APROVADA"
    assert a is not None, velho
    assert bpy.data.actions.get(novo) is None, novo + " já existe"
    a.name = novo; a.use_fake_user = True
    print("renomeada:", velho, "->", a.name, a.frame_range[:])
bpy.ops.wm.save_mainfile(); print("salvo", bpy.data.filepath)
