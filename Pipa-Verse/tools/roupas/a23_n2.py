import os; os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import bpy, sys, importlib; sys.path.insert(0, os.getcwd())
import texturas as tx, ali_23 as A; [importlib.reload(m) for m in (tx, A)]
L = tx.lin
def cfg(c, tecido='cotton_jersey', tile=0.05, rug=0.82, canelado=None, **kw):
    d = dict(tecido=tecido, tile=tile, var=0.25, forca_trama=0.6, rugas=0.3, pesponto=0.0, linha=c,
             cores={k: c for k in (0, 3, 9, 10, 11)}, rug={0: rug, 3: rug, 9: rug, 10: rug, 11: rug})
    if canelado: d['canelado'] = canelado
    d.update(kw); return d
def copia(src, nome):
    o = bpy.data.objects.get(nome)
    if not o:
        s = bpy.data.objects[src]; o = s.copy(); o.data = s.data.copy(); o.name = o.data.name = nome; o.data.materials.clear()
        for c in s.users_collection: c.objects.link(o)
    return o
for base, cores, kw in TRAB:
    for nome, hexa in cores:
        alvo = base.rsplit('_', 1)[0] + '_' + nome
        copia(base, alvo)
        A.fazer_liso(alvo, cfg(L(hexa), **kw))
    bpy.ops.wm.save_mainfile()
