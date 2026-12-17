# Troca as portas de aço (Pipas, Wear) e a porta de madeira (Barbearia) por vitrines de vidro transparente com a loja por
# dentro (pedido do Eduardo 07/10). Edita os geradores das fachadas (as versões *_APROVADA.py ficam intactas). Python comum.
import io

def troca(p, a0, a1, novo, reps=()):
    s = io.open(p, encoding="utf-8").read()
    i = s.index(a0); j = s.index(a1)
    s = s[:i] + novo + s[j:]
    for a, b in reps:
        assert s.count(a) == 1, (p, a[:50]); s = s.replace(a, b)
    io.open(p, "w", encoding="utf-8").write(s)

p = "fachadas_lib.py"; s = io.open(p, encoding="utf-8").read()
s = s.replace("    yf, yv = y_parede + 0.006, y_parede + prof", "    yf, yv = y_parede + 0.035, y_parede + prof      # fundo afastado da parede (nada coplanar com a porta antiga)")
io.open(p, "w", encoding="utf-8").write(s)

CTX = '''for _o in bpy.data.objects:             # porta antiga só em arame no contexto (no Unity ela some atrás da vitrine)
    if _o.name.endswith(("_PortaAco", "G124_Porta")): _o.display_type = 'WIRE'
'''

# ---------------- Reelo Pipas
troca("fachada_reelo_pipas.py", "# ------------------------------------------------ porta de aço pintada", "mp = grupo(\"Moldura_Porta\")",
'''# ------------------------------------------------ vitrine de vidro transparente no lugar da porta de aço, com a loja por dentro
VID = L.mat_vidro("MAT_ReeloPipas_Vidro"); LUZ = L.mat_luz("MAT_ReeloPipas_Luz")
M["Aluminio"] = L.mat("MAT_ReeloPipas_Aluminio", "#c9ced3", 0.3, 0.9); M["Piso"] = L.mat("MAT_ReeloPipas_Piso", "#d8cfc0", 0.5)
M["Fundo"] = L.mat("MAT_ReeloPipas_FundoLoja", "#bfe6fb", 0.85)
vt, YF, YV = L.vitrine("Vitrine_Vidro", col, fa, 22.2, 29.8, 55.0, 0.6, 2.28, M["Aluminio"], VID, M["Piso"], M["Fundo"], M["Branco"], LUZ, porta=1.7)
pr = grupo("Loja_Produtos")
for i, (cx_, cz, s, c1, c2) in enumerate(((22.9, 1.55, 0.3, "Vermelho", "Amarelo"), (24.0, 1.75, 0.36, "Azul", "Laranja"), (27.9, 1.75, 0.36, "Verde", "Amarelo"), (29.0, 1.5, 0.3, "Laranja", "Azul"))):
    for j, (tri, c) in enumerate((([(0, s * 1.3), (-s, 0), (0, 0)], c1), ([(0, s * 1.3), (0, 0), (s, 0)], c2), ([(-s, 0), (0, -s * 1.3), (0, 0)], c2), ([(0, 0), (0, -s * 1.3), (s, 0)], c1))):
        o = L.poligono(f"Loja_Pipa_{i}_{j}", col, pr, tri, 0.012, (cx_, YF + 0.03, cz), M[c], bevel=0.0); o.rotation_euler = (0, 0, math.radians(180))
    L.curva_tubo(f"Loja_Rabiola_{i}", col, pr, [Vector((cx_, YF + 0.05, cz - s * 1.3)), Vector((cx_ - 0.08, YF + 0.05, cz - s * 1.3 - 0.25)), Vector((cx_ + 0.06, YF + 0.05, cz - s * 1.3 - 0.5))], 0.012, M["Branco"], res=4)
for i, (a, b) in enumerate(((22.35, 24.85), (27.15, 29.65))):
    caixa(f"Loja_Prateleira_{i}", a, b, YF, YF + 0.3, 0.62, 0.66, "Madeira", bevel=0.005, pai=pr)
    caixa(f"Loja_Balcao_{i}", a, b, YF, YF + 0.3, 0.05, 0.4, "MadeiraEsc", bevel=0.008, pai=pr)
    for k in range(5):
        x = a + 0.25 + k * (b - a - 0.5) / 4
        L.cilindro(f"Loja_Carretel_{i}_{k}", col, pr, 0.08, 0.13, (x, YF + 0.15, 0.66 + 0.065), M["Linha"], seg=14)
        for q, dz in enumerate((-0.07, 0.07)):
            L.cilindro(f"Loja_Carretel_{i}_{k}_aba{q}", col, pr, 0.1, 0.015, (x, YF + 0.15, 0.725 + dz), M[("Laranja", "Azul", "Vermelho", "Verde", "Amarelo")[k]], seg=14)
    for k in range(4):
        x = a + 0.35 + k * (b - a - 0.7) / 3
        L.cilindro(f"Loja_Rolo_Linha_{i}_{k}", col, pr, 0.07, 0.16, (x, YF + 0.15, 0.48), M[("Branco", "Vermelho", "Amarelo", "Azul")[k]], rot=(0, math.radians(90), 0), seg=12)
''' + CTX, reps=[("X0, X1, Y = 28.95, 30.15, 55.75", "X0, X1, Y = 28.95, 30.15, 56.2")])

