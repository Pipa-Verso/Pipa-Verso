# P01 25/11 — simulação 1D (fora do Unity) da bike arrancando ENCOSTADA na face da plataforma (−x W8), com os passos do CSV
# v3_bike_plataforma_degraus_xn_W_8_lado de 26,696 a 27,220 s (v 0 → 1,54 m/s). Face a 0,56 m de altura (perfil s 0,25→0,50).
# Modelos da parada pela roda da frente (Pedalar B1):
#   V3 : SphereCast raio 0,8R; contato JÁ no início (distância 0) é descartado → o passo passa inteiro.
#   V8 : SphereCast raio R − 3 mm; o mesmo descarte (encostada com folga ≤ 3 mm o contato é de início).
#   V8c: + raio do centro da roda (alcance R + passo): passo ≤ distância − R − 5 mm, mesmo encostada.
import csv
R = 0.254
linhas = [l for l in csv.reader(open(r"D:\Pipa Verse\Pipa-Verse\tools\pedidos_2026-11-23\p01_skate_rampa\medidas\v3_bike_plataforma_degraus_xn_W_8_lado_quadros.csv", encoding="utf-8"), delimiter=";")][1:]
q = [(float(l[0]), float(l[1]), float(l[4])) for l in linhas if 26.69 <= float(l[0]) <= 27.23]
passos = [max(0.0, q[i + 1][1] - q[i][1]) for i in range(len(q) - 1)]       # quanto a bike QUERIA andar em cada quadro (o que andou de fato)
def rodar(modelo, folga0):
    g = folga0                                   # folga do pneu à face (m); a bike para a 5 mm na batida normal
    for p in passos:
        if modelo == "V3":   esfera = R * 0.8; folga_esfera = g + (R - esfera)
        elif modelo == "V8": esfera = R - 0.003; folga_esfera = g + 0.003
        else:                esfera = R - 0.003; folga_esfera = g + 0.003
        permitido = p
        if folga_esfera > 1e-6 and folga_esfera < p + 0.01: permitido = max(0.0, folga_esfera - 0.005)   # SphereCast acha (distância > 0)
        if modelo == "V8c" and g < p + 0.01: permitido = min(permitido, max(0.0, g - 0.005))                  # raio do centro: sempre acha
        if folga_esfera <= 1e-6: pass                                                                         # contato de início: descartado
        g -= permitido
    return g
print("passos do CSV (m):", " ".join(f"{p:.3f}" for p in passos), "| soma", round(sum(passos), 3))
for folga0 in (0.005, 0.0, -0.046):
    print(f"folga inicial do pneu {folga0*1000:+.0f} mm: " + " | ".join(f"{m}: pneu {rodar(m, folga0)*1000:+.0f} mm da face" for m in ("V3", "V8", "V8c")))
