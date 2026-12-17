# Jaguar encara e rosna (vídeo do esturro): a partir do parado (jg_parado_a q0, patas plantadas, corpo parado):
# 0–18 q abaixa um pouco a cabeça e projeta o pescoço, orelhas deitam para trás; 18–100 q rosna: mandíbula abre com pulsos de
# rosnado, lábio de cima sobe mostrando os caninos, focinho franze, rabo chicoteia; 100–132 q volta ao parado. jg_encarar (132 q).
import bpy, math
from mathutils import Vector, Matrix, Quaternion
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\jg_deitar.py", encoding="utf-8").read())
T = 132; SG_OR = globals().get("SG_OR", 1)
JAW = globals().get("JAW", 30); LAB = globals().get("LAB", 25); LAT = globals().get("LAT", 12); NAR = globals().get("NAR", 6)
def env(f):   # 0 → 1 → 0
    return ss(f / 18) * (1 - ss((f - 100) / 32))
def rosna(f):
    return ss((f - 16) / 12) * (1 - ss((f - 96) / 14))
XH0 = None
def montar(f):
    neutro(); e = env(f); r = rosna(f); g_ = 2 * math.pi * f / 24
    pulso = 0.5 + 0.5 * math.sin(g_ * 3.2) ** 2                      # rosnado em pulsos (~3 por segundo)
    # pescoço projeta à frente e a cabeça abaixa um pouco (encarando)
    for n, k in (("Neck_M_010", -8), ("Neck1_M_011", -8), ("Head_M_013", -14)):
        girar_mundo(n, Quaternion(X, math.radians(k * e + 1.5 * r * math.sin(g_ * 3.2))), MW @ P[n].head)
    # eixo lateral = X do mundo (a cabeça só gira em X do mundo; o X do osso Head NÃO é lateral e entortava a boca)
    girar_mundo("Jaw_M_042", Quaternion(X, math.radians(JAW * r * (0.75 + 0.25 * pulso) + 2 * e)), MW @ P["Jaw_M_042"].head)
    for n in ("UpLip_L_057", "UpLip_R_059"):           # lábio de cima sobe igual dos dois lados
        girar_mundo(n, Quaternion(X, math.radians(-LAB * r)), MW @ P[n].head)
    for n in ("FrontLipSide_L_061", "FrontLipSide_R_063"):
        girar_mundo(n, Quaternion(X, math.radians(-LAT * r)), MW @ P[n].head)
    girar_mundo("Nose_M_0109", Quaternion(X, math.radians(-NAR * r)), MW @ P["Nose_M_0109"].head)
    for n, s_ in (("Ear1_L_0103", 1), ("Ear4_R_0106", -1)):     # orelhas deitadas para trás
        girar_mundo(n, Quaternion(mundo(n).to_3x3().col[0].normalized(), math.radians(SG_OR * 55 * e)), MW @ P[n].head)
    TAIL = ("Tail0_M_0208", "Tail7_M_0209", "Tail8_M_0210", "Tail9_M_0211", "Tail10_M_0212", "Tail11_M_0213", "Tail12_M_0214", "Tail13_M_0215", "Tail14_M_0216", "Tail15_M_0200", "Tail16_M_0218")
    for i, n in enumerate(TAIL):   # rabo chicoteia de um lado ao outro
        girar_mundo(n, Quaternion(Z, math.radians(7 * e * math.sin(g_ * 1.4 - 0.5 * i))))
    pass   # (sem pulso no peito: movia os ombros e as patas da frente deslizavam)
if globals().get("SO_TESTE"):
    montar(globals().get("FT", 60))
else:
    a = bpy.data.actions.get("jg_encarar")
    if a: bpy.data.actions.remove(a)
    ac = bpy.data.actions.new("jg_encarar"); arm.animation_data.action = ac
    for f in range(T + 1):
        montar(f)
        for pb in P: pb.keyframe_insert("rotation_quaternion", frame=f); pb.keyframe_insert("location", frame=f); pb.keyframe_insert("scale", frame=f)
    ac.use_fake_user = True; ac.use_frame_range = True; ac.frame_start = 0; ac.frame_end = T
    bpy.ops.wm.save_mainfile(); print("jg_encarar", T, "q")