# ---------------- Reelo Wear
troca("fachada_reelo_wear.py", "# ------------------------------------------------ porta de aço com mural", "mp = grupo(\"Moldura_Porta\")",
'''# ------------------------------------------------ vitrine de vidro transparente no lugar da porta de aço, com a loja por dentro
VID = L.mat_vidro("MAT_ReeloWear_Vidro"); LUZ = L.mat_luz("MAT_ReeloWear_Luz")
M["Aluminio"] = L.mat("MAT_ReeloWear_Aluminio", "#c9ced3", 0.3, 0.9); M["Piso"] = L.mat("MAT_ReeloWear_Piso", "#cfc8bd", 0.5)
M["Fundo"] = L.mat("MAT_ReeloWear_FundoLoja", "#f4e3b5", 0.85)
vt, YF, YV = L.vitrine("Vitrine_Vidro", col, fa, 11.2, 18.8, 55.0, 0.6, 2.28, M["Aluminio"], VID, M["Piso"], M["Fundo"], M["Creme"], LUZ, porta=1.7)
pr = grupo("Loja_Produtos")
frente(L.poligono("Loja_Fundo_Faixa", col, pr, [(-3.7, 0.0), (3.7, 0.0), (3.7, 0.22), (-3.7, 0.22)], 0.01, (15.0, YF + 0.012, 1.95), M["Turquesa"], bevel=0.0))
for lado, (a, b) in enumerate(((11.45, 14.0), (16.0, 18.55))):
    L.cilindro(f"Loja_Arara_Barra_{lado}", col, pr, 0.015, b - a, ((a + b) / 2, YF + 0.25, 1.78), M["MetalEsc"], rot=(0, math.radians(90), 0), seg=8)
    for k, x in enumerate((a, b)):
        caixa(f"Loja_Arara_Suporte_{lado}_{k}", x - 0.015, x + 0.015, YF, YF + 0.26, 1.76, 1.8, "MetalEsc", pai=pr)
    roupas = [("Moletom", "Escuro", "MetalEsc"), ("Camiseta", "Creme", "Turquesa"), ("Camiseta", "Turquesa", "TurquesaEsc"), ("Camiseta", "AmareloEsc", "Laranja"), ("Moletom", "Turquesa", "TurquesaEsc"), ("Camiseta", "Escuro", "Amarelo")]
    n = 5
    for k in range(n):
        tipo, c, d = roupas[(k + lado * 2) % len(roupas)]; x = a + 0.3 + k * (b - a - 0.6) / (n - 1)
        if tipo == "Moletom":
            L.moletom(f"Loja_Moletom_{lado}_{k}", col, pr, (x, YF + 0.25, 1.72), M[c], M[d], M["Amarelo"], esc=0.95, rot=(0, 0, math.radians(180)))
        else:
            L.camiseta(f"Loja_Camiseta_{lado}_{k}", col, pr, (x, YF + 0.25, 1.72), M[c], M[d], esc=0.95, rot=(0, 0, math.radians(180)))
    caixa(f"Loja_Mesa_{lado}", a + 0.4, b - 0.4, YF + 0.05, YF + 0.45, 0.05, 0.6, "Madeira", bevel=0.008, pai=pr)
    for k in range(4):     # pilhas de camisetas dobradas na mesa
        x = a + 0.65 + k * (b - a - 1.3) / 3
        for q in range(3):
            caixa(f"Loja_Dobrada_{lado}_{k}_{q}", x - 0.16, x + 0.16, YF + 0.12, YF + 0.38, 0.6 + q * 0.035, 0.6 + q * 0.035 + 0.03, ("Creme", "Turquesa", "AmareloEsc", "Escuro")[(k + q) % 4], bevel=0.008, pai=pr)
''' + CTX, reps=[("X0, X1, Y = 17.2, 18.75, 55.8", "X0, X1, Y = 17.2, 18.75, 56.25")])

# ---------------- Barbearia
p = "fachada_barbearia.py"; s = io.open(p, encoding="utf-8").read()
a = "# ------------------------------------------------ calçada: cavalete"
assert s.count(a) == 1
s = s.replace(a, '''# ------------------------------------------------ porta de vidro transparente no lugar da porta de madeira, com o salão por dentro
VID = L.mat_vidro("MAT_Barbearia_Vidro"); LUZ = L.mat_luz("MAT_Barbearia_Luz")
M["Aluminio"] = L.mat("MAT_Barbearia_Aluminio", "#c9ced3", 0.3, 0.9); M["Espelho"] = L.mat("MAT_Barbearia_Espelho", "#e9eef2", 0.02, 1.0)
M["FundoLoja"] = L.mat("MAT_Barbearia_FundoLoja", "#5a3a26", 0.7)
vt, YF, YV = L.vitrine("Porta_Vidro", col, fa, 39.27, 40.28, 54.61, 0.48, 2.14, M["Aluminio"], VID, M["Preto"], M["FundoLoja"], M["Creme"], LUZ, porta=0.91, lados=True)
pr = grupo("Salao_Por_Dentro")
for i in range(4):          # piso xadrez preto e branco, a marca de toda barbearia
    for k in range(2):
        x = 39.3 + i * 0.24; y = YF + k * 0.2
        caixa(f"Piso_Xadrez_{i}_{k}", x, x + 0.24, y, y + 0.2, 0.05, 0.056, "Branco" if (i + k) % 2 == 0 else "Preto", pai=pr)
caixa("Espelho_Moldura", 39.38, 40.17, YF, YF + 0.025, 0.95, 1.85, "Dourado", bevel=0.01, pai=pr)
caixa("Espelho", 39.42, 40.13, YF + 0.025, YF + 0.03, 0.99, 1.81, "Espelho", pai=pr)
caixa("Bancada", 39.32, 40.23, YF, YF + 0.2, 0.75, 0.8, "Marinho", bevel=0.006, pai=pr)
for i, (x, c) in enumerate(((39.5, "Azul"), (39.62, "Vermelho"), (40.0, "Branco"))):
    L.cilindro(f"Bancada_Frasco_{i}", col, pr, 0.025, 0.12, (x, YF + 0.1, 0.86), M[c], seg=10)
''' + CTX + a)
io.open(p, "w", encoding="utf-8").write(s)
print("ok")
