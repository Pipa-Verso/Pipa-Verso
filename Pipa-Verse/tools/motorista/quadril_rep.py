import bpy
G = bpy.data.objects["Genies"]
b = G.data.bones
print("quadril em repouso: %.4f m; cabeça %.4f; pé %.4f" % ((G.matrix_world @ b["Hips"].head_local).z, (G.matrix_world @ b["Head"].head_local).z, (G.matrix_world @ b["LeftFoot"].head_local).z))
