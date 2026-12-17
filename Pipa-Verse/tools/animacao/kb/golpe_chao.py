# Golpes de luta estilo GTA V + mecânica de kickboxing (06/10/2026). Pedido do Eduardo: "os socos e chutes precisam ser
# muito mais violentos". Cada golpe sai da guarda aprovada (kb_guarda_APROVADA, quadro 0) e volta para ela.
# Estrutura de todo golpe: CARGA (abaixa e enrola o tronco para o lado contrário) -> EXPLOSÃO em 2-3 q (pé empurra,
# quadril abre, ombro vem 1-2 q depois) -> IMPACTO com o peso dentro do golpe (passo de avanço, cabeça fora da linha,
# punho além do alvo) -> VOLTA à guarda. Números da pesquisa: jab = tronco ~43° (aqui 40°, mais avanço), etc.
# GOLPE (global): "jab". Gera a ação "kb_<GOLPE>".
import bpy, math
from mathutils import Vector
B = "D:/Pipa Verse/Pipa-Verse/tools/animacao/kb/"
g = {"__name__": "kb_base", "JOELHO_FORA": globals().get("JOELHO_FORA", 0.40), "CALC_TRAS": globals().get("CALC_TRAS", 14.0)}
exec(compile(open(B + "base_luta.py", encoding="utf-8").read(), B + "base_luta.py", "exec"), g)
G = g["G"]; P = g["P"]; pose = g["pose"]; spline = g["spline"]; upd = g["upd"]
O, F, L, U = g["O"], g["F"], g["L"], g["U"]
sc = bpy.context.scene
GOLPE = globals().get("GOLPE", "jab")
G.animation_data.use_nla = False   # a sequência de mostrar (NLA) não pode mexer nos ossos durante o cálculo
for _w in bpy.context.window_manager.windows:                       # nem a reprodução tocando (contaminou o 1º gancho)
    if _w.screen.is_animation_playing:
        _a = [a for a in _w.screen.areas if a.type == 'VIEW_3D'][0]
        with bpy.context.temp_override(window=_w, area=_a): bpy.ops.screen.animation_cancel(restore_frame=False)
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
ALC = {l: (P(l + "ForeArm") - P(l + "Arm")).length + (P(l + "Hand") - P(l + "ForeArm")).length for l in ("Left", "Right")}
def fora_de(l): return L if l == "Left" else -L

if GOLPE == "jab":
    # v2 (06/10): "muito mais violento" — avanço 20 cm, corpo 18 cm à frente e 18° dentro do golpe, ombro gira 50°,
    # explosão em 2 q (impacto no q5), segura 2 q e volta
    N = 18
    C = dict(
        hf=[(0, 0.0), (3, -0.03), (5, 0.17), (7, 0.18), (12, 0.05), (17, 0.0)],
        hz=[(0, 0.0), (3, -0.025), (5, -0.05), (8, -0.04), (12, -0.015), (17, 0.0)],
        gq=[(0, 0.0), (3, 9.0), (4.5, -18.0), (7, -20.0), (12, -5.0), (17, 0.0)],     # quadril abre primeiro
        gs=[(0, 0.0), (3, 14.0), (5, -48.0), (7, -50.0), (12, -10.0), (17, 0.0)],    # ombro esquerdo vem logo depois
        inc=[(0, 0.0), (3, -3.0), (5, 17.0), (7, 18.0), (12, 5.0), (17, 0.0)],
        lado=[(0, 0.0), (5, -8.0), (9, -4.0), (17, 0.0)],                            # cabeça sai da linha
    )
    PES = {"Left": dict(f=[(0, 0.0), (2, 0.0), (4.5, 0.20), (8, 0.20), (13, 0.03), (17, 0.0)],
                        z=[(0, 0.0), (2, 0.0), (3.2, 0.04), (4.5, 0.0), (8, 0.0), (10.5, 0.035), (13, 0.0), (17, 0.0)]),
           "Right": dict(f=[(0, 0.0), (5, 0.07), (8, 0.08), (13, 0.02), (17, 0.0)],
                         p=[(0, 0.0), (3, 10.0), (5, 34.0), (8, 32.0), (13, 6.0), (17, 0.0)])}
    SOCO = {"Left": dict(w=[(0, 0.0), (3, 0.0), (5, 1.0), (7, 1.0), (11, 0.3), (14, 0.0), (17, 0.0)],
                         dir=(F + U * 0.10 - L * 0.06), palma="baixo")}
    # mão de trás guarda o queixo e acompanha o rosto que gira e avança (senão o rosto entra nela)
    GUARDA_SEGUE = {"Right": [(0, 0.0), (3, 0.0), (5, 0.11), (8, 0.11), (13, 0.0), (17, 0.0)]}

