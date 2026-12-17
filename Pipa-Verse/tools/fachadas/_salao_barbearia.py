# 07/10 ~21h30: (1) salão de verdade da barbearia dentro do volume da casa (a face da frente da casa sai no Unity), visto pela
# porta e pela janela; (2) cabide atrás da camiseta na placa da Wear; (3) tudo que não é parede = ACM. Python comum.
import io

def ed(p, reps):
    s = io.open(p, encoding="utf-8").read()
    for a, b in reps:
        assert s.count(a) == 1, (p, a[:70]); s = s.replace(a, b)
    io.open(p, "w", encoding="utf-8").write(s)

def corta(p, a0, a1, novo=""):
    s = io.open(p, encoding="utf-8").read(); i = s.index(a0); j = s.index(a1, i); s = s[:i] + novo + s[j:]
    io.open(p, "w", encoding="utf-8").write(s)

# ---------------- lib: vitrine sem o "miolo" (quando atrás dela há um ambiente de verdade)
p = "fachadas_lib.py"; s = io.open(p, encoding="utf-8").read()
s = s.replace("m_luz, porta=1.6, modulo=1.25, lados=True):", "m_luz, porta=1.6, modulo=1.25, lados=True, interior=True):")
for a in ('    cx("Piso", x0, x1, yf, yv, 0.0, 0.05, m_piso)\n', '    cx("Fundo", x0, x1, yf, yf + 0.02, 0.05, alt - 0.08, m_fundo)\n',
          '    cx("Teto", x0, x1, yf, yv, alt - 0.08, alt, m_teto)\n', '    cx("Luz", x0 + 0.25, x1 - 0.25, yf + 0.18, yf + 0.3, alt - 0.1, alt - 0.08, m_luz)\n'):
    assert s.count(a) == 1, a; s = s.replace(a, "    if interior: " + a.lstrip())
a = "    ld = bpy.data.lights.get(f\"{nome}_Luz\") or bpy.data.lights.new(f\"{nome}_Luz\", 'AREA')\n"
assert s.count(a) == 1
i = s.index(a); j = s.index("    return g, yf + 0.02, yv - P", i)
bloco = s[i:j]
s = s[:i] + "    if interior:\n" + "".join("    " + l + "\n" for l in bloco.rstrip("\n").split("\n")) + s[j:]
io.open(p, "w", encoding="utf-8").write(s)

# ---------------- placa da Wear: cabide atrás da camiseta (camiseta vai de y 0 a −0,07; cabide em +0,03)
ed("placa_reelo_wear.py", [
    ('Vector((0, -0.04, 0.46)), Vector((0, -0.04, 0.62)), Vector((0.08, -0.04, 0.68)), Vector((0.06, -0.04, 0.58))', 'Vector((0, 0.03, 0.42)), Vector((0, 0.03, 0.62)), Vector((0.08, 0.03, 0.68)), Vector((0.06, 0.03, 0.58))'),
    ('Vector((-0.42, -0.08, 0.3)), Vector((0, -0.08, 0.46)), Vector((0.42, -0.08, 0.3))', 'Vector((-0.4, 0.03, 0.3)), Vector((0, 0.03, 0.44)), Vector((0.4, 0.03, 0.3))'),
    # arara do ícone: cabide de cada peça 2,5 cm atrás dela
    ('for i, x in enumerate((0.02, 0.19, 0.32, 0.45)):\n    L.curva_tubo(f"Arara_Cabide_{i}", col, ir, [Vector((x - 0.1, -0.13 - 0.035 * i, 1.22)), Vector((x, -0.13 - 0.035 * i, 1.26)), Vector((x + 0.1, -0.13 - 0.035 * i, 1.22))], 0.008, C["Madeira"])\n    L.curva_tubo(f"Arara_Gancho_{i}", col, ir, [Vector((x, -0.13 - 0.035 * i, 1.26)), Vector((x, -0.1, 1.31)), Vector((x + 0.03, -0.1, 1.29))], 0.006, C["MetalEsc"])',
     'for i, (x, yc) in enumerate(((0.02, -0.095), (0.19, -0.13), (0.32, -0.165), (0.45, -0.2))):\n    L.curva_tubo(f"Arara_Cabide_{i}", col, ir, [Vector((x - 0.1, yc, 1.22)), Vector((x, yc, 1.26)), Vector((x + 0.1, yc, 1.22))], 0.008, C["Madeira"])\n    L.curva_tubo(f"Arara_Gancho_{i}", col, ir, [Vector((x, yc, 1.26)), Vector((x, -0.1, 1.31)), Vector((x + 0.03, -0.1, 1.29))], 0.006, C["MetalEsc"])')])

