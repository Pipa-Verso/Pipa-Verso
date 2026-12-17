# 11/11/2026 (agente 1E): simulação geométrica (sem Unity) do painel da Reelo Pipas, vista de frente (plano y,z do painel).
# Pipa quadrada (PipaDecorativa): topo da vareta +0,63·alt, ponta de baixo −0,50·alt, meia largura 0,42·alt; rabiola curta
# (escala 0,3) = 0,3 × 3,28 alturas descendo da ponta. Mede: rabiola inteira cabe (regra do PipaDecorativa.EspacoLivreEmbaixo),
# rabiola × silhueta de outra pipa, silhueta × silhueta, dentro do painel (z 51,71..54,45; y 0,95..2,65).
import sys
ALT = 0.442; TOPO, PONTA, MEIA = 0.63 * ALT, 0.5 * ALT, 0.42 * ALT
RAB = 0.3 * 3.28 * ALT; RAB_MEIA = float(sys.argv[1]) if len(sys.argv) > 1 else 0.03; FOLGA = 0.02
Z0, Z1, Y0, Y1 = 51.71, 54.45, 0.95, 2.65
LIN_Y = [1.30, 1.82, 2.34]
def antigo(l, c): return (LIN_Y[l], 51.98 + 0.55 * c)
def novo(l, c, passo=0.50): return (LIN_Y[l], 53.08 + (c - 2) * passo + (1 if l % 2 else -1) * passo / 4)
def avalia(f, nome):
    P = {(l, c): f(l, c) for l in range(3) for c in range(5)}
    falhas = 0; linhas = []
    for k, (y, z) in P.items():
        ponta = y - PONTA; livre = RAB + FOLGA
        for k2, (y2, z2) in P.items():   # regra do jogo (EspacoLivreEmbaixo): vizinha cujo centro está a ≤ meia+3 cm na horizontal
            if k2 == k: continue
            topo = y2 + TOPO
            if topo > ponta or abs(z2 - z) > MEIA + 0.03: continue
            livre = min(livre, ponta - topo - FOLGA)
        inteira = RAB <= livre
        cobre = [k2 for k2, (y2, z2) in P.items() if k2 != k and abs(z2 - z) < MEIA + RAB_MEIA and y2 - PONTA < ponta and y2 + TOPO > ponta - RAB]
        folga_lado = min([abs(z2 - z) - MEIA - RAB_MEIA for k2, (y2, z2) in P.items() if k2 != k and y2 + TOPO > ponta - RAB and y2 - PONTA < ponta] or [9])
        dentro = Z0 <= z - MEIA and z + MEIA <= Z1 and Y0 <= y - PONTA and y + TOPO <= Y1
        ok = inteira and not cobre and dentro; falhas += not ok
        linhas.append(f"  Painel_{k[0]}_{k[1]} y {y:.3f} z {z:.3f}: rabiola {'INTEIRA' if inteira else 'encurtada/sem (livre %.3f)' % livre} cobre {cobre} folga lateral rabiola-pipa {folga_lado*100:.1f} cm dentro {dentro}{'' if ok else '  <-- FALHA'}")
    sil = 0
    for k, (y, z) in P.items():
        for k2, (y2, z2) in P.items():
            if k < k2 and abs(z - z2) < 2 * MEIA and (y - PONTA < y2 + TOPO and y2 - PONTA < y + TOPO): sil += 1
    zs = [z for y, z in P.values()]
    print(f"{nome}: falhas {falhas}/15 | silhuetas sobrepostas {sil} | margem no painel z {min(zs) - MEIA - Z0:.3f} / {Z1 - max(zs) - MEIA:.3f} m | rabiola {RAB:.3f} m, meia largura suposta {RAB_MEIA}")
    print("\n".join(linhas))
avalia(antigo, "ANTES (5x3 alinhado, passo 0,55)")
avalia(novo, "NOVO (quincôncio, passo 0,50)")
