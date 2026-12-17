import bpy
for o in sorted(bpy.data.collections["Biblioteca_assets"].objects, key=lambda o: o.name):
    if "dim" in o: print(f"{o.name:26s} {[round(v,2) for v in o['dim']]} rot={[round(v,2) for v in o.matrix_world.to_euler()]} esc={[round(v,3) for v in o.matrix_world.to_scale()]}")
