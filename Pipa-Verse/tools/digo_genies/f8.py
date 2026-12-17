import bpy, sys, importlib, math; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_genies")
import foto; importlib.reload(foto)
from mathutils import Vector
C = ['Digo_genies', 'Esqueleto_Esq_Digo_genies', 'Digo_cabeca']
for c in bpy.context.view_layer.layer_collection.children: c.hide_viewport = c.name not in C
alvo = Vector((0, 0.02, 1.24))
for nome, d in (('baixo_f', (0, -0.8, -0.6)), ('baixo_l', (0.7, -0.3, -0.65)), ('baixo_t', (0, 0.6, -0.8))):
    foto.foto('bx_' + nome, None, alvo + Vector(d).normalized() * 0.45, alvo, 50)
# buracos: arestas de borda que sobraram na cabeça
import bmesh
bm = bmesh.new(); bm.from_mesh(bpy.data.objects['Digo_cabeca'].data)
b = [e for e in bm.edges if e.is_boundary]
print('arestas de borda na cabeça:', len(b), 'z:', sorted(set(round(min(v.co.z for v in e.verts), 2) for e in b))[:20])
print('faces', len(bm.faces))
