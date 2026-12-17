# Lê do 02_correcoes_0310.blend (sem abrir o arquivo) os nomes de objetos por prefixo e as dimensões
# de amostras: escadas, degraus de rua, postes, portas, calçadas/asfalto, guarda-corpos.
import bpy, re, collections
REF = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
with bpy.data.libraries.load(REF, link=True) as (src, dst):
    nomes = list(src.objects)
    cont = collections.Counter(re.sub(r"[\d_.]+$", "", n.split(".")[0]) for n in nomes)
    print("objetos", len(nomes))
    for k, v in cont.most_common(60): print(f"  {v:5d} {k}")
    quer = []
    for pad in ("EscadaLaje", "EscadaFerro", "EscadaMao", "Degrau_", "Poste_", "AbGLB", "Asfalto", "Calcada", "Guia", "corrimao", "Escadaria", "Toldo", "inst24_1"):
        quer += [n for n in nomes if n.startswith(pad)][:3]
    dst.objects = quer
for o in dst.objects:
    if o is None: continue
    d = o.dimensions
    bb = [o.matrix_world @ __import__("mathutils").Vector(c) for c in o.bound_box]
    zs = [v.z for v in bb]
    print(f"{o.name:40s} dim {d.x:6.2f} {d.y:6.2f} {d.z:6.2f}  z {min(zs):6.2f}..{max(zs):6.2f}  verts {len(o.data.vertices) if o.type=='MESH' else '-'}")
for o in list(dst.objects):
    if o is not None: bpy.data.objects.remove(o)
for l in list(bpy.data.libraries): bpy.data.libraries.remove(l)
