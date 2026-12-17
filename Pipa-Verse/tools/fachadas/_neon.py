import bpy
for n, c in (("MAT_ReeloWear_Neon", (1.0, 0.43, 0.0, 1)), ("MAT_Barbearia_Neon", (1.0, 0.19, 0.0, 1))):
    m = bpy.data.materials.get(n)
    if m:
        b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Emission Strength"].default_value = 2.5; b.inputs["Emission Color"].default_value = c; b.inputs["Base Color"].default_value = c
print("ok")
