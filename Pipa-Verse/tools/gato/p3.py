novos = [o for o in bpy.data.collections["Gato_assado"].objects if o.type == 'MESH']
for v, nm in (("lado", "assado_lado"), ("tres4", "assado_tres4"), ("frente", "assado_frente"), ("cima", "assado_cima")):
    COL="Gato_assado"; VISTA=v; NOME=nm; OBJS=[o.name for o in novos]
    exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\foto.py", encoding="utf-8").read())