# ---------------- barbearia
F = "fachada_barbearia.py"
ed(F, [('M["Creme"], LUZ, porta=0.91, lados=False)', 'M["Creme"], LUZ, porta=0.91, lados=False, interior=False)'),
       ('"_Porta", "_Vidros", "_Marquise", "_PortaSacada"))', '"_Porta", "_Vidros", "_Marquise", "_PortaSacada", "_Parede_Baixa"))')])
corta(F, 'pr = grupo("Salao_Por_Dentro")', "# ------------------------------------------------ janela de vidro")
corta(F, 'caixa("Salao_Janela_Fundo"', 'for i, x in enumerate((JX0, JX1 - 0.02)):')
corta(F, 'caixa("Salao_Janela_Piso"', "\nfor _o in bpy.data.objects:", '''caixa("Janela_Reveal_Base", JX0, JX1, YB, YF2, JZ0 - 0.02, JZ0, "Marinho", pai=jn)       # espessura da parede na janela
caixa("Janela_Reveal_Topo", JX0, JX1, YB, YF2, JZ1, JZ1 + 0.02, "Marinho", pai=jn)
caixa("Parede_Frente_SobrePorta", 39.15, 40.4, YF2, YF2 + 0.03, 2.26, 2.8, "Marinho", pai=pw)

# ------------------------------------------------ SALÃO de verdade (dentro do volume da casa; a face da frente da casa sai no Unity)
# Lógica de barbearia: entra-se na área de espera (sofá à esquerda de quem entra, mesinha, planta, TV); no fundo, na linha da
# porta, o expositor de produtos com o poste de barbeiro e a coroa em neon; do lado da janela, 3 bancadas de corte no fundo com
# espelho e cadeira de barbeiro virada para ele (da rua se vê as costas das cadeiras e o reflexo, como numa barbearia real).
M["Verde"] = L.mat("MAT_Barbearia_Verde", "#3f8f4a", 0.6); M["Couro"] = L.mat("MAT_Barbearia_Couro", "#b52a26", 0.3)
M["CouroPreto"] = L.mat("MAT_Barbearia_CouroPreto", "#1d1d22", 0.3); M["Cromo"] = L.mat("MAT_Barbearia_Cromo", "#d9dde2", 0.08, 1.0)
NEON = L.mat_luz("MAT_Barbearia_Neon", "#ff9a1c", 12.0); PAINEL = L.mat_luz("MAT_Barbearia_PainelLuz", "#fff4e0", 5.0)
sl = grupo("Salao_Interior")
RX0, RX1, RY0, RY1, RH = 35.75, 41.55, 51.3, 54.6, 2.75
def sx(n, a, b, c, d, e, f, m, bev=0.0): return caixa(f"Salao_{n}", a, b, c, d, e, f, m, bevel=bev, pai=sl)
# piso xadrez 40 cm (vai até debaixo da porta)
T = 0.4
for i in range(15):
    for k in range(10):
        a = RX0 + i * T; c = RY0 + k * T
        if a >= RX1: continue
        sx(f"Piso_{i}_{k}", a, min(a + T, RX1), c, min(c + T, 55.05), -0.01, 0.0, "Branco" if (i + k) % 2 == 0 else "Preto")
# paredes: lambri marinho até 1,1 m, friso dourado, creme em cima (parede = reboco; resto ACM)
for n, a, b, c, d in (("Parede_Fundo", RX0, RX1, RY0 - 0.05, RY0, ), ("Parede_Esq", RX1, RX1 + 0.05, RY0, RY1), ("Parede_Dir", RX0 - 0.05, RX0, RY0, RY1)):
    sx(n + "_Lambri", a, b, c, d, 0.0, 1.1, "Marinho"); sx(n + "_Alta", a, b, c, d, 1.1, RH, "Creme")
for n, a, b, c, d in (("Friso_Fundo", RX0, RX1, RY0, RY0 + 0.02), ("Friso_Esq", RX1 - 0.02, RX1, RY0, RY1), ("Friso_Dir", RX0, RX0 + 0.02, RY0, RY1)):
    sx(n, a, b, c, d, 1.08, 1.13, "Dourado")
# parede da frente por dentro (com os vãos da janela e da porta)
for n, a, b, z0, z1 in (("Frente_A", RX0, JX0, 0.0, RH), ("Frente_B", JX0, JX1, 0.0, JZ0 - 0.02), ("Frente_C", JX0, JX1, JZ1 + 0.02, RH),
                        ("Frente_D", JX1, 39.27, 0.0, RH), ("Frente_E", 39.27, 40.28, 2.14, RH), ("Frente_F", 40.28, RX1, 0.0, RH)):
    if z0 < 1.1: sx("Parede_" + n + "_Lambri", a, b, RY1, RY1 + 0.02, z0, min(z1, 1.1), "Marinho")
    if z1 > 1.1: sx("Parede_" + n + "_Alta", a, b, RY1, RY1 + 0.02, max(z0, 1.1), z1, "Creme")
sx("Teto", RX0, RX1, RY0, RY1, RH, RH + 0.03, "Creme")
for i, x in enumerate((37.3, 40.1)):
    sx(f"Painel_Luz_{i}", x - 0.6, x + 0.6, 52.3, 53.5, RH - 0.02, RH, "Creme").data.materials[0] = PAINEL
    lz = bpy.data.lights.get(f"Salao_Luz_{i}") or bpy.data.lights.new(f"Salao_Luz_{i}", 'AREA')
    lz.size = 1.2; lz.size_y = 1.2; lz.energy = 260.0; lz.color = (1.0, 0.95, 0.88)
    lo = bpy.data.objects.new(f"Salao_Luz_{i}", lz); col.objects.link(lo); lo.parent = sl; lo.location = (x, 52.9, RH - 0.05)
# bancadas de corte (fundo, lado da janela) + cadeiras de barbeiro viradas para o espelho
for i, x in enumerate((36.55, 37.75, 38.95)):
    sx(f"Bancada_{i}_Gaveteiro", x - 0.5, x + 0.5, RY0, RY0 + 0.45, 0.1, 0.8, "Marinho", 0.01)
    sx(f"Bancada_{i}_Tampo", x - 0.53, x + 0.53, RY0, RY0 + 0.48, 0.8, 0.85, "Dourado", 0.005)
    sx(f"Bancada_{i}_Espelho_Moldura", x - 0.45, x + 0.45, RY0, RY0 + 0.03, 1.15, 2.2, "Dourado", 0.01)
    sx(f"Bancada_{i}_Espelho", x - 0.41, x + 0.41, RY0 + 0.03, RY0 + 0.035, 1.19, 2.16, "Espelho")
    for k, (dx, c, h) in enumerate(((-0.35, "Azul", 0.18), (-0.25, "Branco", 0.14), (0.3, "Vermelho", 0.12))):
        L.cilindro(f"Salao_Bancada_{i}_Produto_{k}", col, sl, 0.035, h, (x + dx, RY0 + 0.25, 0.85 + h / 2), M[c], seg=12)
    cy = RY0 + 1.15           # cadeira: centro, virada para o espelho (−Y); encosto do lado da rua
    L.cilindro(f"Salao_Cadeira_{i}_Base", col, sl, 0.28, 0.04, (x, cy, 0.02), M["Cromo"], seg=24)
    L.cilindro(f"Salao_Cadeira_{i}_Coluna", col, sl, 0.06, 0.38, (x, cy, 0.23), M["Cromo"], seg=16)
    sx(f"Cadeira_{i}_Assento", x - 0.28, x + 0.28, cy - 0.27, cy + 0.25, 0.42, 0.58, "Couro", 0.04)
    sx(f"Cadeira_{i}_Encosto", x - 0.26, x + 0.26, cy + 0.2, cy + 0.32, 0.56, 1.2, "Couro", 0.04).rotation_euler = (math.radians(-10), 0, 0)
    sx(f"Cadeira_{i}_Cabeca", x - 0.13, x + 0.13, cy + 0.27, cy + 0.37, 1.22, 1.38, "CouroPreto", 0.03)
    for k, s in enumerate((-1, 1)):
        sx(f"Cadeira_{i}_Braco_{k}", x + s * 0.34 - 0.04, x + s * 0.34 + 0.04, cy - 0.22, cy + 0.2, 0.74, 0.8, "CouroPreto", 0.02)
        sx(f"Cadeira_{i}_Braco_Suporte_{k}", x + s * 0.34 - 0.015, x + s * 0.34 + 0.015, cy - 0.05, cy + 0.05, 0.56, 0.74, "Cromo")
    sx(f"Cadeira_{i}_Descanso_Pe", x - 0.2, x + 0.2, cy - 0.55, cy - 0.42, 0.16, 0.19, "Cromo", 0.01)
    sx(f"Cadeira_{i}_Descanso_Haste", x - 0.02, x + 0.02, cy - 0.45, cy - 0.25, 0.18, 0.44, "Cromo")
# fundo na linha da porta: expositor de produtos, poste de barbeiro e coroa em neon
sx("Expositor_Movel", 39.62, 41.35, RY0, RY0 + 0.4, 0.05, 0.9, "Marinho", 0.01)
sx("Expositor_Tampo", 39.6, 41.38, RY0, RY0 + 0.42, 0.9, 0.94, "Dourado", 0.005)
for k, z in enumerate((1.25, 1.6)):
    sx(f"Expositor_Prateleira_{k}", 39.65, 41.3, RY0, RY0 + 0.25, z, z + 0.03, "Madeira", 0.005)
    for q in range(7):
        L.cilindro(f"Salao_Expositor_Pote_{k}_{q}", col, sl, 0.04, 0.12, (39.8 + q * 0.24, RY0 + 0.13, z + 0.09), M[("Azul", "Branco", "Vermelho", "Dourado", "Preto")[(q + k) % 5]], seg=12)
coroa = [(-0.36, 0.0), (0.36, 0.0), (0.42, 0.36), (0.2, 0.16), (0.0, 0.44), (-0.2, 0.16), (-0.42, 0.36)]
neon = frente(L.poligono("Salao_Neon_Coroa", col, sl, [(px * 0.9, pz * 0.9) for px, pz in coroa], 0.03, (40.0, RY0 + 0.01, 2.0), NEON, bevel=0.005))
sx("Neon_Placa_Fundo", 39.5, 40.5, RY0, RY0 + 0.012, 1.9, 2.5, "Marinho")
L.cilindro("Salao_Poste_Barbeiro_Vidro", col, sl, 0.07, 0.6, (40.95, RY0 + 0.12, 2.15), M["Branco"], seg=16)
for k in range(4):
    sx(f"Poste_Barbeiro_Listra_{k}", 40.88, 41.02, RY0 + 0.045, RY0 + 0.195, 1.9 + k * 0.14, 1.95 + k * 0.14, "Vermelho" if k % 2 == 0 else "Azul").rotation_euler = (0, math.radians(-25), 0)
for k, z in enumerate((1.82, 2.48)):
    L.cilindro(f"Salao_Poste_Barbeiro_Tampa_{k}", col, sl, 0.085, 0.06, (40.95, RY0 + 0.12, z), M["Dourado"], seg=16)
# área de espera (entrando, à esquerda): sofá de couro preto, mesinha, planta, TV
sx("Sofa_Assento", 40.95, 41.5, 52.55, 54.15, 0.22, 0.45, "CouroPreto", 0.05)
sx("Sofa_Encosto", 41.32, 41.52, 52.55, 54.15, 0.45, 0.92, "CouroPreto", 0.05)
for k, y in enumerate((52.5, 54.1)):
    sx(f"Sofa_Braco_{k}", 40.95, 41.52, y, y + 0.12, 0.22, 0.62, "CouroPreto", 0.04)
for k, (a, b) in enumerate(((40.98, 41.08), (41.37, 41.47))):
    for q, (c, d) in enumerate(((52.6, 52.7), (54.0, 54.1))):
        sx(f"Sofa_Pe_{k}_{q}", a, b, c, d, 0.0, 0.22, "Cromo")
L.cilindro("Salao_Mesinha_Tampo", col, sl, 0.3, 0.03, (40.45, 53.35, 0.45), M["Preto"], seg=24)
L.cilindro("Salao_Mesinha_Pe", col, sl, 0.04, 0.44, (40.45, 53.35, 0.22), M["Dourado"], seg=12)
L.cilindro("Salao_Mesinha_Base", col, sl, 0.18, 0.02, (40.45, 53.35, 0.01), M["Dourado"], seg=20)
L.cilindro("Salao_Vaso", col, sl, 0.18, 0.45, (41.25, 54.4, 0.225), M["Marinho"], seg=16)
for k, (dx, dy, dz, r) in enumerate(((0, 0, 0.75, 0.26), (0.1, -0.08, 0.95, 0.18), (-0.09, 0.06, 0.9, 0.2))):
    bmq = __import__("bmesh").new(); __import__("bmesh").ops.create_icosphere(bmq, subdivisions=2, radius=r)
    me = bpy.data.meshes.new(f"Salao_Planta_{k}"); bmq.to_mesh(me); bmq.free()
    pl = L.ligar(bpy.data.objects.new(f"Salao_Planta_{k}", me), col, sl, M["Verde"]); pl.location = (41.25 + dx, 54.4 + dy, dz)
sx("TV_Tela", 41.5, 41.54, 52.85, 53.95, 1.45, 2.07, "Preto", 0.01)

''')
print("ok")
