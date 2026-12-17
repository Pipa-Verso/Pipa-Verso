# REAÇÕES A GOLPE (15/10/2026) — esqueleto Genies, base = guarda APROVADA (kb_guarda_APROVADA q0) -> reação -> guarda.
# Referência GTA IV (referencia/gta4_anim/luta.json), 30 fps = fps do projeto (quadro nosso = quadro GTA). NÃO copia curvas:
# nossas chaves com o mesmo tempo, as mesmas fases e as poses-chave medidas na ficha. Deslocamentos da raiz escalados pelo
# tamanho do corpo (quadril do Genies 0,745 m / pelve do GTA ~0,92 m = 0,81).
#  REACAO = "cabeca": melee_unarmed_base/hit_jab (28 q, 0,9 s): impacto q0-2 (cabeça e tronco recuam), passo do pé da frente
#           q4-12, pico q11, passo do pé de trás q12-19, fim da ação q20 (tronco volta à frente, pelve mais baixa), ajuste do
#           pé da frente q22-25, guarda q27. Raiz: GTA -0,90 m para trás / +0,375 m para a direita -> aqui -0,73 / +0,30.
#  REACAO = "tronco": melee_hits_common/hit_knee (48 q, 1,567 s): impacto q0-14 (curva para frente, mãos na barriga, pelve
#           desce, recua), segura q14-20, ação 2 q20-26 (endireita), recuperação q26-47 até a guarda. Pés: D q1-10, E q10-17,
#           E q23-36, D q35-44. Raiz: GTA -0,21 / +0,41 m -> -0,17 / +0,33.
# LEIS: tornozelo ≤20 cima/≤35 baixo (o hit_jab passa 36° p/ baixo -> aqui o calcanhar é automático, ≤35); biomecânica e
# colisão conferidas em todos os quadros pelo conferidor (gta4_luta/conferir_gta4.py, numa passada).
import bpy, math
from mathutils import Vector, Quaternion
R_ = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/"
g = {"__name__": "kb_base", "JOELHO_FORA": 0.05, "CALC_TRAS": 14.0}
exec(compile(open(R_ + "base_reacao.py", encoding="utf-8").read(), R_ + "base_reacao.py", "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; pose = g["pose"]; spline = g["spline"]; upd = g["upd"]; ss = g["ss"]
O, F, L, U = g["O"], g["F"], g["L"], g["U"]
sc = bpy.context.scene
REACAO = globals().get("REACAO", "cabeca")
# 16/10: APROVADAS pelo Eduardo — o gerador de trabalho NÃO as regenera (fonte congelada em *_APROVADA_fonte.py)
_APROVADAS = {"cabeca": "reacao_ate_tronco_APROVADA_2026-10-16.py", "tronco": "reacao_ate_tronco_APROVADA_2026-10-16.py",
              "esquerda": "reacao_esq_dir_costas_APROVADA_fonte.py", "direita": "reacao_esq_dir_costas_APROVADA_fonte.py",
              "costas": "reacao_esq_dir_costas_APROVADA_fonte.py",
              "bloq_frente": "reacao_bloqueios_APROVADA_fonte.py", "bloq_esq": "reacao_bloqueios_APROVADA_fonte.py",
              "bloq_dir": "reacao_bloqueios_APROVADA_fonte.py", "empurrao_f": "reacao_empurrao_frente_APROVADA_fonte.py",
              "empurrao_b": "reacao_empurrao_costas_APROVADA_fonte.py"}
# 16/10 (ordem do Eduardo, PC travou com vários Blenders): tudo num arquivo só, um Blender só
ARQ_TODAS = "golpes_genies_TODAS_GTA4_2026-10-16.blend"
if not bpy.data.filepath.endswith(ARQ_TODAS):
    raise SystemExit("gerador das reações só roda no " + ARQ_TODAS + " (aberto: " + bpy.data.filepath + ")")
if REACAO in _APROVADAS:
    raise SystemExit("reação %r já APROVADA — não regenerar (fonte congelada: %s)" % (REACAO, _APROVADAS[REACAO]))
G.animation_data.use_nla = False
for _w in bpy.context.window_manager.windows:
    if _w.screen.is_animation_playing:
        _a = [a for a in _w.screen.areas if a.type == 'VIEW_3D'][0]
        with bpy.context.temp_override(window=_w, area=_a): bpy.ops.screen.animation_cancel(restore_frame=False)
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
R0_S1 = Wm("Spine1").to_3x3().normalized()
def fora_de(l): return L if l == "Left" else -L
def suave(knots, t):                      # segmentos com velocidade zero em cada chave (pé plantado não escorrega)
    if t <= knots[0][0]: return knots[0][1] * 1.0
    for (t0, v0), (t1, v1) in zip(knots, knots[1:]):
        if t <= t1: return v0 + (v1 - v0) * ss((t - t0) / (t1 - t0))
    return knots[-1][1] * 1.0
VV = lambda a, b, c: Vector((a, b, c))
GL = VV(0.27, 0.01, 0.06); GR = VV(0.21, 0.01, 0.05); PG = VV(0.05, 0.34, -0.25)     # guarda (rel. ombro): punhos e cotovelo

if REACAO == "cabeca":
    NOME = "reacao_golpe_cabeca"; N = 28
    C = dict(
        hf=[(0, 0.0), (2, -0.045), (6, -0.17), (11, -0.37), (15, -0.55), (20, -0.70), (24, -0.73), (27, -0.73)],   # GTA: 94% do recuo no q20
        hl=[(0, 0.0), (2, -0.02), (6, -0.07), (11, -0.15), (15, -0.22), (20, -0.285), (24, -0.30), (27, -0.30)],
        hz=[(0, 0.0), (2, -0.005), (8, -0.02), (11, -0.025), (19, 0.012), (21, 0.004), (24, 0.0), (27, 0.0)],   # sobe na aterrissagem: perna de trás mais reta (calcanhar ≤ 40°, dedos não entram no chão)
        inc=[(0, 0.0), (2, -33.0), (5, -30.0), (11, -12.0), (14, -5.0), (20, 2.0), (24, 1.0), (27, 0.0)],
        gs=[(0, 0.0), (2, 8.0), (8, 5.0), (14, 0.0), (27, 0.0)],
    )
    CAB = dict(e=[(0, 0.0), (2, 62.0), (4, 55.0), (8, 40.0), (11, 30.0), (14, 20.0), (20, 6.0), (24, 1.0), (27, 0.0)],
               la=[(0, 0.0), (2, 14.0), (6, 10.0), (12, 4.0), (20, 0.0), (27, 0.0)],
               ro=[(0, 0.0), (2, -10.0), (8, -6.0), (16, -2.0), (27, 0.0)])
    PES = {"Left": dict(f=[(0, 0.0), (4, 0.0), (12, -0.69), (22, -0.69), (25, -0.73), (27, -0.73)],
                        l=[(0, 0.0), (4, 0.0), (12, -0.10), (22, -0.10), (25, -0.30), (27, -0.30)],
                        z=[(0, 0.0), (4, 0.0), (8, 0.07), (12, 0.0), (22, 0.0), (23.5, 0.035), (25, 0.0), (27, 0.0)]),
           "Right": dict(f=[(0, 0.0), (12, 0.0), (19, -0.73), (27, -0.73)],
                         l=[(0, 0.0), (12, 0.0), (19, -0.30), (27, -0.30)],
                         z=[(0, 0.0), (12, 0.0), (15.5, 0.07), (19, 0.0), (27, 0.0)])}
    W_B = [(0, 0.0), (2, 1.0), (21, 1.0), (26, 0.0), (27, 0.0)]
    BRACOS = {"Left": dict(rel="ombro", w=W_B,
                           traj=[(0, GL), (2, VV(0.22, 0.10, 0.15)), (6, VV(0.17, 0.22, 0.17)), (11, VV(0.14, 0.30, 0.20)), (14, VV(0.15, 0.28, 0.17)),
                                 (19, VV(0.22, 0.12, 0.09)), (24, VV(0.27, 0.02, 0.06)), (27, GL)],
                           polo=[(0, PG), (6, VV(0.0, 0.45, -0.10)), (14, VV(0.0, 0.45, -0.12)), (22, PG), (27, PG)]),
              "Right": dict(rel="ombro", w=W_B,
                            traj=[(0, GR), (2, VV(0.18, 0.08, 0.13)), (8, VV(0.19, 0.12, 0.04)), (11, VV(0.20, 0.12, 0.0)), (16, VV(0.21, 0.08, 0.03)),
                                  (22, VV(0.21, 0.02, 0.05)), (27, GR)],
                            polo=[(0, PG), (27, PG)])}
elif REACAO == "grogue":
    # PARADO GROGUE CAMBALEANDO, EM LAÇO (DAZED_IDLE só existiu no protótipo do GTA IV; não há clipe no anim.img final).
    # Referência combinada com o coordenador (16/10): reacao_cambalear_APROVADA (guarda caída/mãos fracas na frente, pelve 4,5 cm
    # mais baixa, cabeça pesada) + oscilações do melee_player_unarmed/stun_a (balanço lateral e frente/trás do corpo, giro do tronco).
    # Laço de 60 q (2 s) = mesmo período da guarda aprovada (base), então o q59 emenda no q0. Balanço lateral 1x por laço (4,5 cm),
    # frente/trás 2x (2,5 cm), pelve 3 cm abaixo + 1,2 cm de "afunda" 2x por laço; tronco e cabeça atrasados no balanço (pêndulo);
    # dois passinhos de equilíbrio no pico de cada lado (pé E q10-16 / volta q24-30; pé D q38-44 / volta q52-58).
    NOME = "reacao_grogue_laco"; N = 60
    _T = 2 * math.pi / 60
    def _k(f): return [(t, f(t)) for t in range(61)]
    C = dict(
        hl=_k(lambda t: 0.045 * math.sin(_T * t)),
        hf=_k(lambda t: 0.025 * math.sin(2 * _T * t + 0.8)),
        hz=_k(lambda t: -0.018 - 0.005 * (1 - math.cos(2 * _T * t))),   # v2: pé de trás entrava no chão com -3 cm
        inc=_k(lambda t: 3.0 + 3.5 * math.sin(2 * _T * t + 0.3)),
        lado=_k(lambda t: -8.0 * math.sin(_T * t - 0.6)),            # + = inclina p/ a direita: o tronco cai p/ o lado do balanço, atrasado
        gq=_k(lambda t: 6.0 * math.sin(_T * t + 1.2)),
        gs=_k(lambda t: 10.0 * math.sin(_T * t + 0.9)),
    )
    CAB = dict(e=_k(lambda t: -6.0 + 6.0 * math.sin(2 * _T * t - 0.6)),   # cabeça pesada: cai e levanta 2x por laço
               la=_k(lambda t: -9.0 * math.sin(_T * t - 1.2)),
               ro=_k(lambda t: 5.0 * math.sin(_T * t + 0.4)))
    PES = {"Left": dict(f=[(0, 0.0), (10, 0.0), (16, 0.02), (24, 0.02), (30, 0.0), (59, 0.0)],
                        l=[(0, 0.0), (10, 0.0), (16, 0.05), (24, 0.05), (30, 0.0), (59, 0.0)],
                        zb=[(10, 16, 0.025), (24, 30, 0.02)]),
           "Right": dict(f=[(0, 0.0), (38, 0.0), (44, -0.02), (52, -0.02), (58, 0.0), (59, 0.0)],
                         l=[(0, 0.0), (38, 0.0), (44, -0.05), (52, -0.05), (58, 0.0), (59, 0.0)],
                         zb=[(38, 44, 0.025), (52, 58, 0.02)])}
    DEDO = [(0, 40.0), (60, 40.0)]   # dedos até 40° (lei) com o calcanhar de trás alto
    W_B = [(0, 1.0), (59, 1.0)]
    BRACOS = {"Left": dict(rel="giro", w=W_B,       # guarda caída (cambalear: mãos fracas na frente), balançando com atraso
                           traj=_k(lambda t: VV(0.20 + 0.015 * math.sin(_T * t - 1.0), 0.07, -0.12 + 0.02 * math.sin(2 * _T * t - 1.2))),
                           polo=[(0, VV(0.0, 0.30, -0.30)), (60, VV(0.0, 0.30, -0.30))]),
              "Right": dict(rel="giro", w=W_B, palma_gira=True,
                            traj=_k(lambda t: VV(0.18 + 0.015 * math.sin(_T * t + 2.1), 0.06, -0.14 + 0.02 * math.sin(2 * _T * t - 0.9))),
                            polo=[(0, VV(0.0, 0.30, -0.30)), (60, VV(0.0, 0.30, -0.30))])}
elif REACAO == "empurrao_r":
    # melee_hits_common/shoved_r (25 q, 0,8 s): EMPURRÃO PELA DIREITA. GTA: corpo vai 0,61 m p/ a ESQUERDA e 0,17 m p/ frente, girando
    # 88° p/ a direita (ombro direito vai p/ trás) e termina girado 73°; pé E abre p/ a esquerda (pousa q5) e anda de novo (q11-18), pé D
    # cruza por trás (no ar até q9); pelve desce 12 cm (q15); queixo desce no impacto (q3) e a cabeça inclina 27° p/ a direita, depois
    # vai p/ trás (q9-12). Aqui x0,81: 0,50 m p/ a esquerda, 0,14 m p/ frente, em 4 passos laterais (o nosso termina na guarda de
    # frente: giro até 40° nos ombros/28° no quadril e volta a 0 no q20); pelve desce 3 cm (calcanhar).
    NOME = "reacao_empurrao_direita"; N = 25
    C = dict(
        hf=[(0, 0.0), (3, 0.03), (6, 0.06), (9, 0.06), (12, 0.05), (15, 0.07), (18, 0.11), (21, 0.13), (24, 0.14)],
        hl=[(0, 0.0), (3, 0.10), (6, 0.19), (9, 0.25), (12, 0.31), (15, 0.36), (18, 0.41), (21, 0.47), (23, 0.495), (24, 0.50)],
        hz=[(0, 0.0), (3, -0.01), (6, -0.018), (12, -0.026), (15, -0.03), (19, -0.02), (24, 0.0)],
        inc=[(0, 0.0), (3, -3.0), (6, -4.0), (12, -1.0), (18, 2.0), (24, 0.0)],
        lado=[(0, 0.0), (3, -4.0), (6, -6.0), (12, -5.0), (18, -3.0), (24, 0.0)],
        gq=[(0, 0.0), (2, -10.0), (4, -20.0), (7, -28.0), (10, -24.0), (14, -14.0), (18, -5.0), (21, 0.0), (24, 0.0)],
        gs=[(0, 0.0), (2, -16.0), (4, -30.0), (7, -40.0), (10, -34.0), (14, -20.0), (18, -7.0), (21, 0.0), (24, 0.0)],
    )
    CAB = dict(e=[(0, 0.0), (2, -10.0), (3, -14.0), (6, 2.0), (9, 14.0), (12, 14.0), (16, 6.0), (20, 0.0), (24, 0.0)],
               la=[(0, 0.0), (3, 18.0), (6, 17.0), (9, 11.0), (12, 7.0), (16, 3.0), (20, 0.0), (24, 0.0)],
               ro=[(0, 0.0), (24, 0.0)])
    PES = {"Left": dict(f=[(0, 0.0), (5, 0.10), (11, 0.10), (18, 0.14), (24, 0.14)],
                        l=[(0, 0.0), (5, 0.26), (11, 0.26), (18, 0.50), (24, 0.50)],
                        y=[(0, 0.0), (5, -15.0), (11, -15.0), (18, 0.0), (24, 0.0)],
                        zb=[(0, 5, 0.05), (11, 18, 0.05)]),
           "Right": dict(f=[(0, 0.0), (5, 0.0), (11, 0.08), (18, 0.08), (23, 0.14), (24, 0.14)],
                         l=[(0, 0.0), (5, 0.0), (11, 0.30), (18, 0.30), (23, 0.50), (24, 0.50)],
                         y=[(0, 0.0), (5, 0.0), (11, -18.0), (18, -18.0), (23, 0.0), (24, 0.0)],
                         zb=[(5, 11, 0.05), (18, 23, 0.04)])}
    DEDO = [(0, 35.0), (3, 40.0), (20, 40.0), (23, 35.0), (24, 35.0)]
    W_B = [(0, 0.0), (1, 1.0), (19, 1.0), (23, 0.0), (24, 0.0)]
    BRACOS = {"Left": dict(rel="giro", w=W_B,       # braços abrem p/ equilibrar e voltam à guarda
                           traj=[(0, GL), (4, VV(0.19, 0.18, -0.05)), (10, VV(0.17, 0.21, -0.10)), (17, VV(0.21, 0.13, -0.04)), (22, GL), (24, GL)],
                           polo=[(0, PG), (5, VV(0.05, 0.32, -0.30)), (16, VV(0.05, 0.32, -0.30)), (22, PG), (24, PG)]),
              "Right": dict(rel="giro", w=W_B, palma_gira=True,
                            traj=[(0, GR), (4, VV(0.17, 0.16, -0.06)), (10, VV(0.16, 0.19, -0.10)), (17, VV(0.19, 0.11, -0.03)), (22, GR), (24, GR)],
                            polo=[(0, PG), (5, VV(0.05, 0.32, -0.30)), (16, VV(0.05, 0.32, -0.30)), (22, PG), (24, PG)])}
elif REACAO == "empurrao_l":
    # melee_hits_common/shoved_l (25 q, 0,8 s): EMPURRÃO PELA ESQUERDA. GTA: corpo vai 0,55 m p/ a DIREITA e 0,29 m p/ frente; pé D
    # abre p/ a direita (pousa q4), pé E cruza p/ a direita (pousa q16), pé D ajusta (q16-24); tronco inclina 20° p/ a ESQUERDA (q12-15)
    # e 14° p/ frente; giro de 30° p/ a direita no q3 que volta a 0 no q12; pelve desce; cabeça vai p/ trás (pescoço +31° de extensão,
    # q12). Aqui x0,81: 0,44 m p/ a direita, 0,24 m p/ frente; pelve desce 3,2 cm; pé D ajusta até q22 p/ terminar na guarda.
    NOME = "reacao_empurrao_esquerda"; N = 25
    C = dict(
        hf=[(0, 0.0), (3, 0.06), (6, 0.10), (9, 0.11), (12, 0.115), (15, 0.145), (18, 0.195), (21, 0.225), (24, 0.24)],
        hl=[(0, 0.0), (3, -0.11), (6, -0.18), (9, -0.24), (12, -0.29), (15, -0.32), (18, -0.35), (21, -0.40), (23, -0.435), (24, -0.44)],
        hz=[(0, 0.0), (3, -0.008), (6, -0.015), (12, -0.022), (15, -0.024), (19, -0.015), (24, 0.0)],
        inc=[(0, 0.0), (3, 6.0), (9, 11.0), (13, 12.0), (18, 9.0), (22, 3.0), (24, 0.0)],
        lado=[(0, 0.0), (3, -6.0), (6, -11.0), (9, -14.0), (13, -16.0), (18, -12.0), (21, -6.0), (24, 0.0)],
        gq=[(0, 0.0), (3, -12.0), (6, -9.0), (9, -4.0), (12, 0.0), (24, 0.0)],
        gs=[(0, 0.0), (2, -16.0), (4, -24.0), (7, -16.0), (10, -7.0), (13, 0.0), (24, 0.0)],
    )
    # pescoço: a base já estende 0,75 x inc; e = extensão do GTA menos essa parte (empurrão de costas: malha do pescoço)
    CAB = dict(e=[(0, 0.0), (3, 3.0), (9, 8.0), (12, 9.0), (15, 6.0), (20, 3.0), (24, 0.0)],
               la=[(0, 0.0), (3, 6.0), (9, -5.0), (13, -4.0), (19, -2.0), (24, 0.0)],
               ro=[(0, 0.0), (24, 0.0)])
    PES = {"Left": dict(f=[(0, 0.0), (5, 0.0), (16, 0.24), (24, 0.24)],
                        l=[(0, 0.0), (5, 0.0), (16, -0.44), (24, -0.44)],
                        zb=[(5, 16, 0.06)]),
           "Right": dict(f=[(0, 0.0), (4, 0.16), (16, 0.16), (22, 0.24), (24, 0.24)],
                         l=[(0, 0.0), (4, -0.34), (16, -0.34), (22, -0.44), (24, -0.44)],
                         zb=[(0, 4, 0.05), (16, 22, 0.04)], pb=[(16, 22, 12.0)])}   # ponta desce no balanço (tornozelo D -20,8° sem isso)
    DEDO = [(0, 35.0), (3, 40.0), (20, 40.0), (23, 35.0), (24, 35.0)]
    W_B = [(0, 0.0), (1, 1.0), (19, 1.0), (23, 0.0), (24, 0.0)]
    BRACOS = {"Left": dict(rel="giro", w=W_B,       # braços abrem p/ equilibrar e voltam à guarda
                           traj=[(0, GL), (3, VV(0.20, 0.17, -0.04)), (10, VV(0.18, 0.22, -0.10)), (17, VV(0.22, 0.13, -0.04)), (22, GL), (24, GL)],
                           polo=[(0, PG), (5, VV(0.05, 0.32, -0.30)), (16, VV(0.05, 0.32, -0.30)), (22, PG), (24, PG)]),
              "Right": dict(rel="giro", w=W_B, palma_gira=True,
                            traj=[(0, GR), (3, VV(0.18, 0.15, -0.05)), (10, VV(0.17, 0.20, -0.10)), (17, VV(0.20, 0.11, -0.03)), (22, GR), (24, GR)],
                            polo=[(0, PG), (5, VV(0.05, 0.32, -0.30)), (16, VV(0.05, 0.32, -0.30)), (22, PG), (24, PG)])}
elif REACAO == "empurrao_b":
    # melee_hits_common/shoved_b (27 q, 0,87 s): EMPURRÃO PELAS COSTAS. GTA: tronco jogado p/ frente (incF +23°, coluna flexiona 45° e
    # inclina 38° p/ a esquerda no q3), pelve desce 7 cm (q6) e avança 0,58 m em 3 passos (E q1-6, D q4-13, E q14-21); a cabeça
    # fica p/ trás (q3) e depois o queixo desce (q9); giro de 20° p/ a direita até o fim. Aqui x0,81: avança 0,47 m, 0,085 m p/ a
    # esquerda; coluna lateral -16° (lei ±30° com a guarda em +9°); pé D sai no q6 (no GTA os dois pés ficam no ar q4-6) e o giro
    # volta a 0 no fim (termina na guarda).
    NOME = "reacao_empurrao_costas"; N = 27
    C = dict(
        hf=[(0, 0.0), (3, 0.085), (6, 0.18), (9, 0.29), (12, 0.34), (15, 0.38), (18, 0.42), (21, 0.452), (24, 0.466), (26, 0.47)],
        hl=[(0, 0.0), (3, 0.025), (6, 0.04), (12, 0.045), (18, 0.07), (24, 0.085), (26, 0.085)],
        hz=[(0, 0.0), (3, -0.004), (6, -0.007), (9, -0.014), (13, -0.014), (20, -0.008), (26, 0.0)],
        inc=[(0, 0.0), (2, 12.0), (3, 15.0), (5, 8.0), (7, 2.0), (10, -3.0), (16, -1.0), (26, 0.0)],
        lado=[(0, 0.0), (2, -11.0), (3, -15.0), (6, -10.0), (9, -3.0), (14, 0.0), (26, 0.0)],
        gq=[(0, 0.0), (6, -3.0), (15, -6.0), (21, -4.0), (26, 0.0)],
        gs=[(0, 0.0), (6, -6.0), (15, -12.0), (21, -8.0), (26, 0.0)],
    )
    CAB = dict(e=[(0, 0.0), (2, -7.0), (3, -9.0), (5, -8.0), (7, -10.0), (9, -14.0), (12, -6.0), (15, 3.0), (18, 2.0), (23, 0.0), (26, 0.0)],   # v4: a base já estende o pescoço 0,75 x inc; aqui compensa (malha do pescoço)
               la=[(0, 0.0), (3, 4.0), (9, -2.0), (13, 4.0), (19, 2.0), (26, 0.0)],
               ro=[(0, 0.0), (26, 0.0)])
    PES = {"Left": dict(f=[(0, 0.0), (1, 0.0), (6, 0.28), (14, 0.28), (21, 0.47), (26, 0.47)],
                        l=[(0, 0.0), (1, 0.0), (6, 0.04), (14, 0.04), (21, 0.085), (26, 0.085)],
                        zb=[(1, 6, 0.06), (14, 21, 0.03)]),
           "Right": dict(f=[(0, 0.0), (6, 0.0), (13, 0.47), (26, 0.47)],
                         l=[(0, 0.0), (6, 0.0), (13, 0.085), (26, 0.085)],
                         zb=[(3, 7, 0.006), (6, 13, 0.06)], pb=[(6, 13, 16.0)])}   # (3,7): rola o pé na saída (dedo D -1,7 mm sem isso)   # ponta do pé desce no balanço (tornozelo D -24° sem isso)
    DEDO = [(0, 35.0), (3, 40.0), (20, 40.0), (24, 35.0), (26, 35.0)]
    W_B = [(0, 0.0), (1, 1.0), (21, 1.0), (25, 0.0), (26, 0.0)]
    BRACOS = {"Left": dict(rel="giro", w=W_B,       # braços vão p/ frente com o tranco e voltam à guarda
                           traj=[(0, GL), (3, VV(0.30, 0.10, -0.06)), (8, VV(0.26, 0.13, -0.09)), (16, VV(0.26, 0.06, 0.0)), (22, GL), (26, GL)],
                           polo=[(0, PG), (26, PG)]),
              "Right": dict(rel="giro", w=W_B, palma_gira=True,
                            traj=[(0, GR), (3, VV(0.27, 0.09, -0.07)), (8, VV(0.24, 0.12, -0.10)), (16, VV(0.22, 0.05, 0.0)), (22, GR), (26, GR)],
                            polo=[(0, PG), (26, PG)])}
elif REACAO == "empurrao_f":
    # melee_hits_common/shoved_f (60 q, 1,97 s): EMPURRÃO DE FRENTE. GTA: quadril vai à frente e o tronco tomba p/ trás (incF -35°,
    # q9) com a cabeça chicoteando p/ trás (pescoço -44°, q9); depois recua cambaleando em 5 passos (E q12-19, D q18-25, E q24-32,
    # D q30-41, E ajusta q43-49) com o tronco já curvado p/ frente (+20°, q30-36); pelve desce 9 cm (q21); raiz total -1,37 m p/
    # trás e 0,49 m p/ a direita. Escalado x0,81 daria -1,12 m, mas o passo do Genies passa de ~0,55 m (v1: tornozelo 44°,
    # tremor no passo de 0,77 m) -> aqui -1,00 / 0,36 m; tronco p/ trás 20°, pelve desce 3 cm (calcanhar).
    NOME = "reacao_empurrao_frente"; N = 60
    C = dict(
        hf=[(0, 0.0), (3, 0.025), (6, 0.04), (9, 0.015), (12, -0.05), (15, -0.15), (18, -0.25), (21, -0.36), (24, -0.46), (27, -0.58),
            (30, -0.69), (33, -0.79), (36, -0.87), (39, -0.92), (42, -0.96), (45, -0.985), (50, -1.0), (59, -1.0)],
        hl=[(0, 0.0), (9, -0.013), (12, -0.05), (15, -0.085), (18, -0.10), (21, -0.12), (24, -0.15), (27, -0.19), (30, -0.22), (33, -0.26),
            (36, -0.30), (39, -0.33), (42, -0.35), (45, -0.36), (59, -0.36)],
        hz=[(0, 0.0), (6, -0.012), (12, -0.02), (21, -0.028), (27, -0.024), (33, -0.02), (42, -0.014), (50, -0.005), (57, 0.0), (59, 0.0)],
        inc=[(0, 0.0), (3, -8.0), (6, -16.0), (9, -20.0), (12, -17.0), (15, -12.0), (18, -5.0), (21, 2.0), (24, 7.0), (27, 11.0), (30, 13.0),
             (33, 13.0), (36, 11.0), (39, 7.0), (42, 2.0), (46, -2.0), (52, -1.0), (59, 0.0)],
        lado=[(0, 0.0), (9, 5.0), (15, 6.0), (21, 4.0), (30, 0.0), (42, 4.0), (50, 2.0), (59, 0.0)],
        gq=[(0, 0.0), (6, 10.0), (12, 7.0), (18, -4.0), (21, -9.0), (27, -7.0), (33, -7.0), (39, -2.0), (45, 2.0), (51, 0.0), (59, 0.0)],
        gs=[(0, 0.0), (6, 16.0), (12, 10.0), (21, -12.0), (30, -9.0), (39, -3.0), (47, 2.0), (52, 0.0), (59, 0.0)],
    )
    CAB = dict(e=[(0, 0.0), (3, 12.0), (6, 26.0), (9, 30.0), (12, 18.0), (15, 2.0), (18, 6.0), (21, 12.0), (27, 5.0), (33, 3.0), (40, 0.0), (59, 0.0)],
               la=[(0, 0.0), (12, 4.0), (21, 8.0), (27, 6.0), (36, 2.0), (45, 0.0), (59, 0.0)],
               ro=[(0, 0.0), (6, -6.0), (21, 6.0), (33, 3.0), (45, 0.0), (59, 0.0)])
    PES = {"Left": dict(f=[(0, 0.0), (12, 0.0), (19, -0.30), (22, -0.30), (31, -0.88), (43, -0.88), (48, -1.0), (59, -1.0)],
                        l=[(0, 0.0), (12, 0.0), (19, -0.12), (22, -0.12), (31, -0.32), (43, -0.32), (48, -0.36), (59, -0.36)],
                        zb=[(12, 19, 0.06), (22, 31, 0.06), (43, 48, 0.025)]),
           "Right": dict(f=[(0, 0.0), (19, 0.0), (26, -0.45), (32, -0.45), (42, -1.0), (59, -1.0)],
                         l=[(0, 0.0), (19, 0.0), (26, -0.20), (32, -0.20), (42, -0.36), (59, -0.36)],
                         zb=[(19, 26, 0.06), (32, 42, 0.055)])}
    DEDO = [(0, 35.0), (6, 40.0), (50, 40.0), (56, 35.0), (59, 35.0)]
    W_B = [(0, 0.0), (3, 1.0), (48, 1.0), (55, 0.0), (59, 0.0)]
    # v2: braços abrem p/ FRENTE e p/ baixo (v1 abria p/ o lado e o ombro D ia a -80° de flexão: braço p/ trás)
    BRACOS = {"Left": dict(rel="giro", w=W_B,
                           traj=[(0, GL), (6, VV(0.24, 0.10, 0.0)), (14, VV(0.22, 0.17, -0.10)), (30, VV(0.22, 0.17, -0.12)), (42, VV(0.23, 0.12, -0.04)), (52, GL), (59, GL)],
                           polo=[(0, PG), (10, VV(0.05, 0.32, -0.30)), (40, VV(0.05, 0.32, -0.30)), (52, PG), (59, PG)]),
              "Right": dict(rel="giro", w=W_B, palma_gira=True,
                            traj=[(0, GR), (6, VV(0.22, 0.08, -0.01)), (14, VV(0.21, 0.16, -0.10)), (30, VV(0.21, 0.16, -0.12)), (42, VV(0.22, 0.11, -0.04)), (52, GR), (59, GR)],
                            polo=[(0, PG), (10, VV(0.05, 0.32, -0.30)), (40, VV(0.05, 0.32, -0.30)), (52, PG), (59, PG)])}
elif REACAO == "esquiva_tras":
    # melee_counters/dodge_back (31 q, 1,0 s): ESQUIVA PARA TRÁS. GTA: pés plantados o tempo todo; q0-5 o tronco recua (inclinação
    # 6,7° -> -39°, 46° p/ trás), pelve desce 6 cm e gira -17,5°; o peso vai p/ a perna de trás (joelho 28° -> 66°); segura q5-24;
    # volta q24-30 (giro +20°). Queixo encolhido (pescoço +24° de flexão). Aqui x0,81: pelve desce 5 cm, recua 2 cm.
    NOME = "esquiva_tras"; N = 31
    C = dict(
        hf=[(0, 0.0), (2, -0.01), (5, -0.022), (24, -0.022), (27, -0.01), (30, 0.0)],
        hl=[(0, 0.0), (30, 0.0)],
        hz=[(0, 0.0), (2, -0.02), (5, -0.035), (24, -0.035), (27, -0.018), (30, 0.0)],
        inc=[(0, 0.0), (2, -16.0), (5, -38.0), (14, -36.0), (24, -38.0), (27, -18.0), (30, 0.0)],
        lado=[(0, 0.0), (30, 0.0)],
        gq=[(0, 0.0), (5, -6.0), (24, -6.0), (30, 0.0)],
        gs=[(0, 0.0), (3, -10.0), (5, -14.0), (24, -14.0), (27, -6.0), (30, 0.0)],
    )
    CAB = dict(e=[(0, 0.0), (3, -10.0), (5, -16.0), (24, -16.0), (27, -8.0), (30, 0.0)],
               la=[(0, 0.0), (30, 0.0)], ro=[(0, 0.0), (5, -8.0), (24, -8.0), (30, 0.0)])
    PES = {"Left": dict(f=[(0, 0.0), (30, 0.0)], l=[(0, 0.0), (30, 0.0)], zb=[]),
           "Right": dict(f=[(0, 0.0), (30, 0.0)], l=[(0, 0.0), (30, 0.0)], zb=[])}
    DEDO = [(0, 35.0), (3, 40.0), (26, 40.0), (30, 35.0)]       # calcanhar de trás sobe: dedos dobram até 40° (lei) p/ a ponta não entrar no chão
    BRACOS = {}
elif REACAO in ("esquiva_esq", "esquiva_dir"):
    # melee_counters/dodge_l e dodge_r (31 q, 1,0 s): ESQUIVA DE LADO (abaixa e sai da linha do golpe). Ação q0-6, segura q6-24,
    # volta q24-30. dodge_l: pelve 0,30 m p/ a ESQUERDA, 0,23 p/ trás, desce 21 cm; tronco 6° -> 48° p/ frente; pé E sai primeiro
    # (pousa q4), pé D acompanha (q2-7); volta: pé D q24-28, pé E q26-30. dodge_r: 0,45 m p/ a DIREITA, 0,18 p/ trás, desce 19 cm,
    # tronco 53° p/ frente; pé D primeiro (q4), pé E q2-7; volta E q24-29, D q26-30. Aqui x0,81.
    # LEI acima do GTA: o GTA dobra a coluna 49° de lado e torce 55° no dodge_l — aqui ≤ 30° de lado e ≤ 45° de torção.
    E_ = REACAO == "esquiva_esq"
    NOME = "esquiva_esquerda" if E_ else "esquiva_direita"; N = 31
    dl, db, dz = (0.24, -0.19, -0.12) if E_ else (-0.37, -0.15, -0.11)   # (agachar 17/15 cm deixava o pé de trás c/ tornozelo -31° e a ponta no chão)
    def _seg(v): return [(0, 0.0), (3, v * 0.55), (6, v), (24, v), (27, v * 0.45), (30, 0.0)]
    C = dict(hf=_seg(db), hl=_seg(dl), hz=_seg(dz),
             inc=[(0, 0.0), (3, 14.0), (6, 24.0), (15, 22.0), (24, 24.0), (27, 11.0), (30, 0.0)],
             lado=_seg(-14.0 if E_ else 6.0),
             gq=_seg(7.0 if E_ else -10.0),
             gs=_seg(-22.0 if E_ else -12.0))
    CAB = dict(e=_seg(-10.0), la=_seg(6.0 if E_ else -4.0), ro=_seg(10.0 if E_ else -12.0))   # (e=14 amassava a nuca: a base já estende 0,75 x inc)
    _1, _2 = ("Left", "Right") if E_ else ("Right", "Left")      # _1 sai primeiro (pousa q4); _2 acompanha (q2-7)
    _v1, _v2 = (26, 30), (24, 28)                                  # volta: _2 primeiro, depois _1
    if not E_: _v1, _v2 = (26, 30), (24, 29)
    _fd = lambda l: 0.08 if l == "Right" else 0.0                  # pé de trás (D) fica 8 cm mais perto durante a esquiva
    PES = {_1: dict(f=[(0, 0.0), (4, db + _fd(_1)), (_v1[0], db + _fd(_1)), (_v1[1], 0.0)], l=[(0, 0.0), (4, dl), (_v1[0], dl), (_v1[1], 0.0)],
                    zb=[(0, 4, 0.05), (_v1[0], _v1[1], 0.05)]),
           _2: dict(f=[(0, 0.0), (2, 0.0), (7, db + _fd(_2)), (_v2[0], db + _fd(_2)), (_v2[1], 0.0)], l=[(0, 0.0), (2, 0.0), (7, dl), (_v2[0], dl), (_v2[1], 0.0)],
                    zb=[(2, 7, 0.05), (_v2[0], _v2[1], 0.05)])}
    DEDO = [(0, 35.0), (3, 40.0), (26, 40.0), (30, 35.0)]
    # punhos 5-6 cm mais à frente e p/ fora durante a esquiva: com o tronco inclinado o rosto avançava até o punho (19 mm dentro)
    def _segv(a, d): return [(0, a), (3, a + d * 0.6), (6, a + d), (24, a + d), (27, a + d * 0.4), (30, a)]
    _WE = [(0, 0.0), (1, 1.0), (29, 1.0), (30, 0.0)]
    BRACOS = {"Left": dict(rel="giro", w=_WE, traj=_segv(GL, VV(0.05, 0.05, 0.0)), polo=[(0, PG), (30, PG)]),
              "Right": dict(rel="giro", w=_WE, traj=_segv(GR, VV(0.06, 0.06, -0.02)), polo=[(0, PG), (30, PG)])}
elif REACAO == "esquiva_longa":
    # ESQUIVA LONGA (LUT-12): a esquiva p/ trás do GTA (dodge_back: tronco recua 46° em q0-5, pelve desce, queixo encolhido) com um
    # passo de recuo: pé de trás (D) recua 0,30 m em q2-7, o da frente (E) acompanha em q6-11; segura até q20; tronco volta q20-26.
    # Termina na guarda 0,30 m mais atrás (sai do alcance). 27 q.
    NOME = "esquiva_longa"; N = 27
    C = dict(
        hf=[(0, 0.0), (3, -0.06), (6, -0.17), (9, -0.27), (11, -0.30), (26, -0.30)],
        hl=[(0, 0.0), (26, 0.0)],
        hz=[(0, 0.0), (3, -0.02), (6, -0.035), (20, -0.035), (24, -0.015), (26, 0.0)],
        inc=[(0, 0.0), (2, -16.0), (5, -36.0), (12, -34.0), (20, -34.0), (24, -12.0), (26, 0.0)],
        lado=[(0, 0.0), (26, 0.0)],
        gq=[(0, 0.0), (5, -6.0), (20, -6.0), (26, 0.0)],
        gs=[(0, 0.0), (3, -10.0), (5, -14.0), (20, -14.0), (24, -6.0), (26, 0.0)],
    )
    CAB = dict(e=[(0, 0.0), (3, -10.0), (5, -16.0), (20, -16.0), (24, -6.0), (26, 0.0)],
               la=[(0, 0.0), (26, 0.0)], ro=[(0, 0.0), (5, -8.0), (20, -8.0), (26, 0.0)])
    PES = {"Right": dict(f=[(0, 0.0), (2, 0.0), (7, -0.30), (26, -0.30)], l=[(0, 0.0), (26, 0.0)], zb=[(2, 7, 0.05)]),
           "Left": dict(f=[(0, 0.0), (6, 0.0), (11, -0.30), (26, -0.30)], l=[(0, 0.0), (26, 0.0)], zb=[(6, 11, 0.05)])}
    DEDO = [(0, 35.0), (3, 40.0), (22, 40.0), (26, 35.0)]
    BRACOS = {}
elif REACAO in ("strafe_esq", "strafe_dir", "guarda_tras"):
    # ANDAR EM GUARDA (LUT-03), laço de 17 q (0,533 s = move_melee/walk_strafe_l, _r, _b). Cada ciclo anda 0,40 m e termina na
    # MESMA guarda deslocada (emenda do laço = deslocamento da raiz). Passo de lutador: primeiro o pé do lado p/ onde vai, depois
    # o outro (q2-8 e q9-15), pés nunca cruzam; corpo quica 1,5 cm a cada passo. (O GTA anda 0,80 m/ciclo e o pé cruza por trás;
    # o walk_strafe_b anda na diagonal — aqui reto p/ trás, o pé de trás recua primeiro como no GTA.)
    NOME = {"strafe_esq": "guarda_strafe_esquerda", "strafe_dir": "guarda_strafe_direita", "guarda_tras": "guarda_andar_tras"}[REACAO]
    N = 17; D_ = 0.40
    if REACAO == "guarda_tras": D_ = 0.28; df, dl_, _1, _2 = -D_, 0.0, "Right", "Left"   # p/ trás: base abre na linha do passo (0,40 abria 0,78 m)
    elif REACAO == "strafe_esq": df, dl_, _1, _2 = 0.0, D_, "Left", "Right"
    else: df, dl_, _1, _2 = 0.0, -D_, "Right", "Left"
    def _rampa(v):
        if REACAO == "guarda_tras": return [(0, 0.0), (2, 0.0), (5, v * 0.35), (8, v * 0.6), (9, v * 0.62), (12, v * 0.82), (15, v), (16, v)]
        return [(0, 0.0), (2, 0.0), (5, v * 0.25), (8, v * 0.5), (9, v * 0.5), (12, v * 0.75), (15, v), (16, v)]
    C = dict(hf=[(t, x) for t, x in _rampa(df)], hl=[(t, x) for t, x in _rampa(dl_)],
             hz=[(0, 0.0), (3, -0.015), (5, -0.008), (8, 0.0), (10, -0.015), (12, -0.008), (15, 0.0), (16, 0.0)],
             inc=[(0, 0.0), (16, 0.0)], lado=[(0, 0.0), (4, 2.0 if dl_ > 0 else -2.0 if dl_ < 0 else 0.0), (8, 0.0), (11, -1.0 if dl_ > 0 else 1.0 if dl_ < 0 else 0.0), (16, 0.0)],
             gq=[(0, 0.0), (16, 0.0)], gs=[(0, 0.0), (5, 3.0), (12, -3.0), (16, 0.0)])
    CAB = dict(e=[(0, 0.0), (16, 0.0)], la=[(0, 0.0), (16, 0.0)], ro=[(0, 0.0), (16, 0.0)])
    _a2, _b2 = (7, 14) if REACAO == "guarda_tras" else (9, 15)      # p/ trás: o pé da frente sai antes (GTA sai no q8), senão estica demais
    PES = {_1: dict(f=[(0, 0.0), (2, 0.0), (8, df), (16, df)], l=[(0, 0.0), (2, 0.0), (8, dl_), (16, dl_)], zb=[(2, 8, 0.045)]),
           _2: dict(f=[(0, 0.0), (_a2, 0.0), (_b2, df), (16, df)], l=[(0, 0.0), (_a2, 0.0), (_b2, dl_), (16, dl_)], zb=[(_a2, _b2, 0.045)])}
    BRACOS = {}
elif REACAO == "passo_lado_ia":
    # PASSO DE LADO DA IA (Move_Away, LUT-17): o morador em guarda sai da linha com um passo diagonal p/ trás e p/ a direita (pé D
    # primeiro q2-8, E acompanha q8-14), sem perder a guarda; tempo do passo = move_melee/walk_strafe (17 q). 20 q.
    NOME = "passo_lado_ia"; N = 20
    df, dl_ = -0.15, -0.32
    def _r(v): return [(0, 0.0), (2, 0.0), (5, v * 0.3), (8, v * 0.6), (11, v * 0.82), (14, v), (19, v)]
    C = dict(hf=_r(df), hl=_r(dl_), hz=[(0, 0.0), (4, -0.018), (8, -0.006), (11, -0.016), (14, -0.004), (19, 0.0)],
             inc=[(0, 0.0), (5, -3.0), (12, -1.0), (19, 0.0)], lado=[(0, 0.0), (5, 4.0), (12, -2.0), (19, 0.0)],
             gq=[(0, 0.0), (19, 0.0)], gs=[(0, 0.0), (5, -6.0), (12, 2.0), (19, 0.0)])
    CAB = dict(e=[(0, 0.0), (19, 0.0)], la=[(0, 0.0), (6, -4.0), (14, 2.0), (19, 0.0)], ro=[(0, 0.0), (6, 6.0), (14, 3.0), (19, 0.0)])
    PES = {"Right": dict(f=[(0, 0.0), (2, 0.0), (8, df), (19, df)], l=[(0, 0.0), (2, 0.0), (8, dl_), (19, dl_)], zb=[(2, 8, 0.05)]),
           "Left": dict(f=[(0, 0.0), (8, 0.0), (14, df), (19, df)], l=[(0, 0.0), (8, 0.0), (14, dl_), (19, dl_)], zb=[(8, 14, 0.05)])}
    BRACOS = {}
elif REACAO == "provocacao":
    # PROVOCAÇÃO (LUT-17, melee_player_unarmed/taunt_03, 120 q = 4,0 s) com CORPO VIVO (lei dos gestos: troca de peso, tronco, cabeça;
    # braço sozinho é reprovado). Fases do GTA: q0-8 prepara | q8-22 ação 1: abre os braços ("vem!"), peito p/ fora, queixo sobe |
    # q48-60 ação 2: inclina p/ o adversário com o braço chamando | q66-76 ação 3: bate a mão no peito e balança a cabeça | volta à
    # guarda quicando (q76-119). O peso troca de pé o tempo todo; o pé E dá meio passo à frente na ação 2.
    NOME = "provocacao"; N = 120
    import math as _m
    def _onda(a, per, fase=0.0, ini=0, fim=119, rampa=10):
        out = []
        for t in range(0, 120, 2):
            w = min(1.0, max(0.0, (t - ini) / rampa)) * min(1.0, max(0.0, (fim - t) / rampa))
            out.append((t, a * w * _m.sin(2 * _m.pi * t / per + fase)))
        out.append((119, 0.0)); return out
    C = dict(hf=[(0, 0.0), (8, -0.03), (22, -0.04), (40, -0.01), (48, 0.03), (56, 0.08), (62, 0.07), (70, 0.03), (80, 0.0), (119, 0.0)],
             hl=_onda(0.025, 40.0), hz=_onda(0.010, 15.0, 0.0, 0, 119, 8),
             inc=[(0, 0.0), (8, -4.0), (16, -12.0), (22, -10.0), (34, -2.0), (48, 6.0), (54, 14.0), (60, 12.0), (68, 4.0), (72, 6.0), (80, 0.0), (119, 0.0)],
             lado=_onda(4.0, 40.0, 0.6),
             gq=[(0, 0.0), (10, 6.0), (22, 4.0), (40, 0.0), (52, -8.0), (62, -6.0), (72, 0.0), (119, 0.0)],
             gs=[(0, 0.0), (10, 14.0), (18, 18.0), (26, 8.0), (40, 0.0), (52, -14.0), (60, -12.0), (68, 4.0), (74, 8.0), (82, 0.0), (119, 0.0)])
    CAB = dict(e=[(0, 0.0), (8, 4.0), (16, 14.0), (24, 10.0), (36, 0.0), (52, -4.0), (58, 4.0), (66, 0.0), (70, 6.0), (73, -4.0), (76, 5.0), (80, 0.0), (119, 0.0)],
               la=[(0, 0.0), (14, 8.0), (24, 6.0), (36, 0.0), (54, -6.0), (64, 0.0), (90, 4.0), (104, -3.0), (119, 0.0)],
               ro=[(0, 0.0), (12, -6.0), (24, -4.0), (40, 0.0), (55, 6.0), (66, 0.0), (88, -10.0), (100, 8.0), (112, 0.0), (119, 0.0)])
    PES = {"Left": dict(f=[(0, 0.0), (44, 0.0), (50, 0.10), (80, 0.10), (86, 0.0), (119, 0.0)], l=[(0, 0.0), (119, 0.0)], zb=[(44, 50, 0.04), (80, 86, 0.04)]),
           "Right": dict(f=[(0, 0.0), (119, 0.0)], l=[(0, 0.0), (119, 0.0)], zb=[])}
    W_P = [(0, 0.0), (2, 1.0), (117, 1.0), (119, 0.0)]
    DEDO = [(0, 35.0), (44, 35.0), (50, 40.0), (66, 40.0), (72, 35.0), (119, 35.0)]
    BRACOS = {"Left": dict(rel="giro", w=W_P, palma_gira=True, polo=[(0, PG), (10, VV(0.0, 0.30, -0.30)), (24, VV(0.0, 0.30, -0.30)), (38, PG), (66, PG), (72, VV(0.05, 0.40, -0.10)), (80, PG), (119, PG)],
                           traj=[(0, GL), (8, VV(0.24, 0.15, 0.0)), (16, VV(0.26, 0.36, -0.04)), (22, VV(0.24, 0.40, -0.02)), (30, VV(0.24, 0.22, 0.02)), (40, GL),
                                 (66, GL), (70, VV(0.24, -0.04, -0.14)), (72, VV(0.22, -0.05, -0.16)), (76, VV(0.26, 0.0, -0.10)), (82, GL), (119, GL)]),
              "Right": dict(rel="giro", w=W_P, palma_gira=True,
                            polo=[(0, PG), (10, VV(0.0, 0.30, -0.30)), (24, VV(0.0, 0.30, -0.30)), (38, PG), (52, VV(0.05, 0.25, -0.35)), (64, PG), (119, PG)],
                            traj=[(0, GR), (8, VV(0.22, 0.15, 0.0)), (16, VV(0.26, 0.36, -0.04)), (22, VV(0.24, 0.38, -0.02)), (30, VV(0.22, 0.20, 0.02)), (40, GR),
                                  (48, VV(0.30, 0.10, -0.05)), (52, VV(0.38, 0.06, -0.10)), (55, VV(0.26, 0.06, -0.02)), (58, VV(0.38, 0.06, -0.10)), (62, VV(0.28, 0.06, -0.02)), (68, GR), (119, GR)])}
elif REACAO == "recoil":
    # RECOIL DO ATACANTE (LUT-11, melee_unarmed_base/cross_r_recoil 24 q = 0,8 s): o direto de direita bate na guarda do outro e
    # REBATE. q0 = punho esticado no impacto (mesma pose de soco do hit_counter, conferida), q0-5 o punho volta rápido e o tronco
    # recua (rebote), q5-14 recolhe à guarda, o pé de trás que tinha avançado volta (q6-12), q14-23 assenta na guarda.
    # (O kb_direto_APROVADA tem a ponta do pé D 27 mm dentro do chão no impacto — não serve de início.)
    NOME = "recoil"; N = 24
    C = dict(hf=[(0, 0.10), (3, 0.07), (8, 0.01), (14, 0.0), (23, 0.0)], hl=[(0, 0.0), (23, 0.0)],
             hz=[(0, -0.02), (4, -0.03), (10, -0.01), (16, 0.0), (23, 0.0)],
             inc=[(0, 10.0), (2, 4.0), (5, -5.0), (9, -2.0), (14, 0.0), (23, 0.0)],
             lado=[(0, 0.0), (23, 0.0)],
             gq=[(0, -16.0), (4, -7.0), (10, 0.0), (23, 0.0)],
             gs=[(0, -32.0), (2, -22.0), (5, -5.0), (9, 4.0), (14, 0.0), (23, 0.0)])
    CAB = dict(e=[(0, 2.0), (3, -6.0), (6, 3.0), (12, 0.0), (23, 0.0)], la=[(0, 0.0), (4, 3.0), (10, 0.0), (23, 0.0)], ro=[(0, 0.0), (23, 0.0)])
    PES = {"Right": dict(f=[(0, 0.08), (6, 0.08), (12, 0.0), (23, 0.0)], l=[(0, 0.0), (23, 0.0)], zb=[(6, 12, 0.04)]),
           "Left": dict(f=[(0, 0.0), (23, 0.0)], l=[(0, 0.0), (23, 0.0)], zb=[])}
    DEDO = [(0, 40.0), (12, 40.0), (18, 35.0), (23, 35.0)]
    BRACOS = {"Right": dict(rel="giro", w=[(0, 1.0), (22, 1.0), (23, 0.0)], palma_gira=True,
                            traj=[(0, VV(0.48, -0.02, 0.04)), (5, VV(0.28, 0.04, 0.06)), (10, VV(0.22, 0.02, 0.05)), (15, GR), (23, GR)],
                            polo=[(0, VV(0.0, 0.40, -0.20)), (6, VV(0.02, 0.37, -0.22)), (12, PG), (23, PG)]),
              "Left": dict(rel="giro", w=[(0, 1.0), (22, 1.0), (23, 0.0)],
                           traj=[(0, VV(0.25, 0.09, 0.02)), (6, VV(0.25, 0.07, 0.03)), (14, GL), (23, GL)], polo=[(0, PG), (23, PG)])}   # longe do rosto com os ombros girados
elif REACAO == "hit_counter":
    # VÍTIMA DO CONTRA-ATAQUE (LUT-13, melee_counters/hit_counter_right, 56 q = 1,83 s): ele solta o direto (q0-6) e o braço é
    # segurado esticado (q6-26, corpo puxado um pouco p/ frente); q27-35 leva o golpe no corpo: tronco dobra p/ frente e p/ o lado,
    # pelve desce, pés recuam, mãos vão à barriga (q28-40); q41-50 endireita (ação 2); q50-55 volta à guarda (0,12 m atrás).
    NOME = "hit_counter"; N = 56
    C = dict(hf=[(0, 0.0), (6, 0.08), (18, 0.10), (26, 0.11), (29, 0.06), (35, -0.06), (41, -0.10), (50, -0.12), (55, -0.12)],
             hl=[(0, 0.0), (26, 0.0), (35, -0.03), (45, -0.02), (55, 0.0)],
             hz=[(0, 0.0), (6, 0.0), (26, 0.0), (30, -0.01), (35, -0.015), (41, -0.012), (48, -0.005), (55, 0.0)],   # (perna de trás menos dobrada: calcanhar não passa dos 40° dos dedos)
             inc=[(0, 0.0), (6, 10.0), (20, 8.0), (26, 10.0), (29, 20.0), (33, 28.0), (41, 25.0), (47, 12.0), (52, 4.0), (55, 0.0)],
             lado=[(0, 0.0), (26, 0.0), (30, -10.0), (35, -14.0), (41, -10.0), (48, -3.0), (55, 0.0)],
             gq=[(0, 0.0), (6, -18.0), (24, -16.0), (28, -6.0), (35, 6.0), (45, 2.0), (55, 0.0)],
             gs=[(0, 0.0), (5, -32.0), (24, -28.0), (28, -10.0), (35, 8.0), (45, 3.0), (55, 0.0)])
    CAB = dict(e=[(0, 0.0), (6, 2.0), (26, 2.0), (29, -8.0), (35, -12.0), (41, -10.0), (48, -4.0), (55, 0.0)],
               la=[(0, 0.0), (29, 4.0), (35, 8.0), (45, 3.0), (55, 0.0)], ro=[(0, 0.0), (55, 0.0)])
    PES = {"Right": dict(f=[(0, 0.0), (2, 0.0), (6, 0.08), (28, 0.08), (33, -0.10), (55, -0.12)], l=[(0, 0.0), (55, 0.0)], zb=[(2, 6, 0.04), (28, 33, 0.05)],
                         pb=[(27, 32, 14.0)]),                  # ponta desce no balanço p/ trás (sem isso: tornozelo -22° e o calcanhar entra no chão)
           "Left": dict(f=[(0, 0.0), (33, 0.0), (38, -0.10), (55, -0.12)], l=[(0, 0.0), (55, 0.0)], zb=[(33, 38, 0.04)])}
    DEDO = [(0, 35.0), (5, 40.0), (50, 40.0), (55, 35.0)]
    W_H = [(0, 0.0), (1, 1.0), (54, 1.0), (55, 0.0)]
    BRACOS = {"Right": dict(rel="giro", w=W_H, palma_gira=True,
                            traj=[(0, GR), (4, VV(0.40, 0.0, 0.03)), (6, VV(0.48, -0.02, 0.04)), (26, VV(0.48, -0.02, 0.03)), (29, VV(0.32, 0.08, -0.02)),
                                  (33, VV(0.22, 0.06, 0.0)), (41, VV(0.22, 0.04, 0.02)), (48, VV(0.21, 0.02, 0.04)), (55, GR)],
                            polo=[(0, PG), (6, VV(0.0, 0.40, -0.20)), (26, VV(0.0, 0.40, -0.20)), (33, PG), (55, PG)]),
              "Left": dict(rel="barriga", w=[(0, 0.0), (28, 0.0), (32, 1.0), (42, 1.0), (51, 0.0), (55, 0.0)],
                           traj=[(0, VV(0.20, 0.10, -0.07)), (55, VV(0.20, 0.10, -0.07))], polo=[(0, VV(-0.05, 0.32, -0.20)), (55, VV(-0.05, 0.32, -0.20))])}
elif REACAO == "queda_alta":
    # QUEDA DE ALTURA DO JOGADOR (NMHFall / JOG-04): no ar agitando braços e pernas (climb_std/fall_fall, 25 q), 0,3 s antes do chão
    # APARA: pernas descem juntas e se preparam, braços à frente p/ equilíbrio (q24-33); toca o chão (q33) e amortece agachando
    # (fall_land: pelve desce ~22 cm em ~6 q), sobe e volta à guarda (q40-60). No ar o corpo está 0,32 m acima do chão (no jogo a
    # altura real vem da física; aqui só a pose).
    NOME = "queda_alta"; N = 61
    AR = 0.32
    C = dict(hf=[(0, 0.0), (33, 0.0), (38, 0.03), (60, 0.0)], hl=[(0, 0.0), (60, 0.0)],
             hz=[(0, AR), (24, AR), (30, AR * 0.45), (33, 0.0), (36, -0.12), (39, -0.16), (44, -0.13), (52, -0.04), (60, 0.0)],
             inc=[(0, -6.0), (6, 2.0), (12, -8.0), (18, 0.0), (24, 4.0), (30, 10.0), (33, 14.0), (38, 26.0), (44, 20.0), (52, 6.0), (60, 0.0)],
             lado=[(0, 0.0), (5, 6.0), (11, -6.0), (17, 5.0), (23, -2.0), (30, 0.0), (60, 0.0)],
             gq=[(0, 0.0), (60, 0.0)], gs=[(0, 0.0), (4, 10.0), (10, -10.0), (16, 8.0), (22, -4.0), (30, 0.0), (60, 0.0)])
    CAB = dict(e=[(0, 10.0), (8, 4.0), (16, 10.0), (24, 0.0), (30, -12.0), (36, -16.0), (44, -8.0), (52, 0.0), (60, 0.0)],
               la=[(0, 0.0), (6, 6.0), (12, -6.0), (18, 4.0), (26, 0.0), (60, 0.0)], ro=[(0, 0.0), (8, 10.0), (16, -10.0), (24, 0.0), (60, 0.0)])
    PES = {"Left": dict(f=[(0, -0.08), (6, 0.0), (12, -0.12), (18, -0.02), (24, -0.08), (33, -0.08), (50, -0.08), (56, 0.0), (60, 0.0)], l=[(0, 0.0), (60, 0.0)],
                        z=[(0, AR + 0.08), (6, AR + 0.16), (12, AR + 0.06), (18, AR + 0.15), (24, AR + 0.08), (30, AR * 0.45 + 0.03), (33, 0.0), (50, 0.0), (53, 0.03), (56, 0.0), (60, 0.0)],
                        pp=[(0, 20.0), (26, 20.0), (32, 6.0), (33, 0.0), (60, 0.0)]),
           "Right": dict(f=[(0, 0.14), (6, 0.08), (12, 0.20), (18, 0.08), (24, 0.14), (33, 0.14), (52, 0.14), (58, 0.0), (60, 0.0)], l=[(0, 0.0), (60, 0.0)],
                         z=[(0, AR + 0.14), (6, AR + 0.05), (12, AR + 0.16), (18, AR + 0.06), (24, AR + 0.10), (30, AR * 0.45 + 0.03), (33, 0.0), (52, 0.0), (55, 0.03), (58, 0.0), (60, 0.0)],
                         pp=[(0, 20.0), (26, 20.0), (32, 6.0), (33, 0.0), (60, 0.0)])}
    DEDO = [(0, 35.0), (33, 35.0), (36, 40.0), (50, 40.0), (60, 35.0)]
    W_Q = [(0, 1.0), (54, 1.0), (60, 0.0)]
    BRACOS = {"Left": dict(rel="giro", w=W_Q, palma_gira=True, polo=[(0, VV(0.0, 0.40, -0.10)), (24, VV(0.0, 0.40, -0.10)), (33, VV(0.05, 0.40, -0.20)), (60, PG)],
                           traj=[(0, VV(0.18, 0.40, 0.18)), (5, VV(0.30, 0.28, 0.24)), (10, VV(0.18, 0.42, 0.06)), (15, VV(0.30, 0.30, 0.24)), (20, VV(0.18, 0.42, 0.08)),
                                 (24, VV(0.20, 0.35, 0.05)), (30, VV(0.32, 0.25, -0.08)), (33, VV(0.32, 0.22, -0.12)), (40, VV(0.30, 0.15, -0.08)), (52, VV(0.27, 0.05, 0.03)), (60, GL)]),
              "Right": dict(rel="giro", w=W_Q, palma_gira=True, polo=[(0, VV(0.0, 0.40, -0.10)), (24, VV(0.0, 0.40, -0.10)), (33, VV(0.05, 0.40, -0.20)), (60, PG)],
                            traj=[(0, VV(0.30, 0.30, 0.24)), (5, VV(0.18, 0.42, 0.06)), (10, VV(0.30, 0.28, 0.26)), (15, VV(0.18, 0.42, 0.08)), (20, VV(0.30, 0.30, 0.24)),
                                  (24, VV(0.20, 0.35, 0.05)), (30, VV(0.32, 0.25, -0.08)), (33, VV(0.32, 0.22, -0.12)), (40, VV(0.30, 0.15, -0.08)), (52, VV(0.22, 0.05, 0.03)), (60, GR)])}
elif REACAO == "pegar_objeto":
    # PEGAR OBJETO DO CHÃO (ARM-04, pickup_object/pickup_low 42 q = 1,37 s): da guarda agacha (q4-20; GTA pelve 0,94 -> 0,38, joelho
    # 140-148°, tornozelo 45° p/ cima -> aqui pelve desce 0,30 m, joelhos e tornozelos na lei), mão D pega o objeto à frente no chão
    # (q18-24), sobe (q24-40) e termina na guarda com o objeto no punho D (= início do arremessar).
    NOME = "pegar_objeto"; N = 42
    C = dict(hf=[(0, 0.0), (4, 0.01), (12, -0.02), (20, -0.04), (24, -0.04), (32, -0.02), (41, 0.0)],
             hl=[(0, 0.0), (12, -0.03), (20, -0.05), (28, -0.03), (41, 0.0)],
             hz=[(0, 0.0), (4, -0.03), (10, -0.10), (16, -0.19), (20, -0.22), (24, -0.21), (30, -0.13), (36, -0.04), (41, 0.0)],
             inc=[(0, 0.0), (4, 2.0), (10, 18.0), (16, 42.0), (20, 54.0), (24, 52.0), (30, 28.0), (36, 8.0), (41, 0.0)],
             jf=[(0, 0.0), (8, 0.0), (16, 0.18), (28, 0.18), (38, 0.0), (41, 0.0)],
             lado=[(0, 0.0), (12, -6.0), (20, -12.0), (26, -8.0), (36, -2.0), (41, 0.0)],
             gq=[(0, 0.0), (20, -8.0), (30, -4.0), (41, 0.0)], gs=[(0, 0.0), (12, -10.0), (20, -16.0), (30, -8.0), (41, 0.0)])
    CAB = dict(e=[(0, 0.0), (8, -8.0), (16, -12.0), (20, -14.0), (24, -13.0), (32, -5.0), (41, 0.0)], la=[(0, 0.0), (41, 0.0)], ro=[(0, 0.0), (8, -12.0), (20, -8.0), (32, 0.0), (41, 0.0)])
    PES = {"Left": dict(f=[(0, 0.0), (41, 0.0)], l=[(0, 0.0), (41, 0.0)], zb=[]),
           "Right": dict(f=[(0, 0.0), (2, 0.0), (8, 0.22), (32, 0.22), (38, 0.0), (41, 0.0)], l=[(0, 0.0), (2, 0.0), (8, -0.04), (32, -0.04), (38, 0.0), (41, 0.0)],
                         zb=[(2, 8, 0.04), (32, 38, 0.04)])}         # pé D vem p/ junto do E antes de agachar (GTA: pés lado a lado)
    DEDO = [(0, 35.0), (6, 40.0), (36, 40.0), (41, 35.0)]
    OBJ = VV(0.42, 0.12, 0.10)                                 # objeto: à frente, um pouco p/ a direita, topo a 10 cm do chão
    BRACOS = {"Right": dict(rel="mundo", w=[(0, 0.0), (6, 0.0), (16, 0.85), (19, 1.0), (24, 1.0), (30, 0.55), (38, 0.0), (41, 0.0)],
                            traj=[(0, OBJ), (41, OBJ)], polo=[(0, VV(-0.05, 0.40, 0.0)), (41, VV(-0.05, 0.40, 0.0))]),
              "Left": dict(rel="giro", w=[(0, 0.0), (1, 1.0), (40, 1.0), (41, 0.0)],
                           traj=[(0, GL), (12, VV(0.25, 0.10, -0.12)), (20, VV(0.28, 0.14, -0.22)), (30, VV(0.27, 0.06, -0.05)), (41, GL)], polo=[(0, PG), (41, PG)])}
elif REACAO == "arremessar":
    # ARREMESSAR (ARM-04, misseddie1/throw_object 43 q = 1,4 s): da guarda com o objeto no punho D: prepara (q0-21: tronco gira p/ a
    # direita ~40°, mão vai p/ trás do ombro na altura da cabeça, peso no pé de trás), lança por cima (q21-27: tronco gira p/ a esquerda,
    # mão passa alta à frente, solta no q25), acompanha cruzando o corpo (q27-33, peso no pé da frente, que avança 12 cm) e volta à guarda.
    NOME = "arremessar"; N = 43
    C = dict(hf=[(0, 0.0), (8, -0.04), (18, -0.10), (21, -0.10), (25, 0.0), (29, 0.10), (33, 0.13), (42, 0.13)],
             hl=[(0, 0.0), (42, 0.0)],
             hz=[(0, 0.0), (18, -0.03), (24, -0.04), (29, -0.05), (35, -0.02), (42, 0.0)],
             inc=[(0, 0.0), (18, -6.0), (21, -6.0), (25, 6.0), (29, 16.0), (33, 14.0), (38, 4.0), (42, 0.0)],
             lado=[(0, 0.0), (18, 6.0), (24, -2.0), (29, -8.0), (36, -2.0), (42, 0.0)],
             gq=[(0, 0.0), (8, 5.0), (18, 10.0), (21, 10.0), (25, -4.0), (29, -12.0), (34, -8.0), (42, 0.0)],
             gs=[(0, 0.0), (8, 10.0), (18, 20.0), (21, 20.0), (24, 0.0), (27, -24.0), (31, -28.0), (36, -12.0), (42, 0.0)])
    CAB = dict(e=[(0, 0.0), (18, 4.0), (25, 2.0), (30, -4.0), (42, 0.0)], la=[(0, 0.0), (42, 0.0)],
               ro=[(0, 0.0), (18, -8.0), (21, -8.0), (25, 0.0), (29, 8.0), (34, 6.0), (42, 0.0)])   # olhos no alvo (compensa o giro)
    PES = {"Right": dict(f=[(0, 0.0), (25, 0.0), (30, 0.13), (42, 0.13)], l=[(0, 0.0), (42, 0.0)], zb=[(25, 30, 0.04)], pb=[(26, 31, 14.0)]),   # pé de trás acompanha cedo (calcanhar não sobe além dos dedos)
           "Left": dict(f=[(0, 0.0), (22, 0.0), (26, 0.13), (42, 0.13)], l=[(0, 0.0), (42, 0.0)], zb=[(22, 26, 0.05)])}
    DEDO = [(0, 35.0), (24, 40.0), (36, 40.0), (42, 35.0)]
    BRACOS = {"Right": dict(rel="giro", w=[(0, 0.0), (1, 1.0), (41, 1.0), (42, 0.0)],
                            palma=[(0, VV(0.0, -1.0, 0.0)), (8, VV(0.6, -0.4, 0.3)), (18, VV(1.0, 0.0, 0.2)), (24, VV(1.0, 0.0, -0.2)), (29, VV(0.2, -0.6, -0.8)), (36, VV(0.0, -0.8, -0.3)), (42, VV(0.0, -1.0, 0.0))],
                            traj=[(0, GR), (8, VV(0.06, 0.22, 0.06)), (18, VV(0.0, 0.30, 0.10)), (21, VV(0.0, 0.30, 0.11)), (24, VV(0.20, 0.22, 0.16)),
                                  (26, VV(0.40, -0.02, 0.20)), (29, VV(0.42, -0.12, -0.12)), (33, VV(0.34, -0.18, -0.26)), (38, VV(0.26, -0.02, -0.06)), (42, GR)],
                            polo=[(0, PG), (8, VV(0.12, 0.40, -0.18)), (18, VV(0.18, 0.40, -0.12)), (24, VV(0.15, 0.40, -0.10)), (29, VV(0.10, 0.35, -0.25)), (42, PG)]),   # cotovelo p/ fora e à frente (atrás = ombro fora da lei)
              "Left": dict(rel="giro", w=[(0, 0.0), (1, 1.0), (41, 1.0), (42, 0.0)],
                           traj=[(0, GL), (10, VV(0.32, 0.06, 0.06)), (21, VV(0.36, 0.04, 0.06)), (25, VV(0.20, 0.20, -0.10)), (30, VV(0.06, 0.26, -0.22)), (36, VV(0.18, 0.10, -0.04)), (42, GL)],
                           polo=[(0, PG), (42, PG)])}
elif REACAO in ("bloq_frente", "bloq_esq", "bloq_dir"):
    # melee_hits_common/dam_block_front|left|right (13 q, 0,4 s cada): golpe NA GUARDA. GTA: só o tronco/braços (pernas paradas,
    # pelve parada). Frente: coluna estende 40° (tronco 24° p/ trás, q4), inclina 12° p/ a direita, queixo recolhe 12° (q2), peito
    # gira 7° p/ a direita; antebraços empurrados contra o rosto. Esquerda: coluna inclina +28° p/ a DIREITA (q3), peito -12° p/ a
    # direita, tronco 9° p/ frente. Direita: coluna inclina 45° p/ a ESQUERDA (q3; aqui 24°, lei ±30°), peito -12°, tronco 9° p/ frente.
    # Aqui: guarda aprovada (kb_guarda) com pés/pelve no lugar; o que se mexe é coluna, cabeça e braços (bacia só acompanha 30% da inclinação).
    NOME = {"bloq_frente": "reacao_bloqueio_frente", "bloq_esq": "reacao_bloqueio_esquerda", "bloq_dir": "reacao_bloqueio_direita"}[REACAO]; N = 13
    _a = [(0, 0.0), (1, 0.45), (2, 0.8), (3, 0.97), (4, 1.0), (5, 0.96), (7, 0.75), (9, 0.45), (11, 0.15), (12, 0.0)]   # curva do impacto (GTA)
    def _k(v): return [(t, v * x) for t, x in _a]
    if REACAO == "bloq_frente":
        C = dict(inc=_k(-20.0), lado=_k(9.0), gs=_k(-6.0))
        CAB = dict(e=[(t, -12.0 * x) for t, x in _a], la=_k(10.0), ro=_k(0.0))
        _dl, _dr = VV(-0.06, 0.02, 0.05), VV(-0.05, 0.01, 0.05)            # punhos empurrados p/ o rosto
    elif REACAO == "bloq_esq":
        C = dict(inc=_k(8.0), lado=_k(15.0), gs=_k(-11.0))   # (a guarda já inclina +9°: 20 passava de 30°)
        CAB = dict(e=_k(-6.0), la=_k(7.0), ro=_k(-6.0))
        _dl, _dr = VV(-0.05, -0.03, 0.03), VV(-0.02, 0.0, 0.02)            # golpe no braço esquerdo
    else:
        C = dict(inc=_k(8.0), lado=_k(-30.0), gs=_k(-11.0))
        CAB = dict(e=_k(-6.0), la=_k(12.0), ro=_k(-6.0))
        _dl, _dr = VV(-0.02, 0.0, 0.02), VV(-0.05, -0.03, 0.03)            # golpe no braço direito
    PES = {"Left": dict(f=[(0, 0.0), (12, 0.0)], l=[(0, 0.0), (12, 0.0)], zb=[]),
           "Right": dict(f=[(0, 0.0), (12, 0.0)], l=[(0, 0.0), (12, 0.0)], zb=[])}
    W_B = [(0, 0.0), (1, 1.0), (11, 1.0), (12, 0.0)]
    BRACOS = {"Left": dict(rel="giro", w=W_B, traj=[(t, GL + _dl * x) for t, x in _a], polo=[(0, PG), (12, PG)]),
              "Right": dict(rel="giro", w=W_B, traj=[(t, GR + _dr * x) for t, x in _a], polo=[(0, PG), (12, PG)])}
elif REACAO == "costas":
    # melee_unarmed_base/hit_back (13 q, 0,4 s): golpe pelas COSTAS. GTA: pés plantados o tempo todo; coluna flexiona +12° (q2),
    # tronco 6° p/ frente, pelve +1,2 cm p/ frente e desce 1,4 cm (q5); cabeça vai p/ trás 8° (q1) e chicoteia p/ frente
    # (queixo desce 48°, q5-6) inclinando 35° p/ a esquerda; as duas mãos caem 15-20 cm (guarda abre) e voltam no q12.
    NOME = "reacao_golpe_costas"; N = 13
    C = dict(
        hf=[(0, 0.0), (2, 0.002), (5, 0.005), (8, 0.004), (12, 0.0)],
        hz=[(0, 0.0), (2, -0.002), (5, -0.006), (8, -0.005), (12, 0.0)],
        inc=[(0, 0.0), (1, 4.0), (2, 9.0), (4, 9.0), (7, 6.0), (10, 2.5), (12, 0.0)],
        lado=[(0, 0.0), (2, -1.5), (5, -2.0), (12, 0.0)],
    )
    CAB = dict(e=[(0, 0.0), (1, 7.0), (2, -10.0), (4, -34.0), (6, -40.0), (8, -32.0), (10, -15.0), (12, 0.0)],
               la=[(0, 0.0), (1, -2.0), (3, -14.0), (6, -18.0), (9, -13.0), (12, 0.0)],
               ro=[(0, 0.0), (2, -6.0), (5, -9.0), (9, -6.0), (12, 0.0)])
    PES = {"Left": dict(f=[(0, 0.0), (12, 0.0)], l=[(0, 0.0), (12, 0.0)], zb=[]),
           "Right": dict(f=[(0, 0.0), (12, 0.0)], l=[(0, 0.0), (12, 0.0)], zb=[])}
    W_B = [(0, 0.0), (1, 1.0), (11, 1.0), (12, 0.0)]
    DEDO = [(0, 35.0), (2, 40.0), (10, 40.0), (12, 35.0)]   # dedos até 40° (lei) com o calcanhar de trás alto
    BRACOS = {"Left": dict(rel="ombro", w=W_B,       # guarda abre: as mãos caem e voltam
                           traj=[(0, GL), (3, VV(0.26, 0.02, -0.03)), (6, VV(0.24, 0.03, -0.09)), (9, VV(0.25, 0.02, -0.03)), (12, GL)],
                           polo=[(0, PG), (12, PG)]),
              "Right": dict(rel="ombro", w=W_B,
                            traj=[(0, GR), (3, VV(0.23, 0.04, -0.04)), (6, VV(0.25, 0.07, -0.12)), (9, VV(0.23, 0.05, -0.05)), (12, GR)],
                            polo=[(0, PG), (12, PG)])}
elif REACAO == "direita":
    # melee_unarmed_base/hit_right (18 q, 0,567 s): golpe chega no lado DIREITO. GTA: pelve gira -67° p/ a direita até q6, peito
    # -99°, cabeça chicoteia p/ a direita; pelve desce 4,4 cm (q6), quase não se desloca (+6 cm p/ frente, 4 cm p/ a esquerda q12);
    # tronco 13° p/ frente e 25° p/ a direita (q6); pescoço estende 17° (q1-2) e inclina 24-42° p/ a direita.
    # Pé E sai p/ fora (esquerda) q2-5, pé D fica plantado; mão E cai ao longo do corpo, mão D segura perto do queixo. Volta q17.
    NOME = "reacao_golpe_direita"; N = 18
    C = dict(
        hf=[(0, 0.0), (4, 0.0), (8, 0.012), (12, 0.028), (15, 0.015), (17, 0.0)],
        hl=[(0, 0.0), (5, 0.006), (9, 0.02), (12, 0.028), (15, 0.015), (17, 0.0)],
        hz=[(0, 0.0), (2, -0.008), (4, -0.016), (6, -0.02), (9, -0.016), (13, -0.008), (17, 0.0)],
        inc=[(0, 0.0), (2, 3.0), (4, 8.0), (6, 11.0), (9, 9.0), (13, 4.0), (17, 0.0)],
        lado=[(0, 0.0), (2, 7.0), (4, 11.0), (7, 11.0), (10, 7.0), (13, 3.0), (17, 0.0)],   # + = inclina p/ a DIREITA
        gq=[(0, 0.0), (2, -12.0), (4, -22.0), (6, -27.0), (8, -25.0), (11, -17.0), (14, -8.0), (17, 0.0)],
        gs=[(0, 0.0), (2, -36.0), (4, -52.0), (6, -60.0), (8, -55.0), (11, -38.0), (14, -18.0), (16, -6.0), (17, 0.0)],
    )
    CAB = dict(e=[(0, 0.0), (1, 14.0), (2, 17.0), (4, 9.0), (6, 3.0), (9, 8.0), (11, 10.0), (14, 3.0), (17, 0.0)],
               la=[(0, 0.0), (1, 8.0), (4, 10.0), (8, 12.0), (11, 13.0), (14, 6.0), (17, 0.0)],
               ro=[(0, 0.0), (1, -26.0), (2, -34.0), (5, -40.0), (7, -40.0), (10, -32.0), (13, -20.0), (15, -8.0), (17, 0.0)])
    PES = {"Left": dict(f=[(0, 0.0), (2, 0.0), (5, 0.025), (12, 0.025), (16, 0.0), (17, 0.0)],
                        l=[(0, 0.0), (2, 0.0), (5, 0.08), (12, 0.08), (16, 0.0), (17, 0.0)],
                        y=[(0, 0.0), (2, 0.0), (5, -12.0), (12, -12.0), (16, 0.0), (17, 0.0)],
                        zb=[(2, 5, 0.03), (12, 16, 0.025)]),
           "Right": dict(f=[(0, 0.0), (17, 0.0)], l=[(0, 0.0), (17, 0.0)], zb=[])}
    W_B = [(0, 0.0), (1, 1.0), (12, 1.0), (17, 0.0)]
    DEDO = [(0, 35.0), (4, 40.0), (14, 40.0), (17, 35.0)]   # dedos até 40° (lei) com o calcanhar de trás alto
    BRACOS = {"Left": dict(rel="giro", w=W_B,       # mão da frente cai ao longo do corpo (GTA: ombro 42->9°, cotovelo 128°)
                           traj=[(0, GL), (5, VV(0.20, 0.11, -0.17)), (9, VV(0.20, 0.11, -0.17)),
                                 (13, VV(0.23, 0.07, -0.06)), (17, GL)],
                           polo=[(0, PG), (17, PG)]),
              "Right": dict(rel="giro", w=[(0, 0.0), (5, 1.0), (13, 1.0), (17, 0.0)],   # mão de trás desce um pouco e abre
                            traj=[(0, GR), (7, VV(0.17, 0.07, -0.03)), (17, GR)],
                            polo=[(0, PG), (17, PG)])}
elif REACAO == "esquerda":
    # melee_unarmed_base/hit_left (19 q, 0,6 s): golpe chega no lado ESQUERDO pela frente-esquerda. GTA: pelve gira +81° p/ a
    # esquerda (ombro esquerdo vai p/ trás) até q6, peito +85°, cabeça +99° (chicote); pelve 8 cm p/ a DIREITA, 13 cm p/ trás
    # (q10), desce 7,8 cm (q7); coluna inclina 16° p/ a esquerda, tronco 21° p/ trás (q8); pescoço estende 19° (q2).
    # Pé D sai p/ a direita/trás q2-6; pé E recua q7-10 e volta q12-15. Tudo volta à guarda no q18 (raiz total 0).
    # Aqui: giro dividido em quadril (gq ≤ 30°, lei do quadril ±60°) + ombros (gs 62°); pés giram junto no passo.
    NOME = "reacao_golpe_esquerda"; N = 19
    C = dict(
        hf=[(0, 0.0), (1, 0.012), (3, 0.0), (6, -0.03), (8, -0.065), (10, -0.09), (12, -0.085), (15, -0.04), (18, 0.0)],
        hl=[(0, 0.0), (1, -0.006), (4, -0.02), (7, -0.03), (10, -0.03), (13, -0.02), (16, -0.007), (18, 0.0)],   # v2: GTA 8 cm -> 3 cm (abdução do quadril E: -30° com mais)
        hz=[(0, 0.0), (1, -0.008), (4, -0.014), (7, -0.017), (10, -0.015), (14, -0.006), (18, 0.0)],
        inc=[(0, 0.0), (2, -6.0), (5, -13.0), (8, -16.0), (11, -12.0), (14, -6.0), (18, 0.0)],
        lado=[(0, 0.0), (2, -9.0), (4, -12.0), (7, -11.0), (10, -7.0), (13, -4.0), (18, 0.0)],   # + = inclina p/ a DIREITA (biomecanica coluna_lat)
        gq=[(0, 0.0), (1, 12.0), (3, 22.0), (6, 28.0), (8, 25.0), (11, 17.0), (14, 9.0), (18, 0.0)],
        gs=[(0, 0.0), (1, 30.0), (3, 50.0), (6, 62.0), (8, 57.0), (11, 40.0), (14, 22.0), (16, 9.0), (18, 0.0)],
    )
    CAB = dict(e=[(0, 0.0), (1, 15.0), (2, 19.0), (4, 10.0), (6, 2.0), (9, -1.0), (13, 0.0), (18, 0.0)],
               la=[(0, 0.0), (1, -7.0), (4, -9.0), (7, -8.0), (11, -5.0), (15, -2.0), (18, 0.0)],   # + = cabeça p/ a direita
               ro=[(0, 0.0), (1, 26.0), (2, 34.0), (5, 38.0), (7, 37.0), (10, 30.0), (13, 20.0), (16, 8.0), (18, 0.0)])
    # v3: pé E gira com o quadril logo no impacto (GTA: pé E no ar q0-3) — com ele plantado a abdução do quadril E ia a -30°
    PES = {"Left": dict(f=[(0, 0.0), (3, -0.05), (8, -0.05), (11, -0.10), (12, -0.10), (15, 0.0), (18, 0.0)],
                        l=[(0, 0.0), (3, 0.015), (8, 0.015), (11, 0.0), (12, 0.0), (15, 0.0), (18, 0.0)],
                        y=[(0, 0.0), (3, 18.0), (8, 18.0), (11, 20.0), (12, 20.0), (15, 0.0), (18, 0.0)],
                        zb=[(0, 3, 0.02), (8, 11, 0.035), (12, 15, 0.03)]),
           "Right": dict(f=[(0, 0.0), (6, -0.03), (11, -0.03), (16, 0.0), (18, 0.0)],
                         l=[(0, 0.0), (6, -0.07), (11, -0.07), (16, 0.0), (18, 0.0)],
                         y=[(0, 0.0), (6, 14.0), (11, 14.0), (16, 0.0), (18, 0.0)],
                         zb=[(0, 6, 0.045), (11, 16, 0.035)])}
    DEDO = [(0, 35.0), (3, 40.0), (14, 40.0), (17, 35.0), (18, 35.0)]   # dedos até 40° (lei) com o calcanhar de trás alto
    W_B = [(0, 0.0), (2, 1.0), (15, 1.0), (18, 0.0)]
    BRACOS = {"Left": dict(rel="giro", w=W_B,       # braço esquerdo é jogado p/ fora e p/ baixo com o giro (GTA: mão cai 30 cm)
                           traj=[(0, GL), (2, VV(0.15, 0.20, -0.02)), (5, VV(0.07, 0.33, -0.07)), (8, VV(0.07, 0.33, -0.08)),
                                 (11, VV(0.12, 0.28, -0.05)), (14, VV(0.19, 0.12, -0.03)), (18, GL)],
                           polo=[(0, PG), (4, VV(-0.12, 0.42, -0.12)), (11, VV(-0.10, 0.42, -0.15)), (16, PG), (18, PG)]),
              "Right": dict(rel="giro", palma_gira=True, w=[(0, 0.0), (5, 1.0), (14, 1.0), (18, 0.0)],      # mão de trás segura a guarda no queixo (GTA: fica na altura do queixo)
                            traj=[(0, GR), (7, VV(0.26, 0.07, -0.03)), (18, GR)],   # v5: cotovelo D menos fechado (malha)
                            polo=[(0, PG), (18, PG)])}
else:
    NOME = "reacao_golpe_tronco"; N = 48
    C = dict(
        # v2: o pé da FRENTE recua primeiro (q1-9) e o de trás depois (q9-17) — no v1 o quadril recuava com o pé da frente
        #     plantado e a perna não alcançava (tornozelo 42°, quadril -77°). Recuo máx. 0,38 m (v3) (GTA 0,62 x 0,81 = 0,50, limitado
        #     pelo alcance da perna); pelve desce 3 cm (GTA 5,3 escalado: com mais, o calcanhar de trás passa de 40° e os dedos entram no chão)
        hf=[(0, 0.0), (3, -0.05), (8, -0.18), (14, -0.36), (20, -0.38), (26, -0.34), (33, -0.25), (40, -0.19), (47, -0.17)],
        hl=[(0, 0.0), (3, -0.03), (8, -0.13), (14, -0.22), (20, -0.24), (33, -0.29), (42, -0.33), (47, -0.33)],
        hz=[(0, 0.0), (3, -0.004), (8, -0.002), (14, 0.0), (20, -0.002), (26, -0.006), (31, 0.01), (36, 0.0), (47, 0.0)],   # v8: a dobra vem da bacia/coluna, sem agachar (v7: quadril D 87°, GTA 54°)
        inc=[(0, 0.0), (3, 18.0), (8, 33.0), (14, 38.0), (20, 28.0), (23, 14.0), (26, 3.0), (30, 0.0), (47, 0.0)],
        gs=[(0, 0.0), (4, -6.0), (14, -4.0), (26, 0.0), (47, 0.0)],
        pq=[(0, 0.0), (3, 8.0), (8, 20.0), (14, 24.0), (20, 16.0), (24, 5.0), (28, 0.0), (47, 0.0)],   # v7: + = bacia tomba p/ FRENTE (no v6 o sinal estava trocado) (GTA: quadril 78/54°, tronco 66°)
    )
    CAB = dict(e=[(0, 0.0), (4, -10.0), (14, -26.0), (20, -18.0), (26, -2.0), (30, 0.0), (47, 0.0)], la=[(0, 0.0), (47, 0.0)], ro=[(0, 0.0), (47, 0.0)])
    PES = {"Left": dict(f=[(0, 0.0), (1, 0.0), (10, -0.42), (23, -0.42), (33, -0.17), (47, -0.17)],
                        l=[(0, 0.0), (1, 0.0), (10, -0.08), (23, -0.08), (33, -0.33), (47, -0.33)],
                        zb=[(1, 10, 0.05), (23, 33, 0.06)], pb=[(2, 13, 14.0)]),
           "Right": dict(f=[(0, 0.0), (10, 0.0), (17, -0.30), (33, -0.30), (42, -0.17), (47, -0.17)],
                         l=[(0, 0.0), (10, 0.0), (17, -0.20), (33, -0.20), (42, -0.33), (47, -0.33)],
                         zb=[(10, 17, 0.05), (33, 42, 0.05)])}
    # braços escalonados (o v1 cruzava um braço no outro na ida e na volta): esquerda chega primeiro, direita depois e sai antes
    BRACOS = {"Left": dict(rel="barriga", w=[(0, 0.0), (4, 1.0), (28, 1.0), (38, 0.0), (47, 0.0)],
                           traj=[(0, VV(0.20, 0.10, -0.07)), (47, VV(0.20, 0.10, -0.07))],
                           polo=[(0, VV(-0.05, 0.32, -0.20)), (47, VV(-0.05, 0.32, -0.20))]),
              "Right": dict(rel="barriga", w=[(0, 0.0), (3, 0.0), (8, 1.0), (24, 1.0), (33, 0.0), (47, 0.0)],
                            traj=[(0, VV(0.20, 0.12, 0.08)), (47, VV(0.20, 0.12, 0.08))],
                            polo=[(0, VV(-0.05, 0.32, -0.20)), (47, VV(-0.05, 0.32, -0.20))])}
    DEDO = [(0, 35.0), (24, 35.0), (28, 40.0), (42, 40.0), (45, 35.0), (47, 35.0)]   # dedos até 40° (lei) só com o calcanhar de trás alto
for k, v in globals().get("AJUSTE", {}).items():           # ajustes pontuais vindos da fila (sem reescrever o roteiro)
    exec(k + " = v")

def canais(fr):
    X = {"fase": 0, "olhar": False, "calc_max": 75, "punho_novo": False, "p_auto": True}
    for k, kn in C.items(): X[k] = spline(kn, fr)
    X["cab"] = (spline(CAB["e"], fr), spline(CAB["la"], fr), spline(CAB["ro"], fr))
    if "DEDO" in globals(): X["dedo_max"] = suave(DEDO, fr)
    X["pe"] = {l: (suave(d["f"], fr), suave(d["l"], fr), (sum(h * math.sin(math.pi * (fr - a) / (b - a)) ** 2 for a, b, h in d["zb"] if a < fr < b) if "zb" in d else max(0.0, suave(d["z"], fr))), sum(h * math.sin(math.pi * (fr - a) / (b - a)) ** 2 for a, b, h in d.get("pb", ()) if a < fr < b) + (suave(d["pp"], fr) if "pp" in d else 0.0), suave(d["y"], fr) if "y" in d else 0.0) for l, d in PES.items()}
    return X

old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = None
quadros = []; LOG = []
for fr in range(N):
    X = canais(fr)
    pose(fr, X)                                            # 1ª passada: onde ficam ombros e tronco neste quadro
    X["braco"] = {}
    for l, s in BRACOS.items():
        w = min(1.0, max(0.0, spline(s["w"], fr))); r = spline(s["traj"], fr); q = spline(s["polo"], fr); sh = P(l + "Arm")
        if s["rel"] == "barriga":
            Rb = Wm("Spine1").to_3x3().normalized() @ R0_S1.inverted()
            ef, eo, eu = (Rb @ F).normalized(), (Rb @ fora_de(l)).normalized(), (Rb @ U).normalized()
            alvo = P("Spine1") + ef * r.x + eo * r.y + eu * r.z; polo = sh + ef * q.x + eo * q.y + eu * q.z
        elif s["rel"] == "giro":                       # rel. ombro, girando junto com os ombros (gs) em volta do vertical
            Rg = Quaternion(U, math.radians(spline(C["gs"], fr)))
            alvo = sh + Rg @ (F * r.x + fora_de(l) * r.y + U * r.z); polo = sh + Rg @ (F * q.x + fora_de(l) * q.y + U * q.z)
        elif s["rel"] == "mundo":                      # alvo fixo no mundo (frente, lado p/ fora, altura absoluta); polo rel. ombro
            alvo = O + F * r.x + fora_de(l) * r.y; alvo = Vector((alvo.x, alvo.y, O.z + r.z)); polo = sh + F * q.x + fora_de(l) * q.y + U * q.z
        else:
            alvo = sh + F * r.x + fora_de(l) * r.y + U * r.z; polo = sh + F * q.x + fora_de(l) * q.y + U * q.z
        palma = (Quaternion(U, math.radians(spline(C["gs"], fr))) @ (-fora_de(l))) if s["rel"] == "giro" and s.get("palma_gira") else None
        if "palma" in s:
            pv = spline(s["palma"], fr); Rg = Quaternion(U, math.radians(spline(C["gs"], fr)))
            palma = (Rg @ (F * pv.x + fora_de(l) * pv.y + U * pv.z)).normalized()
        X["braco"][l] = (w, alvo, palma, polo)
    info = pose(fr, X)
    LOG.append((fr, info["Left"], info["Right"], info["LeftM"], info["RightM"]))
    quadros.append({pb.name: pb.matrix_basis.copy() for pb in G.pose.bones})
G.animation_data.action = acao
for fr, q in enumerate(quadros):
    for pb in G.pose.bones:
        if pb.name.endswith("Bind") and "ForeArmTwist" not in pb.name: continue   # (torção do antebraço é animada)
        pb.matrix_basis = q[pb.name]
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print(NOME, N, "quadros (%.3f s a %d fps)" % (N / sc.render.fps, sc.render.fps))
for r in LOG: print("  q%02d pé E (calc°, tz°, erro m) %s | pé D %s | erro mão E %.3f D %.3f" % r)

# ---- emendas com a guarda aprovada: q0 = guarda q0; último quadro = guarda q0 deslocada (mesma pose)
def pos(a, fr):
    G.animation_data.action = bpy.data.actions[a]; sc.frame_set(fr)
    return {pb.name: (G.matrix_world @ pb.head).copy() for pb in G.pose.bones if not pb.name.endswith("Bind") and pb.name != "Root"}   # Root fica parado (o deslocamento vai no Hips)
A0, B0 = pos(NOME, 0), pos("kb_guarda_APROVADA", 0)
print("emenda q0 com kb_guarda_APROVADA q0: %.1f mm" % (max((A0[k] - B0[k]).length for k in A0) * 1000))
A1 = pos(NOME, N - 1); D = A1["Hips"] - B0["Hips"]
print("fim: deslocamento da raiz %.3f m p/ trás, %.3f m p/ a direita | diferença de pose p/ a guarda deslocada: %.1f mm" % (
    -D.dot(F), -D.dot(L), max((A1[k] - D - B0[k]).length for k in A1) * 1000))
G.animation_data.action = acao; sc.frame_set(0)
bpy.ops.wm.save_mainfile(); print("salvo em", bpy.data.filepath)   # salva após cada geração
