# Monta flinch.py a partir da cópia do reacoes.py (cambalear APROVADA): só acrescenta o ramo "flinch" e o giro do rosto.
p = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/flinch.py"
s = open(p, encoding="utf-8").read()

a = 'REACAO = globals().get("REACAO", "cambalear")'
assert s.count(a) == 1
s = s.replace(a, '''REACAO = globals().get("REACAO", "flinch")
# 16/10: cópia do reacoes.py (cambalear APROVADA) só para o FLINCH; o cambalear aprovado não é regenerado por aqui
if REACAO != "flinch": raise SystemExit("flinch.py só gera o flinch (cambalear aprovada: reacoes_cambalear_aprovada_fonte.py)")
if not bpy.data.filepath.endswith("golpes_genies_TODAS_GTA4_2026-10-16.blend"): raise SystemExit("só no golpes_genies_TODAS_GTA4_2026-10-16.blend")''')

a = 'if REACAO == "cambalear":'
assert s.count(a) == 1
s = s.replace(a, '''ROSTO = [(0, 0.0), (1, 0.0)]
if REACAO == "flinch":
    # FLINCH DE QUEM LEVA ESBARRÃO (plateia da briga, LUT-24: 0,2-0,9 s virando o rosto). Referência: missbrian_3/cower_flinch do GTA IV
    # (36 q, 1,17 s): agacha rápido (pelve -11 cm, joelhos 22->65° até q9), mãos sobem protegendo o rosto (cotovelos 50->110°, ombros
    # 9->50°), tronco 12° p/ frente, corpo gira 13° p/ a direita; volta q9-35. Aqui: mesma ação q0-9, volta comprimida q9-26 (0,9 s no
    # total), pelve desce 7 cm (x0,81 e calcanhar), e o rosto vira p/ o lado oposto (30°) com o queixo recolhido.
    N = 27
    QF = [(0, 0.0), (3, -0.008), (6, -0.025), (9, -0.04), (12, -0.04), (19, -0.015), (26, 0.0)]
    HZ = [(0, HZ0), (3, HZ0 - 0.006), (5, HZ0 - 0.028), (9, HZ0 - 0.068), (11, HZ0 - 0.07), (18, HZ0 - 0.033), (26, HZ0)]
    INC = [(0, 0.0), (3, 2.0), (5, 6.0), (9, 12.0), (11, 12.0), (18, 5.0), (26, 0.0)]          # positivo = p/ frente
    GIRO = [(0, 0.0), (3, -2.0), (5, -5.0), (9, -12.0), (12, -12.0), (20, -4.0), (26, 0.0)]     # negativo = p/ a direita
    CAB = [(0, 0.0), (3, 6.0), (6, 14.0), (10, 16.0), (16, 8.0), (22, 2.0), (26, 0.0)]          # positivo = queixo p/ baixo
    ROSTO = [(0, 0.0), (2, -6.0), (4, -20.0), (7, -28.0), (11, -30.0), (18, -14.0), (23, -3.0), (26, 0.0)]   # rosto vira p/ a direita
    BAL = [(0, 0.0), (26, 0.0)]
    PROT = [(0, 0.0), (3, 0.15), (6, 0.7), (9, 1.0), (13, 1.0), (21, 0.15), (25, 0.0), (26, 0.0)]  # mãos protegem o rosto
    PES = {l: dict(f=[(0, 0.0), (26, 0.0)], lat=[(0, (LAT_PE if l == "Left" else -LAT_PE)), (26, (LAT_PE if l == "Left" else -LAT_PE))],
                   z=[(0, 0.0), (26, 0.0)], p=[(0, 0.0), (26, 0.0)]) for l in ("Left", "Right")}
elif REACAO == "cambalear":''')

a = '    rotW("Neck", Quaternion(EIXO, math.radians(-cab * 0.45))); rotW("Head", Quaternion(EIXO, math.radians(-cab * 0.55)))'
assert s.count(a) == 1
s = s.replace(a, a + '\n    _ro = spline(ROSTO, fr); rotW("Neck", Quaternion(U, math.radians(_ro * 0.4))); rotW("Head", Quaternion(U, math.radians(_ro * 0.6)))   # flinch: vira o rosto')

s = s.rstrip() + '\nbpy.ops.wm.save_mainfile(); print("salvo em", bpy.data.filepath)   # salva após cada geração\n'
open(p, "w", encoding="utf-8").write(s)
print("ok")
