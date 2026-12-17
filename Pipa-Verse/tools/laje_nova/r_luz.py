import bpy, math, sys
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\laje_nova")
from ln_base import srgb
col = bpy.data.collections.get("LN_Luz") or bpy.data.collections.new("LN_Luz")
if col.name not in bpy.data.collections["Laje_Nova"].children: bpy.data.collections["Laje_Nova"].children.link(col)
sol = bpy.data.objects.get("Sol_fim_de_tarde")
if not sol:
    ld = bpy.data.lights.new("Sol_fim_de_tarde", 'SUN'); sol = bpy.data.objects.new("Sol_fim_de_tarde", ld); col.objects.link(sol)
sol.data.energy = 4.0; sol.data.color = (1.0, 0.86, 0.68); sol.data.angle = math.radians(1.5)
sol.rotation_euler = (math.radians(52), 0, math.radians(-115)); sol.location = (0, 0, 80)
w = bpy.context.scene.world or bpy.data.worlds.new("Mundo"); bpy.context.scene.world = w; w.use_nodes = True
bg = w.node_tree.nodes.get("Background"); bg.inputs[0].default_value = (*srgb("9cc7ee"), 1); bg.inputs[1].default_value = 0.9
for n in ("mata_folha_A", "mata_folha_B"):
    m = bpy.data.materials[n]; b = [x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'][0]
    b.inputs["Emission Color"].default_value = m.diffuse_color; b.inputs["Emission Strength"].default_value = 0.35
    if "Transmission Weight" in b.inputs: b.inputs["Transmission Weight"].default_value = 0.0
bpy.context.scene.eevee.use_shadows = True if hasattr(bpy.context.scene.eevee, "use_shadows") else None
bpy.ops.wm.save_mainfile()
print("luz ok")
