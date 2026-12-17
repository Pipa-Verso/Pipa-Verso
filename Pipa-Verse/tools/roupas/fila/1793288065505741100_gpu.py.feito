import bpy
p = bpy.context.preferences.addons['cycles'].preferences
for t in ('OPTIX', 'CUDA', 'HIP', 'ONEAPI'):
    try:
        p.compute_device_type = t; p.get_devices()
        ds = [(d.name, d.type) for d in p.devices if d.type == t]
        print(t, ds)
    except Exception as e: print(t, 'erro', e)
