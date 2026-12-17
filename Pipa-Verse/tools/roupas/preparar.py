# 30/10/2026 — prepara as roupas aprovadas (lojas/guarda-roupa) para o jogo, no Blender, peça por peça:
# 1) reduz a malha ao padrão Genies (≤ 7.500 triângulos; decimate que preserva UV e costuras),
# 2) copia os pesos da peça do catálogo equivalente (+ corpo onde é justo, pernas separadas na calça),
# 3) faz a versão masculina (deslocamento corpo F → corpo M) e prende no esqueleto M,
# 4) mede em poses: corpo atravessando a roupa e tecido esticado.
import bpy, sys, importlib, numpy as np
import pesos, poses as P

MAX_TRI = 7500


def reduzir(o, alvo=MAX_TRI):
    n = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if n <= alvo: return n, n
    d = o.modifiers.new('reduz', 'DECIMATE'); d.decimate_type = 'COLLAPSE'; d.ratio = alvo / n * 0.97
    d.use_collapse_triangulate = False; d.delimit = {'UV', 'SEAM'}
    with bpy.context.temp_override(object=o, active_object=o, selected_objects=[o]):
        bpy.ops.object.modifier_apply(modifier=d.name)
    return n, sum(len(p.vertices) - 2 for p in o.data.polygons)


def preparar(nome, ref, tipo, col_m):
    """tipo: 'cima' (camiseta/moletom), 'baixo' (calça/bermuda), 'cabeca' (boné), 'pe' (calçado)."""
    o = bpy.data.objects[nome]
    for m in [m for m in o.modifiers if m.type == 'ARMATURE']: o.modifiers.remove(m)
    antes, depois = reduzir(o)
    if tipo == 'cabeca':
        o.vertex_groups.clear(); g = o.vertex_groups.new(name='FaceBind'); g.add(list(range(len(o.data.vertices))), 1.0, 'REPLACE')
    else:
        pesos.copiar_pesos(o, bpy.data.objects[ref])
        if tipo in ('cima', 'baixo'): pesos.misturar_corpo(o)
        pesos.limpar_pesos(o)
        if tipo == 'baixo': pesos.lado_pernas(o)
    nm = nome + '_M'; old = bpy.data.objects.get(nm)
    if old: bpy.data.objects.remove(old)
    om = o.copy(); om.data = o.data.copy(); om.name = nm; om.data.name = nm
    for c in list(om.users_collection): c.objects.unlink(om)
    col_m.objects.link(om)
    for m in list(om.modifiers): om.modifiers.remove(m)
    om.parent = None; om.matrix_world.identity()
    pesos.para_masculino(om.data)
    pesos.amarrar(o, bpy.data.objects['Esq_F'])
    pesos.amarrar(om, bpy.data.objects['Esq_M']); om.matrix_parent_inverse.identity(); om.location = (0, 0, 0)
    return antes, depois


def medir(nome, s='F', poses=('bracos_cima', 'bracos_frente', 'passo', 'agachar', 'torcer')):
    """Pior penetração do corpo na peça (mm) e esticamento p99 por pose."""
    o = bpy.data.objects[nome]; esq = bpy.data.objects['Esq_' + s]; P.zerar(esq)
    pele = [bpy.data.objects[f'Corpo_{s}_{p}'] for p in ('3_pele', '6_pele')]
    bv, bt = P.juntar(pele); cv, ct, ce = P.malha(o); S1 = P.cobertos(bv, cv, ct)
    out = {}
    for ps in poses:
        P.aplicar(esq, ps)
        bv1, _ = P.juntar(pele); cv1, _, _ = P.malha(o)
        f = P.furos(bv1, S1, cv1, ct); e = P.esticar(cv, cv1, ce)
        out[ps] = (round(f[0][0] * 1000, 1) if f else 0.0, len(f), round(float(np.percentile(e, 99)), 2))
    P.zerar(esq)
    return out
