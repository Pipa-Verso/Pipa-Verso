# 30/10/2026 — fotos de frente/costas de cada peça das meninas (AliExpress) para a página de escolha loja × guarda-roupa.
import bpy, sys, json, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import foto as F; importlib.reload(F)
from mathutils import Vector
R = r"D:/Pipa Verse/Pipa-Verse/tools/roupas/meninas/escolha/"
I = json.load(open(R + "itens.json", encoding="utf-8"))
A, B = @FAIXA@
def colecao(n):
    c = bpy.data.collections.get(n) or bpy.data.collections.new(n)
    if c.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(c)
    for o in list(c.objects): c.objects.unlink(o)
    return c
cc = colecao('FOTO_CORPO')
for o in bpy.data.collections['Corpo_F'].objects:
    if 'roupa' not in o.name: cc.objects.link(o)
for it in I[A:B]:
    cp = colecao('FOTO_PECA')
    for n in it['obj']:
        o = bpy.data.objects.get(n)
        if o: cp.objects.link(o)
        else: print('FALTA', n)
    for c in bpy.data.collections:
        lc = bpy.context.view_layer.layer_collection.children.get(c.name)
        if lc: lc.hide_viewport = c.name not in ('FOTO_PECA', 'FOTO_CORPO')
    lo, hi = F.caixa(['FOTO_PECA']); c = (lo + hi) / 2
    tam = max(hi.x - lo.x, (hi.z - lo.z) * 1.6, 0.55)
    for vista, d in (('frente', Vector((0, -1, 0))), ('costas', Vector((0, 1, 0)))):
        F.foto(f"esc_{it['id']}_{vista}", None, c + d * tam * 1.2 * 50 / 36, c, 50)
    print('FOTO', it['id'])
