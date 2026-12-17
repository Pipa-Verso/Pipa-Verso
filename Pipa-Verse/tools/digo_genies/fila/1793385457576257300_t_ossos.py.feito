import bpy
a = bpy.data.objects['Esq_Digo_genies']
def f(b, d=0):
    print('  '*d + b.name); [f(c, d+1) for c in b.children]
for b in a.data.bones:
    if b.parent is None: f(b)
