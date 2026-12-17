import bpy, sys, importlib; sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import texturas as tx, foto; importlib.reload(tx); importlib.reload(foto)
MA = r"D:/Pipa Verse/Pipa-Verse/Roupas/Meninas/arte/"
n = 'C1'
for velho, novo in (('Blusa_teste', 'Blusa_' + n), ('Short_teste', 'Short_' + n)):
    o = bpy.data.objects.get(velho)
    if o: o.name = novo; o.data.name = novo
P = tx.PRETO
base = dict(tecido='waffle_pique_cotton', tile=0.06, var=0.25, forca_trama=0.55, rugas=0.35, linha=tx.lin('#202020'), pesponto=0.0)
BLUSA = dict(base, cores={0: P, 9: P, 10: P, 11: P}, rug={0: 0.62, 9: 0.80, 11: 0.80}, sem_pesponto=[0, 9, 10, 11],
             sublim=dict(dir=MA, frente=n + '_blusa_frente.png', costas=n + '_blusa_costas.png', caixa=(-0.172, 0.172, 0.800, 1.190), tags=(0, 10)),
             debrum=dict(larg=0.011, cor=P))
SHORT = dict(base, cores={0: P, 3: P, 9: P}, rug={0: 0.62, 3: 0.85, 9: 0.80}, sem_pesponto=[0, 3, 9],
             sublim=dict(dir=MA, frente=n + '_short_frente.png', costas=n + '_short_costas.png', caixa=(-0.150, 0.150, 0.625, 0.860), tags=(0,), x_manga=5.0),
             debrum=dict(larg=0.006, cor=P))
#tx.fazer('Blusa_' + n, BLUSA)
tx.fazer('Short_' + n, SHORT)
bpy.ops.wm.save_mainfile()
