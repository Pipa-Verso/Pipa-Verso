# t02 rodada6-parado (13/11/2026) — parado_bmx / montar_bmx com o tênis do jogo (Tenis_T2_M_unity): mede, NA MALHA, por quadro,
# a sola de cada pé contra o CHÃO REAL z=0 (tênis + pé do corpo; − = dentro do chão), o pé contra o SEU pedal (medir_pe_pedal.py)
# e a mão contra a manopla. Põe a BMX em modo parado (pedais na vertical θ=0, 2°; ações do pedalar desligadas, como bmx_modo.py).
import bpy, math
from mathutils import Vector, Matrix
T = r"D:\Pipa Verse\Pipa-Verse\tools"
exec(open(T + r"\agentes_12-11\t02_manobras_bike1\rodada5_pose\medir_pe_pedal.py", encoding="utf-8").read())

def bmx_parado():
    R.rotation_mode = 'XYZ'
    if R.animation_data and R.animation_data.action: R.animation_data.action = None
    for o in R.children:
        ad = o.animation_data
        if ad and ad.action: o["acao_pedalar"] = ad.action.name; ad.action.use_fake_user = True; ad.action = None
    R.rotation_euler = (0, math.radians(2.0), 0); bpy.context.view_layer.update()
    def rep(o): return Matrix([o["repouso"][i * 4:i * 4 + 4] for i in range(4)])
    C = Vector((0, 0.001, 0.2955)); th = 0.0
    rot = Matrix.Translation(C) @ Matrix.Rotation(th, 4, 'X') @ Matrix.Translation(-C)
    PED = {"Pedal": Vector((0.116, -0.007, 0.140)), "Pedal.001": Vector((-0.113, 0.009, 0.451))}
    for o in R.children:
        n = o.name; m = rep(o)
        if n.startswith(("Crankset", "Dental")): m = rot @ m
        elif n in PED:
            p0 = PED[n]; m = m.copy(); m.translation = m.translation + ((C + Matrix.Rotation(th, 3, 'X') @ (p0 - C)) - p0)
        o.matrix_world = R.matrix_world @ m
    bpy.context.view_layer.update()

def ligar(acao, acao_bike=None):
    G.animation_data.action = bpy.data.actions[acao]
    if G.animation_data.action_slot is None: G.animation_data.action_slot = G.animation_data.action.slots[0]
    R.animation_data_create(); R.animation_data.action = bpy.data.actions[acao_bike] if acao_bike else None
    if acao_bike and R.animation_data.action_slot is None: R.animation_data.action_slot = R.animation_data.action.slots[0]
    if not acao_bike: R.rotation_euler = (0, math.radians(2.0), 0)

def sola_chao():
    """menor z (mm) da malha de cada pé (tênis e corpo) no mundo; chão real z = 0."""
    vt, _ = _vs(TENIS); vc, _ = _vs(CORPO); out = {}
    for l in ('Left', 'Right'):
        zt = min(vt[i].z for i in _PE_T[l]); zc = min(vc[i].z for i in _PE_C[l])
        out[l] = (round(zt * 1000, 2), round(zc * 1000, 2))
    return out

def medir(acao, acao_bike=None, qs=None):
    ligar(acao, acao_bike); sc = bpy.context.scene; fr = bpy.data.actions[acao].frame_range
    res = {}
    for f in (qs or range(int(fr[0]), int(fr[1]) + 1)):
        sc.frame_set(f); bpy.context.view_layer.update(); m = medir_quadro(); s = sola_chao()
        res[f] = {'chao_tenis_E': s['Left'][0], 'chao_tenis_D': s['Right'][0], 'chao_corpo_E': s['Left'][1], 'chao_corpo_D': s['Right'][1],
                  'pedal_E': m['pe_Left']['PE_X_PEDAL_mm'], 'pedal_D': m['pe_Right']['PE_X_PEDAL_mm'],
                  'mao_E': (m['mao_Left']['folga_mm'], m['mao_Left']['dentro_mm']), 'mao_D': (m['mao_Right']['folga_mm'], m['mao_Right']['dentro_mm'])}
    return res
