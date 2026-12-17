import bpy
from mathutils import Vector
m = bpy.data.materials["Parede_3"]
print("tinta", m.get("tinta"), "diffuse", tuple(round(c, 3) for c in m.diffuse_color))
for l in m.node_tree.links: print("  ", l.from_node.bl_idname, l.from_socket.identifier, "->", l.to_node.bl_idname, l.to_socket.identifier, l.to_socket.name)
mix = [n for n in m.node_tree.nodes if n.bl_idname == "ShaderNodeMix"][0]
print("  mix", mix.data_type, mix.blend_type, [ (i, s.identifier, s.enabled) for i, s in enumerate(mix.inputs)])
sc = bpy.context.scene; print("world", sc.world.name if sc.world else None, [n.bl_idname for n in sc.world.node_tree.nodes] if sc.world else None)
env = [n for n in sc.world.node_tree.nodes if n.bl_idname == "ShaderNodeTexEnvironment"]
print("env img", env[0].image.name if env and env[0].image else None, env[0].image.size[:] if env and env[0].image else None)
# objetos compridos e finos nos interiores
for e in [o for o in bpy.data.objects if o.get("interior")]:
    for c in e.children_recursive:
        if c.type != 'MESH': continue
        cs = [c.matrix_world @ Vector(b) for b in c.bound_box]
        d = Vector((max(p.x for p in cs) - min(p.x for p in cs), max(p.y for p in cs) - min(p.y for p in cs), max(p.z for p in cs) - min(p.z for p in cs)))
        if max(d) > 3 and c.data.name.startswith("Movel_"): print("  grande", e["interior"], c.name, c.data.name, tuple(round(x, 2) for x in d))
