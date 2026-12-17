# 07/10 ~21h20: janela de vidro transparente na parede marinho da barbearia (entre a quina e o toldo) com o salão atrás;
# tirar a sacada da Wear (porta-sacada + guarda-corpo). Python comum.
import io

def corta(p, a0, a1, novo=""):
    s = io.open(p, encoding="utf-8").read(); i = s.index(a0); j = s.index(a1, i); s = s[:i] + novo + s[j:]
    io.open(p, "w", encoding="utf-8").write(s)

def ed(p, reps):
    s = io.open(p, encoding="utf-8").read()
    for a, b in reps:
        assert s.count(a) == 1, (p, a[:70]); s = s.replace(a, b)
    io.open(p, "w", encoding="utf-8").write(s)

# ---------------- Wear: sem sacada
s = io.open("fachada_reelo_wear.py", encoding="utf-8").read()
i = s.index("# guarda-corpo fino na porta-sacada"); j = s.index('    caixa(f"GC_Barra_{i}"', i); j = s.index("\n", j) + 1
s = s[:i] + s[j:]
io.open("fachada_reelo_wear.py", "w", encoding="utf-8").write(s)
for f in ("fachada_reelo_pipas.py", "fachada_reelo_wear.py", "fachada_barbearia.py"):
    ed(f, [('"_Porta", "_Vidros", "_Marquise"))', '"_Porta", "_Vidros", "_Marquise", "_PortaSacada"))')])

# ---------------- Barbearia: parede com o vão da janela + janela + salão por dentro
JX0, JX1, JZ0, JZ1 = 35.95, 38.15, 0.95, 2.45
corta("fachada_barbearia.py", "for i, (a, b) in enumerate(((35.6, 39.15), (40.4, 41.69))):", "for i, x in enumerate((35.6, 41.66)):",
f'''JX0, JX1, JZ0, JZ1 = {JX0}, {JX1}, {JZ0}, {JZ1}        # vão da janela de vidro (entre a quina e o toldo)
for i, (a, b, z0, z1) in enumerate(((35.6, JX0, 0.0, 2.8), (JX1, 39.15, 0.0, 2.8), (JX0, JX1, 0.0, JZ0), (JX0, JX1, JZ1, 2.8), (40.4, 41.69, 0.0, 2.8))):
    caixa(f"Parede_Frente_{{i}}", a, b, YF2, YF2 + 0.03, z0, z1, "Marinho", pai=pw)
for i, (a, b) in enumerate(((35.6, JX0), (JX1, 39.15), (40.4, 41.69))):
    caixa(f"Rodape_Filete_{{i}}", a, b, YF2 + 0.03, YF2 + 0.036, 1.12, 1.17, "Creme", pai=pw)
''')
ed("fachada_barbearia.py", [("for _o in bpy.data.objects:             # porta antiga",
'''# ------------------------------------------------ janela de vidro transparente com um pedaço do salão atrás
jn = grupo("Janela_Vidro_Barbearia")
YJ = YF2 + 0.015                                   # plano do vidro (no meio da espessura da parede nova)
for n, a, b, z0, z1 in (("Esq", JX0, JX0 + 0.05, JZ0, JZ1), ("Dir", JX1 - 0.05, JX1, JZ0, JZ1), ("Base", JX0, JX1, JZ0, JZ0 + 0.05),
                        ("Topo", JX0, JX1, JZ1 - 0.05, JZ1), ("Meio", (JX0 + JX1) / 2 - 0.025, (JX0 + JX1) / 2 + 0.025, JZ0, JZ1)):
    caixa(f"Janela_Caixilho_{n}", a, b, YF2 - 0.01, YF2 + 0.05, z0, z1, "Aluminio", pai=jn)
for k, (a, b) in enumerate(((JX0 + 0.05, (JX0 + JX1) / 2 - 0.025), ((JX0 + JX1) / 2 + 0.025, JX1 - 0.05))):
    caixa(f"Janela_Vidro_{k}", a, b, YJ - 0.006, YJ + 0.006, JZ0 + 0.05, JZ1 - 0.05, "Vidro" if "Vidro" in M else "Branco", pai=jn).data.materials[0] = VID
caixa("Janela_Peitoril", JX0 - 0.06, JX1 + 0.06, YF2, YF2 + 0.12, JZ0 - 0.05, JZ0, "Creme", bevel=0.01, pai=jn)
# salão por dentro (entre a parede da casa, y 54,61, e a parede nova): fundo de madeira, laterais, piso, teto e luz
YB = YP + 0.03
caixa("Salao_Janela_Fundo", JX0, JX1, YB, YB + 0.02, JZ0, JZ1, "FundoLoja", pai=jn)
for i, x in enumerate((JX0, JX1 - 0.02)):
    caixa(f"Salao_Janela_Lado_{i}", x, x + 0.02, YB, YF2, JZ0, JZ1, "Marinho", pai=jn)
caixa("Salao_Janela_Piso", JX0, JX1, YB, YF2, JZ0 - 0.02, JZ0, "Preto", pai=jn)
caixa("Salao_Janela_Teto", JX0, JX1, YB, YF2, JZ1, JZ1 + 0.02, "Creme", pai=jn)
caixa("Salao_Espelho_Moldura", 36.35, 37.25, YB + 0.02, YB + 0.045, 1.35, 2.25, "Dourado", bevel=0.01, pai=jn)
caixa("Salao_Espelho", 36.39, 37.21, YB + 0.045, YB + 0.05, 1.39, 2.21, "Espelho", pai=jn)
caixa("Salao_Prateleira", 36.1, 38.0, YB + 0.02, YB + 0.2, 1.2, 1.24, "Madeira", bevel=0.005, pai=jn)
for i, (x, c, h) in enumerate(((36.25, "Azul", 0.14), (36.4, "Vermelho", 0.1), (37.45, "Branco", 0.16), (37.6, "Dourado", 0.08), (37.8, "Azul", 0.12))):
    L.cilindro(f"Salao_Produto_{i}", col, jn, 0.03, h, (x, YB + 0.11, 1.24 + h / 2), M[c], seg=10)
caixa("Salao_Quadro_Cortes", 37.45, 37.95, YB + 0.02, YB + 0.035, 1.45, 2.1, "Creme", bevel=0.005, pai=jn)
for i in range(3):
    L.cilindro(f"Salao_Quadro_Cabeca_{i}", col, jn, 0.06, 0.012, (37.7, YB + 0.04, 1.95 - i * 0.2), M["Marinho"], rot=(1.5708, 0, 0), seg=12)
lz = bpy.data.lights.get("Janela_Barbearia_Luz") or bpy.data.lights.new("Janela_Barbearia_Luz", 'AREA')
lz.size = JX1 - JX0 - 0.2; lz.size_y = 0.25; lz.energy = 80.0; lz.color = (1.0, 0.93, 0.82)
lo = bpy.data.objects.new("Janela_Barbearia_Luz", lz); col.objects.link(lo); lo.parent = jn; lo.location = ((JX0 + JX1) / 2, (YB + YF2) / 2, JZ1 - 0.05)

for _o in bpy.data.objects:             # porta antiga''')])
print("ok")