elif GOLPE == "direto":
    # direto de trás (mão direita), mesmo nível de violência do jab aprovado: carga enrolando para a esquerda, pé de trás
    # gira 50° no metatarso com o calcanhar alto, quadril 28° e ombros 65° (pesquisa: 73° no profissional), passo curto
    # do pé da frente, corpo 18 cm à frente, inclinado e baixo; mão da frente volta ao queixo
    N = 20
    JF_GOLPE = [(0, 0.0), (3, 0.0), (5, 0.25), (9, 0.25), (14, 0.0), (19, 0.0)]   # 07/10: joelhos abrem no giro (coxas se tocavam)
    C = dict(
        hf=[(0, 0.0), (3, -0.04), (6, 0.17), (8, 0.18), (14, 0.05), (19, 0.0)],
        hz=[(0, 0.0), (3, -0.03), (6, -0.02), (9, -0.015), (14, -0.005), (19, 0.0)],
        gq=[(0, 0.0), (3, -8.0), (5, 20.0), (8, 22.0), (14, 5.0), (19, 0.0)],       # quadril dispara primeiro
        gs=[(0, 0.0), (3, -12.0), (6, 43.0), (8, 45.0), (14, 9.0), (19, 0.0)],      # ombros: ~65° no total (pesquisa 73°)
        inc=[(0, 0.0), (3, -3.0), (6, 11.0), (8, 12.0), (14, 3.0), (19, 0.0)],
        lado=[(0, 0.0), (6, 7.0), (10, 3.0), (19, 0.0)],
    )
    PES = {"Left": dict(f=[(0, 0.0), (1, 0.0), (5, 0.10), (9, 0.10), (14, 0.02), (19, 0.0)],
                        z=[(0, 0.0), (1, 0.0), (3, 0.03), (5, 0.0), (9, 0.0), (11.5, 0.025), (14, 0.0), (19, 0.0)]),
           "Right": dict(f=[(0, 0.0), (6, 0.06), (9, 0.07), (14, 0.02), (19, 0.0)],
                         p=[(0, 0.0), (3, 9.0), (6, 52.0), (9, 48.0), (12, 33.0), (16, 12.0), (19, 0.0)],
                         y=[(0, 0.0), (2, 4.0), (6, 46.0), (9, 46.0), (15, 8.0), (19, 0.0)])}
    SOCO = {"Right": dict(w=[(0, 0.0), (3, 0.0), (6, 1.0), (8, 1.0), (12, 0.3), (15, 0.0), (19, 0.0)],
                          dir=(F + U * 0.57 + L * 0.13), palma="baixo")}   # 07/10: no nariz do adversário (~1,10 m)
    # 07/10 (Eduardo: "o outro braço ta ficando todo torcido, isso não é pose de luta"): a mão da frente VOLTA para o rosto
    # (punho colado na bochecha, cotovelo para baixo protegendo as costelas) em vez de ser empurrada para frente/fora
    SOCO["Left"] = dict(w=[(0, 0.0), (2, 0.0), (5, 1.0), (10, 1.0), (15, 0.0), (19, 0.0)], rel="cabeca",
                        traj=[(0, Vector((0.13, 0.14, -0.05))), (19, Vector((0.13, 0.14, -0.05)))],   # punho na bochecha/queixo
                        polo=(0.08, 0.33, -0.50), palma=None)   # 07/10: cotovelo BAIXO, colado nas costelas
    PUNHO_NOVO = True                     # giro da mão no antebraço (pulso reto) nas duas mãos
    CLAV = {"Left": [(0, 0.0), (2, 0.0), (5, 40.0), (10, 40.0), (15, 0.0), (19, 0.0)]}   # ombro da frente vem à frente
    OLHAR = True; OLHAR_SUAVE = True      # 07/10: cabeça sai/volta da guarda em 3-4 q (salto de 4 cm = "tique nervoso")

elif GOLPE == "gancho":
    # gancho da frente (mão esquerda), mesma violência: carga com o peso à frente e o tronco enrolado para a esquerda;
    # pé da frente gira ~60° no metatarso (calcanhar para fora), quadril e ombros giram para a direita (até ~52°),
    # cotovelo sobe na altura do ombro, a mão abre e varre em ARCO até o queixo (antebraço na horizontal, punho para
    # baixo) e atravessa o alvo antes de voltar
    N = 18
    C = dict(
        hf=[(0, 0.0), (3, 0.05), (6, 0.08), (9, 0.05), (13, 0.02), (17, 0.0)],
        hz=[(0, 0.0), (3, -0.03), (6, -0.055), (9, -0.04), (13, -0.015), (17, 0.0)],
        gq=[(0, 0.0), (3, 10.0), (5, -20.0), (8, -24.0), (13, -5.0), (17, 0.0)],
        gs=[(0, 0.0), (3, 18.0), (6, -48.0), (8, -52.0), (13, -10.0), (17, 0.0)],
        inc=[(0, 0.0), (3, 6.0), (6, 11.0), (9, 9.0), (13, 3.0), (17, 0.0)],
        lado=[(0, 0.0), (3, -4.0), (6, 8.0), (10, 4.0), (17, 0.0)],
    )
    PES = {"Left": dict(f=[(0, 0.0), (2, 0.04), (6, 0.06), (13, 0.01), (17, 0.0)],
                        p=[(0, 0.0), (3, 6.0), (6, 30.0), (9, 26.0), (13, 6.0), (17, 0.0)],
                        y=[(0, 0.0), (2, 0.0), (6, -58.0), (9, -55.0), (14, -8.0), (17, 0.0)]),
           "Right": dict(p=[(0, 0.0), (3, 6.0), (6, 28.0), (10, 20.0), (14, 5.0), (17, 0.0)])}
    # trajetória da mão (em relação ao ombro): frente, para fora (+) / para dentro (-), altura
    SOCO = {"Left": dict(w=[(0, 0.0), (1.5, 0.25), (4, 0.85), (6, 1.0), (9, 1.0), (13, 0.25), (16, 0.0), (17, 0.0)],
                         traj=[(0, Vector((0.25, 0.0, 0.05))), (3, Vector((0.17, 0.18, 0.08))), (4.5, Vector((0.25, 0.10, 0.08))),
                               (6, Vector((0.30, -0.12, 0.07))), (8, Vector((0.28, -0.19, 0.06))), (12, Vector((0.25, -0.06, 0.05))),
                               (17, Vector((0.25, 0.0, 0.05)))],                 # cotovelo dobrado ~90° no impacto (gancho, não tapa)
                         polo=(-0.02, 0.45, 0.14), palma="baixo")}
    # 07/10 (regra aprovada no direto): a mão que não soca vai ao queixo, cotovelo baixo colado nas costelas, clavícula à frente
    SOCO["Right"] = dict(w=[(0, 0.0), (1.5, 0.0), (4.5, 1.0), (9, 1.0), (14, 0.0), (17, 0.0)], rel="cabeca",
                         traj=[(0, Vector((0.14, 0.16, -0.05))), (17, Vector((0.14, 0.16, -0.05)))],
                         polo=(0.08, 0.33, -0.50), palma=None)
    CLAV = {"Right": [(0, 0.0), (1.5, 0.0), (4.5, 40.0), (9, 40.0), (14, 0.0), (17, 0.0)]}
    PUNHO_NOVO = True
    OLHAR = True; OLHAR_SUAVE = True      # a mira do olhar entra/sai em 3-4 q: começa e termina exatamente na guarda

