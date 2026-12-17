import bpy
from mathutils import Vector
me = bpy.data.meshes["PosteGLB_Simples"]
low = [v.co for v in me.vertices if v.co.z < 1.0]; hi = [v.co for v in me.vertices if v.co.z > 7.5]
print("poste base x,y:", sum(v.x for v in low)/len(low), sum(v.y for v in low)/len(low), " topo x range:", min(v.x for v in hi), max(v.x for v in hi))
for n in ("arvore_palmeira", "arvore_arvore_media", "arvore_arvore_grande"):
    o = bpy.data.objects[n]
    for c in o.children:
        bpy.context.view_layer.update()
        cs = [c.matrix_world @ Vector(b) for b in c.bound_box]
        print(n, "->", c.name, c.data.name if c.data else None, "zmin", round(min(p.z for p in cs),2), "zmax", round(max(p.z for p in cs),2), "larg", round(max(p.x for p in cs)-min(p.x for p in cs),2), "loc", tuple(round(x,2) for x in c.location), "esc", tuple(round(x,2) for x in c.scale))
ref = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
with bpy.data.libraries.load(ref, link=False) as (src, dst):
    nomes = [m for m in src.meshes if m.startswith("EscadaMao")][:2] + [m for m in src.meshes if m.startswith("VaoMureta")][:1]
    dst.meshes = nomes
for me in dst.meshes:
    vs = [v.co for v in me.vertices]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs))); mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    print(me.name, "verts", len(vs), "faces", len(me.polygons), "min", tuple(round(x,3) for x in mn), "max", tuple(round(x,3) for x in mx), "mats", [m.name for m in me.materials if m])
    zs = sorted(set(round(v.z, 3) for v in vs)); print("  níveis z (primeiros 30):", zs[:30], "...", len(zs))
    xs = sorted(set(round(v.x, 3) for v in vs)); ys = sorted(set(round(v.y, 3) for v in vs)); print("  xs:", xs[:20], " ys:", ys[:20])
    bpy.data.meshes.remove(me)
