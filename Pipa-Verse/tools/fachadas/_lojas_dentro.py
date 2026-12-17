# 07/10 ~21h50: Pipas e Wear com a mesma lógica da barbearia — vidro no alinhamento da parede e a LOJA DE VERDADE atrás
# (dentro do volume da casa; no Unity a face da frente da casa sai só no vão do vidro). Python comum.
import io

def troca(p, a0, a1, novo):
    s = io.open(p, encoding="utf-8").read(); i = s.index(a0); j = s.index(a1, i); s = s[:i] + novo + s[j:]
    io.open(p, "w", encoding="utf-8").write(s)

PIPAS = '''vt, YF, YV = L.vitrine("Vitrine_Vidro_Pipas", col, fa, 22.2, 29.8, 55.0, 0.1, 2.28, M["Aluminio"], VID, M["Piso"], M["Fundo"], M["Branco"], LUZ, porta=1.7, lados=False, interior=False)

# ------------------------------------------------ a LOJA por dentro (vê-se pelo vidro e pela porta)
# Lógica de loja de pipas: painel de madeira cheio de pipas na parede da esquerda de quem entra, estante de carretéis e linhas
# na da direita, ilha no meio com carretéis, no fundo a pipa grande da marca com a coroa e o caixa no canto (não na cara da
# porta); pipas penduradas no teto com rabiola.
lj = grupo("Loja_Interior")
RX0, RX1, RY0, RY1, RH = 20.2, 29.8, 51.2, 54.97, 3.0
def lx(n, a, b, c, d, e, f, m, bev=0.0): return caixa(f"Loja_{n}", a, b, c, d, e, f, m, bevel=bev, pai=lj)
lx("Piso", RX0, RX1, RY0, 55.1, -0.01, 0.0, "Piso")
for n, a, b, c, d in (("Fundo", RX0, RX1, RY0 - 0.05, RY0), ("Esq", RX1, RX1 + 0.05, RY0, RY1), ("Dir", RX0 - 0.05, RX0, RY0, RY1)):
    lx("Parede_" + n, a, b, c, d, 0.0, RH, "CeuParede")
lx("Parede_Frente_A", RX0, 22.2, RY1, RY1 + 0.02, 0.0, RH, "CeuParede")
lx("Parede_Frente_B", 22.2, RX1, RY1, RY1 + 0.02, 2.28, RH, "CeuParede")
for n, a, b, c, d in (("Fundo", RX0, RX1, RY0, RY0 + 0.012), ("Esq", RX1 - 0.012, RX1, RY0, RY1), ("Dir", RX0, RX0 + 0.012, RY0, RY1)):
    lx("Rodape_" + n, a, b, c, d, 0.0, 0.12, "Laranja"); lx("Faixa_" + n, a, b, c, d, 1.0, 1.06, "Amarelo")
lx("Teto", RX0, RX1, RY0, RY1 + 0.02, RH, RH + 0.03, "Branco")
for i, x in enumerate((22.6, 25.6, 28.4)):
    lx(f"Painel_Luz_{i}", x - 0.6, x + 0.6, 52.4, 53.6, RH - 0.02, RH, "Branco").data.materials[0] = LUZ
    lz = bpy.data.lights.get(f"Loja_Pipas_Luz_{i}") or bpy.data.lights.new(f"Loja_Pipas_Luz_{i}", 'AREA')
    lz.size = 1.2; lz.size_y = 1.2; lz.energy = 300.0; lz.color = (1.0, 0.96, 0.9)
    lo = bpy.data.objects.new(f"Loja_Pipas_Luz_{i}", lz); col.objects.link(lo); lo.parent = lj; lo.location = (x, 53.0, RH - 0.05)
CORES = [("Vermelho", "Amarelo"), ("Azul", "Laranja"), ("Verde", "Amarelo"), ("Laranja", "Azul"), ("Amarelo", "Vermelho")]
# parede da esquerda: painel de madeira com 3×5 pipas
lx("Painel_Pipas", RX1 - 0.03, RX1, 51.7, 54.45, 0.95, 2.65, "Madeira", 0.01)
for r, z in enumerate((1.3, 1.82, 2.34)):
    for c in range(5):
        c1, c2 = CORES[(r + c) % 5]
        L.pipa_losango(f"Loja_Pipa_Parede_{r}_{c}", col, lj, (RX1 - 0.035, 51.98 + c * 0.55, z), 0.17, M[c1], M[c2], rot=(0, 0, math.radians(-90)))
# parede da direita: estante de carretéis e rolos de linha
lx("Estante_Fundo", RX0, RX0 + 0.02, 52.35, 54.5, 0.0, 2.1, "Laranja")
for k, z in enumerate((0.3, 0.8, 1.3, 1.8)):
    lx(f"Estante_Prateleira_{k}", RX0, RX0 + 0.4, 52.35, 54.5, z, z + 0.03, "Madeira", 0.005)
for k, y in enumerate((52.35, 54.47)):
    lx(f"Estante_Lateral_{k}", RX0, RX0 + 0.4, y, y + 0.03, 0.0, 2.1, "Madeira", 0.005)
for k, z in enumerate((0.8, 1.3, 1.8)):
    for q in range(6):
        y = 52.55 + q * 0.33
        L.cilindro(f"Loja_Carretel_{k}_{q}", col, lj, 0.08, 0.13, (RX0 + 0.2, y, z + 0.03 + 0.08), M["Linha"], seg=14)
        for a, dz in enumerate((-0.07, 0.07)):
            L.cilindro(f"Loja_Carretel_{k}_{q}_aba{a}", col, lj, 0.1, 0.015, (RX0 + 0.2, y, z + 0.03 + 0.08 + dz), M[CORES[(k + q) % 5][a]], seg=14)
for q in range(8):
    L.cilindro(f"Loja_Rolo_{q}", col, lj, 0.07, 0.16, (RX0 + 0.2, 52.55 + q * 0.25, 0.33 + 0.07), M[("Branco", "Vermelho", "Amarelo", "Azul")[q % 4]], rot=(0, math.radians(90), 0), seg=12)
# fundo: pipa grande da marca, coroa e nuvens; caixa no canto direito do fundo
L.pipa_losango("Loja_Pipa_Logo", col, lj, (26.0, RY0 + 0.02, 1.75), 0.5, M["Vermelho"], M["Amarelo"], rot=(0, 0, math.pi), m_linha=M["Branco"])
coroa = [(-0.36, 0.0), (0.36, 0.0), (0.42, 0.36), (0.2, 0.16), (0.0, 0.44), (-0.2, 0.16), (-0.42, 0.36)]
L.poligono("Loja_Coroa_Fundo", col, lj, [(px * 0.7, pz * 0.7) for px, pz in coroa], 0.03, (26.0, RY0 + 0.02, 2.5), M["Amarelo"], bevel=0.004).rotation_euler = (0, 0, math.pi)
for i, (cx_, cz, rx, rz) in enumerate(((23.3, 2.3, 0.45, 0.16), (28.6, 2.45, 0.38, 0.14), (24.2, 1.4, 0.3, 0.11))):
    L.poligono(f"Loja_Nuvem_{i}", col, lj, [(rx * math.cos(2 * math.pi * k / 16), rz * math.sin(2 * math.pi * k / 16)) for k in range(16)], 0.015, (cx_, RY0 + 0.02, cz), M["Branco"], bevel=0.004).rotation_euler = (0, 0, math.pi)
lx("Caixa_Balcao", 20.75, 22.65, 51.45, 52.05, 0.0, 1.0, "Laranja", 0.01)
lx("Caixa_Tampo", 20.7, 22.7, 51.42, 52.08, 1.0, 1.05, "Madeira", 0.005)
lx("Caixa_Registradora", 21.5, 21.9, 51.6, 51.9, 1.05, 1.2, "Marinho", 0.01)
# ilha no meio (a 1,7 m da porta, fora do eixo de passagem não: o corredor fica dos dois lados)
lx("Ilha_Base", 25.35, 26.65, 52.6, 53.3, 0.0, 0.75, "Laranja", 0.01)
lx("Ilha_Tampo", 25.3, 26.7, 52.55, 53.35, 0.75, 0.8, "Madeira", 0.005)
for q in range(5):
    x = 25.5 + q * 0.25
    L.cilindro(f"Loja_Ilha_Carretel_{q}", col, lj, 0.08, 0.13, (x, 52.95, 0.8 + 0.08), M["Linha"], seg=14)
    for a, dz in enumerate((-0.07, 0.07)):
        L.cilindro(f"Loja_Ilha_Carretel_{q}_aba{a}", col, lj, 0.1, 0.015, (x, 52.95, 0.88 + dz), M[CORES[q % 5][a]], seg=14)
# pipas penduradas no teto (viradas para a rua), cada uma no seu fio
for i, (x, y, z, s) in enumerate(((22.9, 53.7, 2.35, 0.24), (24.3, 52.4, 2.45, 0.2), (27.7, 53.8, 2.3, 0.26), (28.9, 52.5, 2.5, 0.2), (26.0, 51.95, 2.6, 0.18))):
    c1, c2 = CORES[i % 5]
    L.pipa_losango(f"Loja_Pipa_Teto_{i}", col, lj, (x, y, z), s, M[c1], M[c2], rot=(0, 0, math.pi), m_linha=M["Branco"])
    L.curva_tubo(f"Loja_Pipa_Teto_{i}_Fio", col, lj, [Vector((x, y, z + s * 1.3)), Vector((x, y, RH))], 0.003, M["Linha"], res=1)

'''

