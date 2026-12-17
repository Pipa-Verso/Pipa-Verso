import bpy, numpy as np
for n in ('Ref_slide_F', 'Ref_vibe_F'):
    c = bpy.data.collections.get(n); print('SL3', n, [ (o.name, len(o.data.vertices)) for o in c.objects] if c else None)