elif GOLPE == "uppercut":
    # uppercut de trás (mão direita), mesma violência: carga abaixando 9 cm (punho desce só um pouco, sem telegrafar),
    # perna de trás empurra para cima (calcanhar alto, pé gira ~35°), quadril gira, o corpo SOBE e avança; o punho sobe
    # por dentro até o queixo (cotovelo dobrado por baixo, palma para o próprio rosto) e atravessa para cima
    N = 18
    JF_GOLPE = [(0, 0.0), (3, 0.0), (5, 0.25), (9, 0.25), (13, 0.0), (17, 0.0)]   # 07/10: joelhos abrem no giro (coxas se tocavam)
    C = dict(
        hf=[(0, 0.0), (3, 0.02), (6, 0.13), (9, 0.12), (13, 0.04), (17, 0.0)],
        hz=[(0, 0.0), (3, -0.11), (6, 0.02), (9, 0.005), (13, -0.01), (17, 0.0)],
        gq=[(0, 0.0), (3, -7.0), (5, 21.0), (8, 22.0), (13, 5.0), (17, 0.0)],
        gs=[(0, 0.0), (3, -12.0), (6, 38.0), (8, 40.0), (13, 9.0), (17, 0.0)],
        inc=[(0, 0.0), (3, 14.0), (6, 4.0), (9, 2.0), (13, 3.0), (17, 0.0)],
        lado=[(0, 0.0), (3, -7.0), (6, 3.0), (10, 2.0), (17, 0.0)],
    )
    PES = {"Left": dict(f=[(0, 0.0), (2, 0.0), (5, 0.06), (9, 0.06), (14, 0.01), (17, 0.0)],
                        z=[(0, 0.0), (2, 0.0), (3.5, 0.02), (5, 0.0), (17, 0.0)]),
           "Right": dict(f=[(0, 0.0), (6, 0.04), (9, 0.05), (14, 0.01), (17, 0.0)],
                         p=[(0, 0.0), (1.5, 6.0), (3, 20.0), (6, 50.0), (9, 47.0), (13, 26.0), (16, 8.0), (17, 0.0)],   # calcanhar já sobe na carga
                         y=[(0, 0.0), (2, 2.0), (6, 35.0), (9, 33.0), (15, 5.0), (17, 0.0)])}
    SOCO = {"Right": dict(w=[(0, 0.0), (2, 0.3), (4, 0.9), (6, 1.0), (9, 1.0), (13, 0.25), (16, 0.0), (17, 0.0)],
                          traj=[(0, Vector((0.21, -0.01, 0.05))), (3, Vector((0.18, 0.02, -0.08))), (4.5, Vector((0.27, -0.06, 0.02))),
                                (6, Vector((0.34, -0.11, 0.12))), (8, Vector((0.33, -0.12, 0.20))), (12, Vector((0.25, -0.05, 0.09))),
                                (17, Vector((0.21, -0.01, 0.05)))],
                          polo=(0.06, 0.10, -0.30), palma="tras")}   # palma para o próprio lutador, nós dos dedos sobem no queixo
    # 07/10 (regra aprovada no direto): a mão que não soca vai ao queixo, cotovelo baixo colado nas costelas, clavícula à frente
    SOCO["Left"] = dict(w=[(0, 0.0), (2, 0.0), (5, 1.0), (9, 1.0), (14, 0.0), (17, 0.0)], rel="cabeca",
                        traj=[(0, Vector((0.13, 0.14, -0.05))), (17, Vector((0.13, 0.14, -0.05)))],
                        polo=(0.08, 0.33, -0.50), palma=None)
    CLAV = {"Left": [(0, 0.0), (2, 0.0), (5, 40.0), (9, 40.0), (14, 0.0), (17, 0.0)]}
    PUNHO_NOVO = True                     # pulso reto (giro no antebraço) e polegar fechado
    CALC_MAX = 62                         # agacha 11 cm na carga: o calcanhar de trás vai alto (ponta do pé)
    OLHAR = True; OLHAR_SUAVE = True

