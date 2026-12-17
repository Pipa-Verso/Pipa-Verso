TRAB = [('A8_Legging_flare_rosa', [('rosa', '#EFA3B4'), ('preto', '#151515'), ('lilas', '#B8A3D4')], dict(tecido='bi_stretch', tile=0.08, rug=0.62, pesponto=1.0)),
        ('A12_Ciclista_preto', [('preto', '#161616'), ('branco', '#ECECEA'), ('rosa', '#EE4C98'), ('cinza', '#A6A8AB'), ('rosaclaro', '#F2CACF')], dict()),
        ('A13_Legging_preto', [('preto', '#171717'), ('cinza', '#9C9EA1'), ('rosa', '#F1B2C0'), ('marinho', '#1F2847'), ('marrom', '#7A3F2B')], dict()),
        ('A13_Saia_preto', [('preto', '#171717'), ('cinza', '#9C9EA1'), ('rosa', '#F1B2C0'), ('marinho', '#1F2847'), ('marrom', '#7A3F2B')], dict()),
        ('A10_Saia_plissada_preto', [('preto', '#161616'), ('vermelho', '#C4142C'), ('branco', '#F0EEE8'), ('rosa', '#E8B4C1'), ('marinho', '#1E2A45'), ('cinza', '#9C9EA2'), ('vinho', '#741C2A'), ('caramelo', '#985A33')],
         dict(tecido='knitted_fleece', tile=0.06, canelado=dict(passo=0.004, tags=(3,), forca=0.7)))]
import os; os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import bpy, sys, importlib; sys.path.insert(0, os.getcwd())
import texturas as tx, ali_23 as A; [importlib.reload(m) for m in (tx, A)]
L = tx.lin
def cfg(c, tecido='cotton_jersey', tile=0.05, rug=0.82, canelado=None, **kw):
    d = dict(tecido=tecido, tile=tile, var=0.25, forca_trama=0.6, rugas=0.3, pesponto=0.0, linha=c,
             cores={k: c for k in (0, 3, 9, 10, 11)}, rug={0: rug, 3: rug, 9: rug, 10: rug, 11: rug})
    if canelado: d['canelado'] = canelado
    d.update(kw)
    if d.get('pesponto'): d['linha'] = tuple(x * 0.72 for x in c[:3]) + (1,)
    return d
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