WEAR = '''vt, YF, YV = L.vitrine("Vitrine_Vidro_Wear", col, fa, 11.2, 18.8, 55.0, 0.1, 2.28, M["Aluminio"], VID, M["Piso"], M["Fundo"], M["Creme"], LUZ, porta=1.7, lados=False, interior=False)

# ------------------------------------------------ a LOJA por dentro (vê-se pelo vidro e pela porta)
# Lógica de loja de streetwear: araras nas duas paredes com camisetas e moletons (de frente, inclinadas para a entrada) e
# prateleiras de dobradas embaixo; no fundo, parede grafite com o mural de bonés e a coroa em neon na linha da porta; provador
# com cortina num canto e caixa no outro; mesas de dobradas dos lados do corredor; piso de cimento queimado; trilho de luz.
M["Cinza"] = L.mat("MAT_ReeloWear_Cimento", "#8d9196", 0.4); M["Grafite"] = L.mat("MAT_ReeloWear_Grafite", "#2b2e35", 0.6)
NEON = L.mat_luz("MAT_ReeloWear_Neon", "#ffc12e", 10.0)
lj = grupo("Loja_Interior")
RX0, RX1, RY0, RY1, RH = 9.2, 18.8, 51.2, 54.97, 2.6
def lx(n, a, b, c, d, e, f, m, bev=0.0): return caixa(f"Loja_{n}", a, b, c, d, e, f, m, bevel=bev, pai=lj)
lx("Piso", RX0, RX1, RY0, 55.1, -0.01, 0.0, "Cinza")
lx("Parede_Fundo", RX0, RX1, RY0 - 0.05, RY0, 0.0, RH, "Grafite")
for n, a, b in (("Esq", RX1, RX1 + 0.05), ("Dir", RX0 - 0.05, RX0)):
    lx("Parede_" + n + "_Lambri", a, b, RY0, RY1, 0.0, 0.9, "Turquesa"); lx("Parede_" + n + "_Alta", a, b, RY0, RY1, 0.9, RH, "AmareloParede")
lx("Parede_Frente_A", RX0, 11.2, RY1, RY1 + 0.02, 0.0, RH, "AmareloParede")
lx("Parede_Frente_B", 11.2, RX1, RY1, RY1 + 0.02, 2.28, RH, "AmareloParede")
lx("Teto", RX0, RX1, RY0, RY1 + 0.02, RH, RH + 0.03, "Escuro")
for i, x in enumerate((12.0, 15.0, 18.0)):
    lx(f"Trilho_{i}", x - 0.02, x + 0.02, 51.6, 54.6, RH - 0.05, RH, "MetalEsc")
    for k in range(4):
        L.cilindro(f"Loja_Spot_{i}_{k}", col, lj, 0.04, 0.12, (x, 51.9 + k * 0.85, RH - 0.11), LUZ, seg=10)
    lz = bpy.data.lights.get(f"Loja_Wear_Luz_{i}") or bpy.data.lights.new(f"Loja_Wear_Luz_{i}", 'AREA')
    lz.size = 0.4; lz.size_y = 3.0; lz.energy = 260.0; lz.color = (1.0, 0.95, 0.88)
    lo = bpy.data.objects.new(f"Loja_Wear_Luz_{i}", lz); col.objects.link(lo); lo.parent = lj; lo.location = (x, 53.1, RH - 0.15)
ROUPAS = [("Camiseta", "Creme", "Turquesa"), ("Moletom", "Escuro", "MetalEsc"), ("Camiseta", "Turquesa", "TurquesaEsc"), ("Camiseta", "AmareloEsc", "Laranja"), ("Moletom", "Turquesa", "TurquesaEsc"), ("Camiseta", "Escuro", "Amarelo")]
# araras nas paredes laterais (face-out inclinadas 65° para a entrada) + prateleira de dobradas embaixo
for lado, (xw, sinal) in enumerate(((RX1, -1), (RX0, 1))):
    xb = xw + sinal * 0.32
    lx(f"Arara_Barra_{lado}", min(xw, xb) , max(xw, xb), 51.75, 51.77, 1.74, 1.77, "MetalEsc")
    L.cilindro(f"Loja_Arara_Barra_Long_{lado}", col, lj, 0.014, 2.6, (xb, 53.05, 1.76), M["MetalEsc"], rot=(math.radians(90), 0, 0), seg=8)
    for k, y in enumerate((51.76, 54.34)):
        lx(f"Arara_Suporte_{lado}_{k}", min(xw, xb), max(xw, xb), y - 0.01, y + 0.01, 1.73, 1.78, "MetalEsc")
    for q in range(6):
        tipo, c, d = ROUPAS[(q + lado * 3) % len(ROUPAS)]; y = 52.0 + q * 0.42
        rz = math.radians(sinal * 115)          # de frente para o meio da loja, inclinada 25° para a entrada
        if tipo == "Moletom":
            L.moletom(f"Loja_Moletom_{lado}_{q}", col, lj, (xb, y, 1.7), M[c], M[d], M["Amarelo"], esc=0.95, rot=(0, 0, rz))
        else:
            L.camiseta(f"Loja_Camiseta_{lado}_{q}", col, lj, (xb, y, 1.7), M[c], M[d], esc=0.95, rot=(0, 0, rz))
    xs = xw + sinal * 0.38
    lx(f"Prateleira_Dobradas_{lado}", min(xw, xs), max(xw, xs), 51.75, 54.35, 0.42, 0.46, "Madeira", 0.005)
    for q in range(6):
        y = 51.95 + q * 0.42
        for h in range(4):
            lx(f"Dobrada_Parede_{lado}_{q}_{h}", min(xw, xs) + 0.04, max(xw, xs) - 0.04, y - 0.15, y + 0.15, 0.46 + h * 0.035, 0.49 + h * 0.035, ("Creme", "Turquesa", "AmareloEsc", "Escuro")[(q + h) % 4], 0.006)
# fundo: mural de bonés 6×3 e coroa em neon na linha da porta
for r, z in enumerate((1.0, 1.38, 1.76)):
    for c in range(6):
        x = 13.5 + c * 0.42
        lx(f"Bone_Pino_{r}_{c}", x - 0.01, x + 0.01, RY0, RY0 + 0.1, z - 0.01, z + 0.01, "MetalEsc")
        cp, ab = (("Escuro", "Turquesa"), ("Turquesa", "Amarelo"), ("Amarelo", "Escuro"), ("Creme", "Turquesa"))[(r + c) % 4]
        L.bone(f"Loja_Bone_{r}_{c}", col, lj, (x, RY0 + 0.16, z - 0.05), M[cp], M[ab], rot=(0, 0, math.pi), r=0.1)
coroa = [(-0.36, 0.0), (0.36, 0.0), (0.42, 0.36), (0.2, 0.16), (0.0, 0.44), (-0.2, 0.16), (-0.42, 0.36)]
L.poligono("Loja_Neon_Coroa", col, lj, [(px * 0.8, pz * 0.8) for px, pz in coroa], 0.03, (15.0, RY0 + 0.02, 2.1), NEON, bevel=0.004).rotation_euler = (0, 0, math.pi)
# provador (fundo, lado direito de quem entra) com cortina turquesa em pregas
lx("Provador_Lateral", 10.55, 10.6, RY0, 52.5, 0.0, 2.3, "Grafite")
lx("Provador_Varao", RX0, 10.6, 52.47, 52.49, 2.2, 2.22, "MetalEsc")
for k in range(9):
    x = RX0 + 0.04 + k * 0.15
    lx(f"Provador_Cortina_{k}", x, x + 0.15, 52.42 + (0.04 if k % 2 else 0.0), 52.46 + (0.04 if k % 2 else 0.0), 0.12, 2.18, "Turquesa")
# caixa (fundo, lado esquerdo de quem entra)
lx("Caixa_Balcao", 16.75, 18.6, 51.45, 52.05, 0.0, 1.0, "Turquesa", 0.01)
lx("Caixa_Tampo", 16.7, 18.65, 51.42, 52.08, 1.0, 1.05, "Amarelo", 0.005)
lx("Caixa_Registradora", 17.5, 17.9, 51.6, 51.9, 1.05, 1.2, "Escuro", 0.01)
# mesas de dobradas dos dois lados do corredor da porta
for i, (a, b) in enumerate(((12.3, 13.8), (16.2, 17.7))):
    lx(f"Mesa_{i}", a, b, 52.8, 53.6, 0.0, 0.72, "Escuro", 0.01)
    lx(f"Mesa_{i}_Tampo", a - 0.03, b + 0.03, 52.77, 53.63, 0.72, 0.76, "Madeira", 0.005)
    for q in range(3):
        x = a + 0.28 + q * 0.47
        for h in range(4):
            lx(f"Mesa_{i}_Dobrada_{q}_{h}", x - 0.16, x + 0.16, 53.05, 53.35, 0.76 + h * 0.035, 0.79 + h * 0.035, ("Creme", "Turquesa", "AmareloEsc", "Escuro")[(q + h + i) % 4], 0.006)

'''

troca("fachada_reelo_pipas.py", 'vt, YF, YV = L.vitrine("Vitrine_Vidro_Pipas"', "for _o in bpy.data.objects:", PIPAS)
troca("fachada_reelo_wear.py", 'vt, YF, YV = L.vitrine("Vitrine_Vidro_Wear"', "for _o in bpy.data.objects:", WEAR)
p = "texturizar_fachadas.py"; s = io.open(p, encoding="utf-8").read()
a = 'on.startswith(("Pilar_", "Rodape_", "Escorrido_", "Laje_", "Parede_", "Faixa_", "Salao_Parede_"))'
assert s.count(a) == 1; s = s.replace(a, 'on.startswith(("Pilar_", "Rodape_", "Escorrido_", "Laje_", "Parede_", "Faixa_", "Salao_Parede_", "Loja_Parede_"))')
io.open(p, "w", encoding="utf-8").write(s)
print("ok")