elif GOLPE == "circular":
    CALC_MAX = 40                        # (teto com que o circular foi aprovado)
    JF = globals().get("JOELHO_FORA", 0.40) / 0.40
    # chute circular de trás (perna direita, estilo muay thai/kickboxing, violento): passo de pivô no pé da frente
    # (calcanhar vira para o alvo, até ~95°), quadril vira por cima (75-80°), tronco inclina para trás e para o lado
    # oposto, braço direito varre para baixo e para trás (contrapeso), a canela atravessa o alvo na altura das costelas
    # com a perna quase reta e o pé em ponta; volta dobrando o joelho pelo mesmo caminho e pousa na guarda
    N = 30
    C = dict(
        hf=[(0, 0.0), (3, 0.07), (7, 0.22), (10, 0.31), (13, 0.30), (18, 0.17), (24, 0.03), (29, 0.0)],   # quadril em cima do pé de apoio
        hl=[(0, 0.0), (3, 0.03), (7, 0.02), (12, 0.02), (20, 0.01), (26, 0.0), (29, 0.0)],
        hz=[(0, 0.0), (3, -0.04), (7, 0.11), (10, 0.165), (13, 0.155), (18, 0.065), (23, -0.02), (29, 0.0)],   # sobe na perna de apoio quase reta
        gq=[(0, 0.0), (3, -8.0), (7, 35.0), (10, 55.0), (13, 58.0), (18, 32.0), (24, 4.0), (29, 0.0)],   # bacia de lado (~78° c/ a guarda), não de costas
        gs=[(0, 0.0), (3, -10.0), (7, 20.0), (10, 30.0), (13, 32.0), (18, 16.0), (24, 3.0), (29, 0.0)],   # ombros ficam atrás do quadril (torção)
        inc=[(0, 0.0), (3, 4.0), (7, -4.0), (10, -8.0), (14, -7.0), (20, -2.0), (29, 0.0)],
        pq=[(0, 0.0), (3, 0.0), (7, -15.0), (10, -26.0), (13, -24.0), (18, -10.0), (24, -2.0), (29, 0.0)],   # bacia tomba: a perna fica na horizontal
        lado=[(0, 0.0), (3, -3.0), (7, 17.0), (10, 28.0), (14, 23.0), (20, 6.0), (29, 0.0)],
    )
    PES = {"Left": dict(p=[(0, 0.0), (3, 6.0), (8, 14.0), (12, 14.0), (18, 8.0), (24, 2.0), (29, 0.0)],
                        y=[(0, 0.0), (2, 0.0), (6, 40.0), (10, 70.0), (14, 70.0), (20, 30.0), (25, 4.0), (29, 0.0)])}
    CHUTE = {"Right": dict(w=[(0, 0.0), (5, 1.0), (23, 1.0), (29, 0.0)],
                           # tornozelo (frente, lado p/ esquerda, altura absoluta) em relação ao lutador
                           traj=[(4, Vector((-0.04, -0.18, 0.28))), (6, Vector((0.32, -0.30, 0.60))), (8, Vector((0.64, -0.40, 0.92))), (9, Vector((0.82, -0.38, 0.96))),   # joelho sobe pela frente, na diagonal
                                 (10, Vector((0.98, -0.16, 0.95))), (12, Vector((0.84, 0.08, 0.89))), (15, Vector((0.64, -0.18, 0.70))),
                                 (18, Vector((0.38, -0.20, 0.50))), (21, Vector((0.08, -0.18, 0.30))), (23, Vector((-0.06, -0.16, 0.21))), (25, Vector((-0.12, -0.13, 0.17)))],   # volta com o joelho à frente
                           # joelho (polo) em relação à virilha: frente, lado, cima
                           polo=[(0, Vector((0.6, -0.4 * JF, 0.0))), (10, Vector((0.35, 0.3, 0.65))),
                                 (19, Vector((0.6, -0.1, 0.3))), (25, Vector((0.6, -0.4 * JF, 0.0))), (29, Vector((0.6, -0.4 * JF, 0.0)))],   # joelho no pouso = o da guarda
                           ponta=[(0, 0.0), (4, 30.0), (19, 30.0), (24, 10.0), (27, 0.0), (29, 0.0)],
                           pe=[(0, 1.0), (16, 1.0), (21, 0.0), (29, 0.0)])}   # na descida o pé já se alinha com o pouso
    SOCO = {"Right": dict(w=[(0, 0.0), (10, 1.0), (29, 0.0)],   # braço de trás varre para baixo/trás (contrapeso)
                          traj=[(0, Vector((0.21, -0.01, 0.05))), (5, Vector((-0.05, 0.12, -0.15))), (11, Vector((-0.25, 0.20, -0.30))),
                                (19, Vector((0.06, 0.10, -0.10))), (29, Vector((0.21, -0.01, 0.05)))],
                          polo=(-0.35, 0.35, -0.05), palma="dentro"),
            # 07/10 (Eduardo: "a guarda ta muito aberta, aproximar a mão esquerda do rosto"): punho no queixo, cotovelo baixo
            "Left": dict(w=[(0, 0.0), (3, 0.0), (7, 1.0), (20, 1.0), (26, 0.0), (29, 0.0)], rel="cabeca",
                         # Eduardo: "o que protege o rosto num chute é o antebraço": antebraço em pé na frente do rosto
                         # (escudo), mão na altura da têmpora, cotovelo apontado para frente/baixo cobrindo bochecha e queixo
                         traj=[(0, Vector((0.20, 0.12, 0.06))), (29, Vector((0.20, 0.12, 0.06)))],
                         polo=(0.45, 0.12, -0.20), palma=None)}
    CLAV = {"Left": [(0, 0.0), (3, 0.0), (7, 40.0), (20, 40.0), (26, 0.0), (29, 0.0)]}
    OLHAR = True; OLHAR_SUAVE = True; PUNHO_NOVO = True

elif GOLPE == "teep":
    # teep (chute frontal de empurrão) com a perna da FRENTE (esquerda), muay thai: o joelho sobe reto à frente (coxa
    # horizontal, canela em pé), o quadril EMPURRA para frente e a perna estica reta na altura da barriga do adversário,
    # tronco inclina para trás, pé com os dedos puxados para cima (bate com a sola, dorsiflexão ≤ 20°); recolhe e pousa
    N = 24
    CALC_MAX = 40
    C = dict(
        hf=[(0, 0.0), (4, 0.03), (9, 0.12), (12, 0.11), (17, 0.03), (23, 0.0)],
        hz=[(0, 0.0), (4, 0.04), (9, 0.085), (13, 0.08), (18, 0.02), (23, 0.0)],   # sobe na perna de apoio (não senta)
        gq=[(0, 0.0), (5, -8.0), (9, -15.0), (13, -12.0), (19, -2.0), (23, 0.0)],
        gs=[(0, 0.0), (5, -4.0), (9, -8.0), (13, -7.0), (19, -1.0), (23, 0.0)],
        inc=[(0, 0.0), (5, -6.0), (9, -16.0), (13, -14.0), (19, -3.0), (23, 0.0)],
    )
    PES = {"Right": dict(p=[(0, 0.0), (5, 6.0), (9, 12.0), (13, 10.0), (19, 2.0), (23, 0.0)],
                         y=[(0, 0.0), (5, -6.0), (9, -14.0), (13, -12.0), (19, -2.0), (23, 0.0)])}
    CHUTE = {"Left": dict(w=[(0, 0.0), (5, 1.0), (19, 1.0), (23, 0.0)],
                          rel="virilha",       # tornozelo em relação à VIRILHA (frente, lado, cima): o impacto fica a 0,64 m dela
                          traj=[(5, Vector((0.10, 0.0, -0.42))), (7, Vector((0.30, 0.0, -0.29))), (9, Vector((0.65, 0.0, 0.05))),
                                (12, Vector((0.62, 0.0, 0.03))), (15, Vector((0.30, 0.0, -0.29))), (19, Vector((0.08, 0.0, -0.44)))],
                          polo=[(0, Vector((0.6, 0.02, 0.0))), (6, Vector((0.6, 0.20, 0.35))), (12, Vector((0.6, 0.20, 0.35))), (19, Vector((0.6, 0.02, 0.0))), (23, Vector((0.6, 0.02, 0.0)))],   # joelho levemente para fora (abre o quadril)
                          ponta=[(0, 0.0), (5, 0.0), (8, -6.0), (13, -5.0), (16, 2.0), (19, 22.0), (21, 12.0), (23, 0.0)],   # pousa com a ponta primeiro
                          pe=[(0, 1.0), (16, 1.0), (20, 0.0), (23, 0.0)])}
    SOCO = {"Left": dict(w=[(0, 0.0), (5, 1.0), (16, 1.0), (21, 0.0), (23, 0.0)], rel="cabeca",
                         traj=[(0, Vector((0.17, 0.14, -0.05))), (23, Vector((0.17, 0.14, -0.05)))], polo=(0.08, 0.33, -0.50), palma=None),
            "Right": dict(w=[(0, 0.0), (5, 1.0), (16, 1.0), (21, 0.0), (23, 0.0)], rel="cabeca",
                          traj=[(0, Vector((0.15, 0.15, -0.05))), (23, Vector((0.15, 0.15, -0.05)))], polo=(0.08, 0.33, -0.50), palma=None)}
    CLAV = {"Left": [(0, 0.0), (5, 20.0), (16, 20.0), (21, 0.0), (23, 0.0)], "Right": [(0, 0.0), (5, 20.0), (16, 20.0), (21, 0.0), (23, 0.0)]}
    OLHAR = True; OLHAR_SUAVE = True; PUNHO_NOVO = True

