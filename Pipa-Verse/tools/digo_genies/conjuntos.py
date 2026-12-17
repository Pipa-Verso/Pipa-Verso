# 30/10/2026 — roupas extras do Digo (pedido do Eduardo): ele troca de roupa a cada dia das missões, 4 variações:
#   0 = roupa atual (camiseta vermelha, bermuda M, meias, tênis) — APROVADA 30/10
#   1 = Camiseta Q1 (listrada) + Bermuda B2 (preta, coroa) + Boné N1 (preto, coroa) + tênis
#   2 = Moletom M5 (marinho, zíper, coroa verde) + Calça C1 (preta) + tênis
#   3 = Camiseta Q3 (preta REELO WEAR) + Boné N3 (grafite, borda clara) + Calça C4 (preta, rasgos e respingos) + tênis
# As peças são as do catálogo da Quebrada Store (sessão de roupas, Roupas/Quebrada/*.blend, versões _M), vestidas no
# corpo do Digo com a mesma deformação do jogo (vestir_digo.deformar) e ajustadas a ele.
import bpy, numpy as np
import vestir_digo as V

# cópias do Digo (Roupas/Digo/Roupas_Digo.blend, coleção Digo_extras_M): reassadas na malha reduzida (r70.py)
ARQ = r"D:/Pipa Verse/Pipa-Verse/Roupas/Digo/Roupas_Digo.blend"
CONJUNTOS = {
    1: ['Camiseta_Q1_Digo_M', 'Bermuda_B2_Digo_M', 'Bone_N1_Digo_M'],
    2: ['Moletom_M5_Digo_M', 'Calca_C1_Digo_M'],
    3: ['Camiseta_Q3_Digo_M', 'Bone_N3_Digo_M', 'Calca_C4_Digo_M'],
}


def trazer(n):
    nome_col = f'Digo_conj{n}'
    col = bpy.data.collections.get(nome_col) or bpy.data.collections.new(nome_col)
    if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
    objs = []
    for c in [c for c in col.objects]: bpy.data.objects.remove(c)
    for nome in CONJUNTOS[n]:
        with bpy.data.libraries.load(ARQ) as (a, b): b.objects = [nome]
        o = b.objects[0]; o.name = nome
        col.objects.link(o); mw = o.matrix_world.copy(); o.parent = None; o.matrix_world = mw
        for m in list(o.modifiers): o.modifiers.remove(m)
        objs.append(o)
    bpy.data.orphans_purge(do_recursive=True)
    return objs


def mostrar(n):
    """Só o conjunto n (0 = roupa atual) + tênis; meias só com bermuda."""
    for c in bpy.data.collections:
        if c.name.startswith('Digo_conj'):
            lc = bpy.context.view_layer.layer_collection.children.get(c.name)
            if lc: lc.hide_viewport = c.name != f'Digo_conj{n}'
            for o in c.objects: o.hide_render = c.name != f'Digo_conj{n}'
    calca = n in (2, 3)
    for o in bpy.data.collections['Digo_roupas'].objects:
        fica = o.name.startswith('Tenis') or (n == 0) or o.name.startswith('Meia')     # meia por baixo da calça também
        o.hide_viewport = o.hide_render = not fica
    lc = bpy.context.view_layer.layer_collection.children.get('Digo_roupas')
    if lc: lc.hide_viewport = False
