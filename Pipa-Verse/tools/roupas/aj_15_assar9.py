import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import camisa, ali_jeans as aj; importlib.reload(aj)
import foto; importlib.reload(foto)
V = aj.A9['azul']; aj.fazer('A9_Calca_azul', aj.cfg_a9(V), aj.pintores_a9(V))
bpy.context.scene.render.engine = 'BLENDER_EEVEE'
foto.hdri()
for vista in ('frente', '34', 'lado', 'costas'):
    foto.ver('aj_9_' + vista, ['Corpo_F', 'A9_Calca'], vista)
foto.ver('aj_9_zbarra', ['Corpo_F', 'A9_Calca'], '34', perto=((0.05, -0.02, 0.15), 0.26))
foto.ver('aj_9_zcos', ['Corpo_F', 'A9_Calca'], 'frente', perto=((0.0, -0.02, 0.77), 0.30))