elif GOLPE == "chute_chao":
    # 19/11/2026 (T21, Eduardo: "não tem como chutar o cara no chão, tem que mudar a animação quando o cara chutar no chão"):
    # chute de bico/peito do pé com a perna de TRÁS (direita) em quem está deitado, como no GTA V: o joelho arma para trás,
    # a perna balança para frente e para BAIXO e o pé chega a ~0,2 m do chão, 0,4 m à frente da virilha (costela de quem está
    # deitado), tronco quase em pé (leve à frente), quadril abre para a esquerda, mãos no queixo; volta à guarda.
    N = 24
    CALC_MAX = 40
    C = dict(
        hf=[(0, 0.0), (4, -0.02), (9, 0.06), (12, 0.06), (17, 0.02), (23, 0.0)],
        hz=[(0, 0.0), (4, 0.01), (9, -0.03), (12, -0.03), (17, 0.0), (23, 0.0)],
        gq=[(0, 0.0), (4, -6.0), (9, 18.0), (12, 16.0), (18, 3.0), (23, 0.0)],
        gs=[(0, 0.0), (4, -4.0), (9, 10.0), (12, 9.0), (18, 2.0), (23, 0.0)],
        inc=[(0, 0.0), (4, 2.0), (9, 8.0), (12, 8.0), (18, 2.0), (23, 0.0)],
        olhar_z=[(0, 1.0), (5, 0.35), (16, 0.35), (21, 1.0), (23, 1.0)],   # olhos em quem está no chão
    )
    PES = {"Left": dict(p=[(0, 0.0), (5, 4.0), (9, 8.0), (13, 7.0), (19, 1.0), (23, 0.0)],
                        y=[(0, 0.0), (5, 4.0), (9, 14.0), (13, 12.0), (19, 2.0), (23, 0.0)])}
    CHUTE = {"Right": dict(w=[(0, 0.0), (2, 0.25), (5, 1.0), (16, 1.0), (19, 0.6), (22, 0.0), (23, 0.0)],
                           rel="virilha",
                           traj=[(2, Vector((-0.16, -0.07, -0.41))), (4, Vector((-0.20, -0.06, -0.38))), (6, Vector((-0.02, -0.02, -0.38))), (9, Vector((0.40, 0.05, -0.36))),
                                 (11, Vector((0.43, 0.06, -0.33))), (14, Vector((0.16, 0.02, -0.37))), (17, Vector((-0.12, -0.07, -0.40))), (20, Vector((-0.14, -0.07, -0.41)))],
                           polo=[(0, Vector((0.6, -0.05, 0.0))), (6, Vector((0.6, -0.02, 0.10))), (12, Vector((0.6, -0.02, 0.10))), (18, Vector((0.6, -0.05, 0.0))), (23, Vector((0.6, -0.05, 0.0)))],
                           ponta=[(0, 0.0), (4, 5.0), (8, 25.0), (12, 22.0), (15, 6.0), (18, 3.0), (20, 2.0), (22, 0.0), (23, 0.0)],
                           pe=[(0, 1.0), (16, 1.0), (20, 0.0), (23, 0.0)])}
    SOCO = {"Left": dict(w=[(0, 0.0), (4, 1.0), (17, 1.0), (21, 0.0), (23, 0.0)], rel="cabeca",
                         traj=[(0, Vector((0.17, 0.14, -0.05))), (23, Vector((0.17, 0.14, -0.05)))], polo=(0.08, 0.33, -0.50), palma=None),
            "Right": dict(w=[(0, 0.0), (4, 1.0), (17, 1.0), (21, 0.0), (23, 0.0)], rel="cabeca",
                          traj=[(0, Vector((0.19, 0.15, -0.05))), (23, Vector((0.19, 0.15, -0.05)))], polo=(0.08, 0.33, -0.50), palma=None)}
    CLAV = {"Left": [(0, 0.0), (4, 20.0), (17, 20.0), (21, 0.0), (23, 0.0)], "Right": [(0, 0.0), (4, 20.0), (17, 20.0), (21, 0.0), (23, 0.0)]}
    OLHAR = True; OLHAR_SUAVE = True; PUNHO_NOVO = True

