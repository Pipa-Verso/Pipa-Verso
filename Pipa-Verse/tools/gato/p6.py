from mathutils import Vector
OVERLAYS = False; SHADING = 'MATERIAL'
for i, nome in enumerate(("Laranjado", "Branco", "Preto", "Siames")):
    x = (i - 1.5) * 0.30
    COL="Gato_variacoes"; VISTA="rosto34"; NOME="var_" + nome; OBJS=["Gato_" + nome]; FIXO=(Vector((x - 0.12, -0.32, 0.0)), Vector((x + 0.12, 0.3, 0.38)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
