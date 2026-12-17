# t02 rodada5-selim — impacto do selim novo nas OUTRAS ações aprovadas com a BMX (corpo × selim na malha, todos os quadros):
# pior "dentro" (mm) e menor folga (mm) de quadril/coxas/pernas contra o Seat, e mão × selim (seat grab).
import bpy
from mathutils.bvhtree import BVHTree
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t02_manobras_bike1/rodada5_selim/bunda_selim.py", encoding="utf-8").read())
_IM_G = bpy.data.objects['Genies']; _IM_R = bpy.data.objects['BMX_Azul']
_IM_MAO = [i for i, n in enumerate(_BS_DONO) if 'Hand' in n]
def _par_bike(a):
    b = a.replace('_APROVADA', '_bike_APROVADA')
    if a == 'pedalar_bmx_sprint_PEDAL1311': return 'bmx_balanco_sprint_APROVADA'
    if a == 'bmx_bunnyhop_PEDAL1311': return 'bmx_bunnyhop_bike_APROVADA'
    return b if b in bpy.data.actions else None
def acoes_bmx():
    out = ['pedalar_bmx_PEDAL1311', 'pedalar_bmx_sprint_PEDAL1311', 'bmx_bunnyhop_PEDAL1311', 'parado_bmx_APROVADA', 'montar_bmx_APROVADA']
    out += sorted(a.name for a in bpy.data.actions if a.name.startswith('bmx_') and a.name.endswith('_APROVADA') and '_bike_' not in a.name and '_peca_' not in a.name
                  and '_guidao_' not in a.name and 'balanco' not in a.name and a.name != 'bmx_bunnyhop_APROVADA')
    return out
def impacto(acoes=None, passo=1):
    sc = bpy.context.scene; res = {}
    ad = _IM_G.animation_data; a0 = ad.action; _IM_R.animation_data_create(); b0 = _IM_R.animation_data.action
    loc0, rot0 = _IM_R.location.copy(), _IM_R.rotation_euler.copy()
    for a in (acoes or acoes_bmx()):
        ad.action = bpy.data.actions[a]
        if ad.action_slot is None and ad.action.slots: ad.action_slot = ad.action.slots[0]
        b = _par_bike(a); _IM_R.animation_data.action = bpy.data.actions[b] if b else None
        if b and _IM_R.animation_data.action_slot is None: _IM_R.animation_data.action_slot = _IM_R.animation_data.action.slots[0]
        if not b: _IM_R.location, _IM_R.rotation_euler = loc0, rot0
        fr = ad.action.frame_range; pd = 0.0; pf = 9900.0; qd = None; pm = 9900.0
        for f in range(int(fr[0]), int(fr[1]) + 1, passo):
            sc.frame_set(f); bpy.context.view_layer.update(); r = bunda_selim()
            g = r['geral']
            if g['dentro_mm'] > pd: pd = g['dentro_mm']; qd = f
            pf = min(pf, g['folga_mm'])
            sv, sp = _bs_vs(bpy.data.objects['Seat']); arv = BVHTree.FromPolygons(sv, sp); vc, _ = _bs_vs(_BS_CORPO)
            for i in _IM_MAO:
                loc, n, idx, d = arv.find_nearest(vc[i], 0.05)
                if loc is not None: pm = min(pm, -d if _bs_dentro(arv, vc[i]) else d)
        res[a] = {'dentro_max_mm': round(pd, 1), 'q': qd, 'folga_min_mm': round(pf, 1), 'mao_selim_min_mm': round(pm, 1) if pm < 9000 else None}
    ad.action = a0; _IM_R.animation_data.action = b0
    if not b0: _IM_R.location, _IM_R.rotation_euler = loc0, rot0
    return res
