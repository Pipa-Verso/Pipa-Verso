from mathutils import Vector
OVERLAYS = False; SHADING = 'MATERIAL'
for v, nm in (("rosto", "olhos_rosto"), ("rosto34", "olhos_rosto34")):
    COL="Gato"; VISTA=v; NOME=nm; OBJS=["Olho_E", "Olho_D"]; FIXO=(Vector((-0.06, -0.33, 0.24)), Vector((0.06, -0.2, 0.37)))
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
