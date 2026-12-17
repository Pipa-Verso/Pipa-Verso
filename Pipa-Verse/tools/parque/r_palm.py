import bpy
m = bpy.data.objects["LIB_Palmeira"].data
for mt in m.materials:
    print("mat", mt.name, mt.diffuse_color[:], mt.use_nodes)
    if mt.use_nodes:
        for n in mt.node_tree.nodes: print("  ", n.type, n.name, getattr(n, "image", None) and (n.image.name, n.image.filepath, n.image.size[:], bool(n.image.packed_file)))
print("uv", [u.name for u in m.uv_layers], "verts", len(m.vertices))
import sys
sys.path.insert(0, r"D:\Pipa Verse\Pipa-Verse\tools\parque")
import gerar_parque as G
print(G.foto("perto_palmeira", (-60, -40, 25), (-75, -10, 3), lente=35))