elif GOLPE == "pisao_chao":
    # 22/11/2026 (T22, Eduardo: "O chute ta aprovado, agora faz um pisando também pra gente fazer uma sequencia de chutes no
    # chao"): pisão com a perna de TRÁS (direita) em quem está deitado, estilo GTA. O joelho sobe alto (coxa perto da
    # horizontal) e o pé vai à frente, por cima do alvo (passo curto da perna do pisão); a sola desce CHAPADA em 2 q com o
    # peso do corpo (quadril cai e vai à frente, tronco inclina), fica 3 q em cima, a perna sobe e volta à guarda.
    # Alvo (mesmo do chute): tronco de quem está deitado, topo a Z_TOPO do chão, ~0,5–0,7 m à frente. Coordenadas
    # absolutas (frente, lado, altura) em relação ao lutador. Pé de apoio (esquerdo) plantado: não desliza.
    N = 26
    CALC_MAX = 40
    Z_TOPO = globals().get("Z_TOPO", 0.18)                 # topo do tronco do alvo deitado (m)
    Z_ANK = Z_TOPO + globals().get("H_SOLA", 0.0765)       # tornozelo com a sola chapada em cima do alvo
    X_ALVO = 0.42                                          # a partir daqui (frente) o pé está em cima do alvo
    C = dict(
        hf=[(0, 0.0), (3, 0.03), (7, 0.08), (9, 0.12), (12, 0.12), (16, 0.06), (21, 0.01), (25, 0.0)],
        hl=[(0, 0.0), (3, 0.03), (7, 0.04), (12, 0.04), (18, 0.015), (22, 0.0), (25, 0.0)],        # peso no pé de apoio
        hz=[(0, 0.0), (3, 0.01), (7, 0.02), (9, -0.05), (10, -0.075), (12, -0.07), (15, -0.02), (19, 0.0), (25, 0.0)],   # o peso cai junto
        gq=[(0, 0.0), (3, -4.0), (7, 8.0), (9, 14.0), (12, 12.0), (17, 3.0), (22, 0.0), (25, 0.0)],
        gs=[(0, 0.0), (3, -3.0), (7, 4.0), (9, 8.0), (12, 7.0), (17, 2.0), (22, 0.0), (25, 0.0)],
        inc=[(0, 0.0), (3, 1.0), (7, 2.0), (9, 10.0), (10, 12.0), (12, 11.0), (16, 4.0), (21, 0.0), (25, 0.0)],
        olhar_z=[(0, 1.0), (5, 0.25), (16, 0.25), (21, 1.0), (25, 1.0)],   # olhos em quem está no chão
    )
    PES = {"Left": dict(p=[(0, 0.0), (5, 3.0), (9, 6.0), (13, 6.0), (19, 1.0), (25, 0.0)],
                        y=[(0, 0.0), (5, 3.0), (9, 8.0), (13, 8.0), (19, 2.0), (25, 0.0)])}
    _AL = Vector((0.50, -0.06, Z_ANK))                     # tornozelo no impacto (sola no topo do alvo)
    CHUTE = {"Right": dict(w=[(0, 0.0), (2, 0.3), (4, 1.0), (18, 1.0), (20, 0.6), (22, 0.0), (25, 0.0)],
                           traj=[(2, Vector((-0.10, -0.13, 0.20))), (4, Vector((0.06, -0.11, 0.30))), (6, Vector((0.34, -0.08, 0.44))),
                                 (7, Vector((0.44, -0.07, 0.46))), (8, Vector((0.49, -0.06, 0.36))),
                                 (9, _AL), (10, _AL), (11, _AL), (12, _AL),
                                 (13, Vector((0.49, -0.07, 0.30))), (15, Vector((0.38, -0.09, 0.40))), (17, Vector((0.16, -0.11, 0.32))),
                                 (19, Vector((-0.04, -0.12, 0.21))), (21, Vector((-0.11, -0.13, 0.16)))],
                           polo=[(0, Vector((0.6, -0.05, 0.0))), (4, Vector((0.6, -0.05, 0.35))), (7, Vector((0.6, -0.03, 0.6))),
                                 (12, Vector((0.6, -0.03, 0.5))), (16, Vector((0.6, -0.05, 0.3))), (21, Vector((0.6, -0.05, 0.0))), (25, Vector((0.6, -0.05, 0.0)))],
                           ponta=[(0, 0.0), (4, -5.0), (7, -10.0), (9, 0.0), (13, 0.0), (16, 5.0), (19, 3.0), (21, 0.0), (25, 0.0)],
                           pe=[(0, 1.0), (16, 1.0), (20, 0.0), (25, 0.0)])}
    CHAPA = [(0, 0.0), (6.5, 0.0), (8.5, 1.0), (12.5, 1.0), (14.5, 0.0), (25, 0.0)]   # sola chapada (peso 0..1)
    SOCO = {"Left": dict(w=[(0, 0.0), (4, 1.0), (19, 1.0), (23, 0.0), (25, 0.0)], rel="cabeca",
                         traj=[(0, Vector((0.17, 0.14, -0.05))), (25, Vector((0.17, 0.14, -0.05)))], polo=(0.08, 0.33, -0.50), palma=None),
            "Right": dict(w=[(0, 0.0), (4, 1.0), (19, 1.0), (23, 0.0), (25, 0.0)], rel="cabeca",
                          traj=[(0, Vector((0.19, 0.15, -0.05))), (25, Vector((0.19, 0.15, -0.05)))], polo=(0.08, 0.33, -0.50), palma=None)}
    CLAV = {"Left": [(0, 0.0), (4, 20.0), (19, 20.0), (23, 0.0), (25, 0.0)], "Right": [(0, 0.0), (4, 20.0), (19, 20.0), (23, 0.0), (25, 0.0)]}
    OLHAR = True; OLHAR_SUAVE = True; PUNHO_NOVO = True

    def achatar_pe(l, w):
        """Sola chapada: gira o pé só o necessário para a sola ficar na horizontal (pitch/roll; o giro em volta da
        vertical é mantido) e confere o tornozelo (canela × pé, mesma conta do biomecanica.py) dentro de −18…+33°."""
        if w <= 0.0: return None
        from mathutils import Matrix
        Wm, setW, RF, A0_3D = g["Wm"], g["setW"], g["RF"], g["A0_3D"]
        Mf = Wm(l + "Foot"); R = Mf.to_3x3().normalized(); sc_ = Mf.to_scale()
        cima_local = RF[l].inverted() @ U                                  # a "cima" do pé no repouso (pé chapado)
        R_chapa = (R @ cima_local).rotation_difference(U).to_matrix() @ R
        q0, q1 = R.to_quaternion(), R_chapa.to_quaternion()
        def aplicar(x):
            Rn = q0.slerp(q1, x).to_matrix().to_4x4(); Rn.translation = Mf.translation
            setW(l + "Foot", Rn @ Matrix.Diagonal(sc_.to_4d()))
            s_ = P(l + "Foot") - P(l + "Leg"); f_ = P(l + "ToeBase") - P(l + "Foot")
            return -(math.degrees(s_.angle(f_)) - A0_3D[l])
        tz = aplicar(w)
        if -18.0 <= tz <= 33.0: return tz
        lo, hi = 0.0, w
        for _ in range(30):
            m = 0.5 * (lo + hi)
            if -18.0 <= aplicar(m) <= 33.0: lo = m
            else: hi = m
        return aplicar(lo)

    def dedos_no_chao(l, w):
        """Na saída e no pouso (w entre 0 e 1) a base desfaz a dobra dos dedos da guarda (×(1−w)) e a ponta entra no chão:
        perto do chão os dedos ficam no máximo na horizontal (nunca apontando para baixo), dobra ≤ 40° no metatarso."""
        if not (0.0 < w < 1.0) or P(l + "ToeBase").z > 0.06: return 0.0
        from mathutils import Matrix, Quaternion
        Wm, setW = g["Wm"], g["setW"]
        bt = G.data.bones[l + "ToeBase"]; Mw = G.matrix_world.to_3x3().normalized()
        d_local = bt.matrix_local.to_3x3().normalized().inverted() @ (Mw.inverted() @ F)    # frente dos dedos no repouso
        Mt = Wm(l + "ToeBase"); R = Mt.to_3x3().normalized(); d = R @ d_local
        if d.z >= -0.005: return 0.0
        h = Vector((d.x, d.y, 0.0)).normalized(); q = d.rotation_difference(h)
        bf = G.data.bones[l + "Foot"]
        r0 = (bf.matrix_local.to_3x3().normalized().inverted() @ bt.matrix_local.to_3x3().normalized()).to_quaternion()
        def aplicar(x):
            qx = Quaternion().slerp(q, x)
            Rn = (qx.to_matrix() @ R).to_4x4(); Rn.translation = Mt.translation; setW(l + "ToeBase", Rn @ Matrix.Diagonal(Mt.to_scale().to_4d()))
            rl = (Wm(l + "Foot").to_3x3().normalized().inverted() @ Wm(l + "ToeBase").to_3x3().normalized()).to_quaternion()
            a_ = math.degrees(r0.rotation_difference(rl).angle); return 360 - a_ if a_ > 180 else a_
        if aplicar(1.0) <= 38.0: return math.degrees(q.angle)
        lo, hi = 0.0, 1.0                                  # dobra do dedo no máximo 38° (lei: ≤ 40°)
        for _ in range(30):
            m = 0.5 * (lo + hi)
            if aplicar(m) <= 38.0: lo = m
            else: hi = m
        aplicar(lo); return math.degrees(q.angle) * lo

