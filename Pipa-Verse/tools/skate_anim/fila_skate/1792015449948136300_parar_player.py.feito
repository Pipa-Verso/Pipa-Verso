import bpy, sys
_tm = sys.modules.get("_skate_player")
if _tm is not None:
    _tm.acao = "__parado__"
    if getattr(_tm, "tick", None) and bpy.app.timers.is_registered(_tm.tick): bpy.app.timers.unregister(_tm.tick)
print("player parado")
