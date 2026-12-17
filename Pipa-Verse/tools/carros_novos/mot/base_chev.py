import bpy
bpy.app.driver_namespace["carro_motorista"] = "Chevette"
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\carros_novos\mot\dirigir.py", encoding="utf-8").read(), {"__name__": "__fila__", "bpy": bpy})
G = bpy.data.objects["Genies"]
def P(b): return G.matrix_world @ G.pose.bones[b].head
O = G.matrix_world.translation.copy(); O.z = 0
for b in ("Hips", "LeftArm", "LeftHand", "RightHand", "LeftFoot", "RightFoot"): print(b, tuple(round(x, 3) for x in P(b) - O))
print("origem G", tuple(round(x,3) for x in G.matrix_world.translation), "rot", tuple(round(x,3) for x in G.rotation_euler), "escala", tuple(round(x,3) for x in G.scale))
