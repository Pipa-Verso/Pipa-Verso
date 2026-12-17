# Junta terraços, vento/rotas/dados, busto e cesto no gerador
P = r"D:\Pipa Verse\Pipa-Verse\tools\centro"
g = open(P + r"\gerar_centro_blender.py", encoding="utf-8").read()
open(P + r"\gerar_centro_blender_antes_patch3.py", "w", encoding="utf-8").write(g)
t = open(P + r"\terracos.py", encoding="utf-8").read(); v = open(P + r"\vento_rotas.py", encoding="utf-8").read()
def rep(a, b):
    global g
    assert g.count(a) == 1, a[:60]; g = g.replace(a, b)
rep("def quadra_de(x, y):", t + "\n" + v + "\ndef quadra_de(x, y):")
rep('''    M["tatame"] = mat("Tatame", hexc("#3f7d4e"), 0.9)''', '''    M["tatame"] = mat("Tatame", hexc("#3f7d4e"), 0.9)
    M["degrau"] = mat("Degrau_concreto", hexc("#bfb8ab"), 0.9)
    M["rota"] = mat("Rota_travessia", hexc("#ff3b30"), 0.5)
    for k_, h_ in (("corredor", "#2f7bff"), ("abrigo", "#36c26b"), ("esquina", "#ff8a1f")):
        M["vento_" + k_] = mat("Vento_" + k_, hexc(h_), 0.5, 0.0, 0.25)''')
rep('''    {"texturas": etapa_texturas,''', '''    {"terracos": etapa_terracos, "vento": etapa_vento, "rotas": etapa_rotas, "dados": etapa_dados, "texturas": etapa_texturas,''')
rep("INT_FEITOS.clear(); ESC_FALHAS.clear();", "INT_FEITOS.clear(); ESC_FALHAS.clear(); TERRACOS.clear();")
# loja de roupas: 2 bustos; loja de pipas: cesto quadrado
rep('''        poe("espelho", 0.25, D * 0.25, 0.0, -math.pi / 2)''', '''        poe("espelho", 0.25, D * 0.25, 0.0, -math.pi / 2)
        poe("busto", 1.0, 0.9, 0.0); poe("busto", W - 1.0, 0.9, 0.0, 0.4)          # na vitrine''')
rep('''        poe("engradado_madeira", W - 0.6, D - 0.6); poe("engradado_madeira", W - 0.6, D - 0.6, 0.3)''', '''        poe("engradado_madeira", W - 0.6, D - 0.6); poe("engradado_madeira", W - 0.6, D - 0.6, 0.3)
        poe("cesto_quadrado", 0.6, D * 0.6); poe("cesto_quadrado", 0.6, D * 0.6 + 0.7)''')
# texturas para o degrau e o tecido
rep('''    "Piso_cimento": ("concreto", 2.0, True),''', '''    "Piso_cimento": ("concreto", 2.0, True), "Degrau_concreto": ("concreto", 1.0, True),''')
open(P + r"\gerar_centro_blender.py", "w", encoding="utf-8").write(g)
import ast; ast.parse(g); print("patch3 ok")
