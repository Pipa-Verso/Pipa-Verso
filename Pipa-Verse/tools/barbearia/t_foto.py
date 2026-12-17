import bpy, sys, importlib
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\barbearia\blender")
import foto; importlib.reload(foto)
G = bpy.data.objects["Genies"]; c = G.matrix_world.translation
bpy.context.scene.frame_set(0)
print(foto.foto("teste_frente", c + __import__("mathutils").Vector((0, -0.25, 0.75)), 0, 5, 2.6))
print(foto.foto("teste_perfil", c + __import__("mathutils").Vector((0, -0.25, 0.75)), 90, 5, 2.6))
