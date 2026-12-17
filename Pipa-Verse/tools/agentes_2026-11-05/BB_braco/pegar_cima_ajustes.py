# BB 05/11 — ajustes para a pega nova (carregado por pegar_cima.py logo depois dos ajudantes)
# 1) a pose final = quadro 0 da segurar_foto_cima (a nova); 2) pinça no CHÃO = a pinça aprovada no canto INFERIOR direito
# (borda de baixo = a do lado do jogador), girada TH_CHAO em volta do eixo da pinça; 3) subindo, a pega vira para a de pé.
A_C = bpy.data.actions["segurar_foto_cima"]; FA_C = bpy.data.actions["segurar_foto_cima_foto"]
G.animation_data.action = A_C; sc.frame_set(0); upd()
BASE_OK = {pb.name: pb.matrix_basis.copy() for pb in G.pose.bones}
HH0 = Wm(M_ + "Hand").copy(); MF0 = foto_da_acao(FA_C, 0)
DEDOS_C = {n: G.pose.bones[n].matrix_basis.copy() for n in DEDOS_OK}
REL_C = HH0.inverted() @ MF0
G.animation_data.action = None; zerar()
# no chão: a pinça APROVADA (ponta do indicador por baixo da borda, polegar por cima), na borda de LONGE como na aprovada —
# só que a imagem da foto do chão fica girada 180° (a borda de longe passa a ser a de BAIXO da imagem e o canto pego, o
# inferior direito). Subindo, a mão gira e a pega vira para a de pé (dedos e papel juntos, medido na pele).
SOBE_CHAO = CANTO_Y
_PRMB = json.load(open(BB + "/prm_pegar.json")) if os.path.exists(BB + "/prm_pegar.json") else {}
REL = hrel_novo(_PRMB.get("th", 180.0), _PRMB.get("phi", 0.0), SOBE_CHAO).inverted()   # giro da pinça no papel (busca)
PIN = Vector((PIN_OLD.x, -H / 2 + SOBE_CHAO, PIN_OLD.z))
def foto_chao(lug, beta=0.0):
    """foto deitada no chão, imagem girada 180° (cima da imagem para o jogador); beta = borda de longe (a de BAIXO da imagem)
    levantada, girando em volta da de perto (a de cima)"""
    canto = PC + TOPO * SALA["meia_alt"] + DIR * SALA["meia_larg"]
    c = canto - TOPO * (H / 2) - DIR * (W / 2); c.y = SALA["chao_y"] + 0.0005
    x = -dir2b(DIR, lug); y = -dir2b(TOPO, lug); z = x.cross(y).normalized()   # imagem girada 180° no chão
    M = Matrix((x, y, z)).transposed().to_4x4(); M.translation = u2b(c, lug)
    if beta:
        piv = M @ Vector((0, H / 2, 0))
        M = Matrix.Translation(piv) @ Matrix.Rotation(math.radians(-beta), 4, x) @ Matrix.Translation(-piv) @ M
    return M

def _w_troca(f):
    return ss((f - (F_PEGA + 4)) / ((F_FIM - 6) - (F_PEGA + 4)))

def troca_pega(f):
    """dedos: da pinça do chão para a pega de pé, falange por falange (quatérnion)"""
    w = _w_troca(f)
    if w <= 0: return
    for n, Mb in DEDOS_C.items():
        pb = G.pose.bones[n]; q0 = pb.matrix_basis.to_quaternion(); q1 = Mb.to_quaternion()
        pb.rotation_mode = 'XYZ'; pb.rotation_euler = q0.slerp(q1, w).to_euler('XYZ')
    upd()

CONTATO = {}
def foto_na_mao_troca(f):
    """foto presa na mão: a relação mão→foto passa da pinça do chão para a de pé; o papel é recentrado entre a pele do
    polegar e a do indicador (medido na malha), para nunca atravessar nem descolar"""
    w = _w_troca(f) if f > F_PEGA else 0.0
    if f >= F_FIM - 6: w = 1.0 if f >= F_FIM else w
    la, ra, _ = REL.decompose(); lb, rb, _ = REL_C.decompose()
    Rl = Matrix.LocRotScale(la.lerp(lb, w), ra.slerp(rb, w), None)
    Mf = Wm(M_ + "Hand") @ Rl
    pts = malha_mundo(); inv = Mf.inverted(); z = Vector(Mf.to_3x3().col[2]).normalized()
    pc = Mf @ Vector((PIN.x, -H / 2 + (SOBE_CHAO + (SOBE - SOBE_CHAO) * w), 0))
    perto = lambda p: ((p - pc) - z * (p - pc).dot(z)).length < 0.03
    th = [(pts[i] - pc).dot(z) for i in VTH if perto(pts[i])]
    ix = [(pts[i] - pc).dot(z) for i in VIX if perto(pts[i])]
    if th and ix:
        a, b = min(th), max(ix); Mf = Matrix.Translation(z * ((a + b) * 0.5)) @ Mf; CONTATO[f] = (a - b)
    return Mf
