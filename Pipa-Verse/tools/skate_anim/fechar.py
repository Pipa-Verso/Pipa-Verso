import bpy, sys
_t = sys.modules.get("_skate_player")
if _t:
    _t.acao = "parado"
    try: bpy.app.timers.unregister(_t.tick)
    except Exception: pass
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
print("salvo; fechando")
bpy.app.timers.register(lambda: bpy.ops.wm.quit_blender() and None, first_interval=1.0)
