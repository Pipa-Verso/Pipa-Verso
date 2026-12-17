# Base das animações de BMX do Digo novo (11/10): medidas da BMX iguais às do jogador (bike_anim/*_bmx_APROVADA_fonte.py),
# no referencial da bike (origem no chão sob o pedivela, x = esquerda do Digo, −y = frente, z = cima).
import bpy, math
from mathutils import Vector, Matrix, Quaternion
import digo_lib as L_
from digo_lib import *

F = Vector((0, -1, 0)); U = Vector((0, 0, 1)); LV = Vector((1, 0, 0))
ESC = 1.00          # BMX do Digo = a BMX do jogo, tamanho real (Eduardo, 11/10: "a bike tem que ser maior")
MANOPLA = {"Left": Vector((0.206, -0.571, 0.920)) * ESC, "Right": Vector((-0.201, -0.571, 0.921)) * ESC}
R_MANOPLA = 0.0216 * ESC
CENTRO = Vector((0, 0.001, 0.2955)) * ESC; RAIO_PEDIVELA = 0.155 * ESC
EIXO0 = {"Left": Vector((0.116, -0.007, 0.140)) * ESC, "Right": Vector((-0.113, 0.009, 0.451)) * ESC}   # centro do pedal (θ = 0)
BB = Vector((0, 0.001, 0.2955)) * ESC; TOPO_TUBO = Vector((0, 0.10, 0.585)) * ESC; D_TUBO = (TOPO_TUBO - BB).normalized()
SELIM_TOPO_JOGADOR = (Vector((0, 0.06, 0.686)) + D_TUBO * (0.08 / D_TUBO.z)) * ESC                 # selim (subido 8 cm pelo tubo), escalado
PEDAL_TOPO = 0.0115 * ESC


RETO_PE = 20.0                          # o pé do Digo aponta 20° para fora no repouso: no pedal ele fica reto (Eduardo, 11/10)
QB = Quaternion()                       # inclinação da bike (em volta da linha das rodas, pela origem no chão)


def pedal(l, th):
    """centro do bloco do pedal do lado l com o pedivela em th (rad): esquerdo embaixo em 0, o de cima vai para a frente"""
    return QB @ (CENTRO + Matrix.Rotation(th, 3, 'X') @ (EIXO0[l] - CENTRO))


PE0 = {}


def _pe0():
    if not PE0:
        for l, _ in LADOS: PE0[l] = cab_rest(f"{l}ToeBase") - cab_rest(f"{l}Foot")


def ik_polo(L, alvo, polo):
    """IK de 2 ossos da perna com o joelho para o lado de `polo` (direção no mundo)"""
    bpy.context.view_layer.update()
    h = cab(f"{L}UpLeg"); a, b = L_.LEN[L]; v = alvo - h; d = min(v.length, (a + b) * 0.999); u = v.normalized()
    ca = (a * a + d * d - b * b) / (2 * a * d); sa = math.sqrt(max(0.0, 1 - ca * ca))
    f = polo - u * polo.dot(u); f.normalize()
    joelho = h + a * (ca * u + sa * f)
    lat = u.cross(f).normalized()
    ur = (cab_rest(f"{L}Foot") - cab_rest(f"{L}UpLeg")).normalized(); lat_r = ur.cross(FRENTE).normalized()
    orientar(f"{L}UpLeg", joelho - h, lat_r, lat); orientar(f"{L}Leg", (h + u * d) - joelho, lat_r, lat)
    return (v.length - (a + b)) if v.length > (a + b) * 0.999 else 0.0


def pe_no_pedal(L, th, polo, phi0=12.0, amp=8.0, ergue=0.0, phi_max=35.0):
    """pé no pedal; se a perna não alcança (bike grande para o Digo), a ponta desce até phi_max (lei: 35°) e o contato vai
    da bola para a PONTA do pé (como criança em bike grande); a ponta também sobe se o tornozelo passar de 18° p/ cima."""
    _pe0()
    t = th if L == "Left" else th + math.pi
    phi = phi0 + amp * math.cos(t)
    dedo = ponta_rest(f"{L}ToeBase") - cab_rest(f"{L}ToeBase")              # bola → ponta do pé (repouso)
    s = 0.0; falta = 0.0
    for _ in range(80):
        sx = 1 if L == "Left" else -1
        qf = QB @ Quaternion(LV, math.radians(phi)) @ Quaternion((0, 0, 1), math.radians(-RETO_PE * sx))   # calcanhar virado: pé reto no pedal
        contato = pedal(L, th) + (QB @ U) * (0.025 + ergue)
        bola = contato - (qf @ dedo) * s * 0.85                            # s=1: o pedal fica sob a ponta do pé
        tornozelo = bola - qf @ PE0[L]
        falta = ik_polo(L, tornozelo, polo)
        girar(f"{L}Foot", qf); girar(f"{L}ToeBase", qf if s > 0 else QB @ Quaternion((0, 0, 1), math.radians(-RETO_PE * sx))); bpy.context.view_layer.update()
        tg = tornozelo_graus(L)
        if tg < -18 and phi < 60: phi += 1.0; continue                       # ponta para cima demais: abaixa a ponta
        if tg > 34.0 and phi > 0: phi -= 1.0; s = min(1.0, s + 0.08); continue     # lei: no máximo 35° p/ baixo, medido no tornozelo
        if falta > 0.0005:
            if tg < 33.0 and phi < 60: phi += 1.5; continue
            if s < 1.0: s = min(1.0, s + 0.08); continue
        break
    return falta, tornozelo_graus(L), phi
