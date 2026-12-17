# Botoeira de chamada do elevador, do lado de fora (09/10/2026, Eduardo: "faltou os botões do lado de fora em todos os
# elevadores"). Placa de inox à DIREITA de quem olha a porta, botão redondo com anel aceso laranja e seta (↑ no térreo,
# ↓ no topo). Construída no referencial da parede: frente para +Y local, w = face da parede, z = altura a partir do piso.
import bpy, math
from mathutils import Vector

def botoeira(L, col, pai, nome, u, w, z, cima):
    m_inox = L.mat("Elev_Inox", "#dfe2e6", 0.32, 0.8)
    m_escuro = L.mat("Elev_Botao_Inox", "#b9bdc3", 0.22, 0.9)
    m_luz = L.mat_luz("Elev_Botao_Luz", "#ff9d45", 5.0)
    g = L.vazio(nome, col, pai, (u, w, z))
    L.caixa_bevel(nome + "_Placa", col, g, (0.12, 0.012, 0.28), (0, 0.006, 0), m_inox, bevel=0.004, seg=2)
    L.cilindro(nome + "_Anel", col, g, 0.034, 0.006, (0, 0.013, 0), m_luz, rot=(math.radians(90), 0, 0), seg=32)
    L.cilindro(nome + "_Botao", col, g, 0.027, 0.014, (0, 0.018, 0), m_escuro, rot=(math.radians(90), 0, 0), seg=32, bevel=0.003)
    pts = [(-0.011, -0.008), (0.011, -0.008), (0.0, 0.010)] if cima else [(-0.011, 0.008), (0.011, 0.008), (0.0, -0.010)]
    s = L.poligono(nome + "_Seta", col, g, pts, 0.003, (0, 0.0255, 0), m_luz, bevel=0.0)
    s.rotation_euler = (0, 0, math.pi)      # a lib extruda para −Y; a parede olha para +Y
    return g
