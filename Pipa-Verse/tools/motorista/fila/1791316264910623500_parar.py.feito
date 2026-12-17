import bpy, gc
parados = 0
for f in gc.get_objects():
    try:
        if callable(f) and getattr(f, "__name__", "") == "_passo" and bpy.app.timers.is_registered(f):
            bpy.app.timers.unregister(f); parados += 1
    except Exception: pass
print("temporizadores parados:", parados)