elif GOLPE == "joelhada":
    # joelhada com o joelho de TRÁS (direito): o peso passa para a perna da frente (sobe na ponta do pé), o quadril empurra
    # e gira, o joelho sobe com tudo à frente/cima (costelas/peito do adversário), canela dobrada para trás, pé apontado
    # para baixo; recolhe e pousa na guarda. Mãos no queixo (regra aprovada).
    N = 24
    C = dict(
        hf=[(0, 0.0), (4, 0.04), (9, 0.20), (12, 0.18), (17, 0.05), (23, 0.0)],
        hl=[(0, 0.0), (4, 0.03), (9, 0.05), (13, 0.04), (19, 0.01), (23, 0.0)],
        hz=[(0, 0.0), (4, 0.03), (9, 0.15), (13, 0.14), (18, 0.02), (23, 0.0)],   # sobe na ponta do pé de apoio
        gq=[(0, 0.0), (4, -4.0), (9, 25.0), (13, 20.0), (19, 3.0), (23, 0.0)],
        gs=[(0, 0.0), (4, -4.0), (9, 10.0), (13, 8.0), (19, 1.0), (23, 0.0)],
        inc=[(0, 0.0), (4, 3.0), (9, -24.0), (13, -19.0), (19, -2.0), (23, 0.0)],
    )
    PES = {"Left": dict(p=[(0, 0.0), (4, 6.0), (9, 24.0), (13, 21.0), (19, 5.0), (23, 0.0)],
                        y=[(0, 0.0), (4, 0.0), (9, 20.0), (13, 18.0), (19, 3.0), (23, 0.0)])}
    CHUTE = {"Right": dict(w=[(0, 0.0), (5, 1.0), (18, 1.0), (23, 0.0)], rel="virilha",
                           # tornozelo em relação à virilha: o joelho sobe à frente/cima e a canela fica dobrada para trás
                           traj=[(5, Vector((-0.12, 0.0, -0.44))), (7, Vector((-0.06, 0.0, -0.26))), (9, Vector((0.19, 0.0, -0.08))),
                                 (11, Vector((0.17, 0.0, -0.10))), (15, Vector((-0.04, 0.0, -0.30))), (18, Vector((-0.10, 0.0, -0.46)))],
                           polo=[(0, Vector((0.6, -0.05, 0.0))), (7, Vector((0.8, -0.12, 0.45))), (12, Vector((0.8, -0.12, 0.45))), (18, Vector((0.6, -0.05, 0.0))), (23, Vector((0.6, -0.05, 0.0)))],
                           ponta=[(0, 0.0), (5, 0.0), (8, 30.0), (14, 30.0), (18, 12.0), (21, 0.0), (23, 0.0)],
                           pe=[(0, 1.0), (16, 1.0), (20, 0.0), (23, 0.0)])}
    SOCO = {"Left": dict(w=[(0, 0.0), (5, 1.0), (16, 1.0), (21, 0.0), (23, 0.0)], rel="cabeca",
                         traj=[(0, Vector((0.17, 0.14, -0.05))), (23, Vector((0.17, 0.14, -0.05)))], polo=(0.08, 0.33, -0.50), palma=None),
            "Right": dict(w=[(0, 0.0), (5, 1.0), (16, 1.0), (21, 0.0), (23, 0.0)], rel="cabeca",
                          traj=[(0, Vector((0.17, 0.17, -0.05))), (23, Vector((0.17, 0.17, -0.05)))], polo=(0.08, 0.33, -0.50), palma=None)}
    CLAV = {"Left": [(0, 0.0), (5, 20.0), (16, 20.0), (21, 0.0), (23, 0.0)], "Right": [(0, 0.0), (5, 20.0), (16, 20.0), (21, 0.0), (23, 0.0)]}
    OLHAR = True; OLHAR_SUAVE = True; PUNHO_NOVO = True

elif GOLPE == "jabg":
    # jab da guarda APROVADA como golpe avulso (para o clique no Unity): mesma conta da guarda, fase do jab 34..51
    N = 18
    C = {}
    PES = {}; SOCO = {}
    JAB_FASE0 = 34

def canais(fr):
    X = {"fase": 0, "olhar": globals().get("OLHAR", False),
         "olhar_w": spline([(0, 0.0), (3, 1.0), (N - 5, 1.0), (N - 1, 0.0)], fr) if globals().get("OLHAR_SUAVE") else 1.0,
         "calc_max": globals().get("CALC_MAX", 75 if globals().get("JOELHO_FORA", 0.40) < 0.40 else 40), "punho_novo": globals().get("PUNHO_NOVO", False)}
    for k, kn in C.items(): X[k] = spline(kn, fr)
    if "JAB_FASE0" in globals(): X["jab_fase"] = JAB_FASE0 + fr
    if "CLAV" in globals(): X["clav"] = {l: spline(kn, fr) for l, kn in CLAV.items()}
    if "JF_GOLPE" in globals() and globals().get("JOELHO_FORA", 0.40) < 0.40: X["jf"] = spline(JF_GOLPE, fr)
    X["pe"] = {l: (spline(d.get("f", [(0, 0.0)]), fr), spline(d.get("l", [(0, 0.0)]), fr),
                   max(0.0, spline(d.get("z", [(0, 0.0)]), fr)), spline(d.get("p", [(0, 0.0)]), fr),
                   spline(d.get("y", [(0, 0.0)]), fr)) for l, d in PES.items()}
    return X

old = bpy.data.actions.get("kb_" + GOLPE)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new("kb_" + GOLPE); acao.use_fake_user = True; G.animation_data.action = None
quadros = []
for fr in range(N):
    X = canais(fr)
    pose(fr, X)                                           # 1ª passada: onde fica o ombro neste quadro
    X["braco"] = {}
    for l, s in SOCO.items():
        sh = P(l + "Arm"); w = spline(s["w"], fr)
        if "traj" in s:                                       # golpe em arco (gancho): trajetória da mão em relação ao ombro
            ref = P("Head") if s.get("rel") == "cabeca" else sh   # (07/10: mão que protege o rosto segue a CABEÇA)
            r = spline(s["traj"], fr); alvo = ref + F * r.x + fora_de(l) * r.y + U * r.z
            pf, pl_, pu = s["polo"]; polo = sh + F * pf + fora_de(l) * pl_ + U * pu
        else:
            alvo = sh + s["dir"].normalized() * ALC[l] * 1.02     # braço todo esticado, o punho passa do alvo
            polo = sh - U * 0.30 + fora_de(l) * 0.15
        X["braco"][l] = (w, alvo, s["palma"], polo)
        X.setdefault("punho_w", {})[l] = min(1.0, max(0.0, w))
    for l, kn in globals().get("GUARDA_SEGUE", {}).items():
        d = spline(kn, fr)
        polo_g = (P(l + "Arm") - U * 0.25 + fora_de(l) * 0.48 + F * 0.05) if globals().get("GS_POLO") else None   # cotovelo da guarda abre
        if d > 0.0005: X["braco"][l] = (1.0, P(l + "Hand") + F * d + fora_de(l) * d * globals().get("GS_FORA", 0.0), None, polo_g)   # (direto: também para fora do rosto)
    S_ = (L - F * L.dot(F)).normalized()
    X["chute"] = {}
    for l, c in globals().get("CHUTE", {}).items():
        t = spline(c["traj"], min(max(fr, c["traj"][0][0]), c["traj"][-1][0])); q = spline(c["polo"], fr); vir = P(l + "UpLeg")
        if GOLPE == "pisao_chao" and t.x >= X_ALVO: t.z = max(t.z, Z_ANK)    # (pisão: a sola nunca entra no alvo)
        alvo_c = (vir + F * t.x + S_ * t.y + U * t.z) if c.get("rel") == "virilha" else (O + F * t.x + S_ * t.y + U * (t.z - O.z))
        X["chute"][l] = (min(1.0, max(0.0, spline(c["w"], fr))), alvo_c,
                         vir + F * q.x + S_ * q.y + U * q.z, spline(c["ponta"], fr),
                         min(1.0, max(0.0, spline(c["pe"], fr))) if "pe" in c else None)
    _info = pose(fr, X)
    if GOLPE == "pisao_chao":
        _tz = achatar_pe("Right", min(1.0, max(0.0, spline(CHAPA, fr))))
        if _tz is not None: print("  q%d pisão: sola chapada, tornozelo %+.1f°" % (fr, _tz))
        _dd = dedos_no_chao("Right", spline(CHUTE["Right"]["w"], fr))
        if _dd: print("  q%d pisão: dedos voltaram %.1f° (horizontal no chão)" % (fr, _dd))
    if X["chute"]: print("  q%d chute: erro do tornozelo %s" % (fr, {l: _info[l][2] for l in X["chute"]}))
    quadros.append({pb.name: pb.matrix_basis.copy() for pb in G.pose.bones})
G.animation_data.action = acao
for fr, q in enumerate(quadros):
    for pb in G.pose.bones:
        if pb.name.endswith("Bind") and "ForeArmTwist" not in pb.name: continue   # (torção do antebraço é animada)
        pb.matrix_basis = q[pb.name]
        pb.keyframe_insert("location", frame=fr)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=fr)
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print("kb_" + GOLPE, N, "quadros | alcance do braço", {l: round(v, 3) for l, v in ALC.items()})
