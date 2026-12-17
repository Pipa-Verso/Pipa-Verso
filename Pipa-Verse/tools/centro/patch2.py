# Junta novas_funcoes.py e texturas_arvores.py no gerador (substitui predio_comum..torre, malha_escada_mao e planta_arvore)
import re
P = r"D:\Pipa Verse\Pipa-Verse\tools\centro"
g = open(P + r"\gerar_centro_blender.py", encoding="utf-8").read()
nf = open(P + r"\novas_funcoes.py", encoding="utf-8").read()
ta = open(P + r"\texturas_arvores.py", encoding="utf-8").read()
open(P + r"\gerar_centro_blender_antes_patch2.py", "w", encoding="utf-8").write(g)

def corta(s, ini, fim):
    a = s.index(ini); b = s.index(fim, a)
    return s[:a], s[b:]
# 1) predio_comum .. torre  -> novas funções
a, b = corta(g, "def predio_comum(", "def etapa_postes(")
g = a + nf + "\n" + b
# 2) malha_escada_mao antiga sai (a nova está em novas_funcoes)
a, b = corta(g, "# Escada de agarrar = malha da referência EscadaMao_4089", "# ---------------------------------------------------------------- materiais")
g = a + b
# 3) planta_arvore antiga sai; entra o bloco de árvores + texturas antes de "# ---- prédios"
a, b = corta(g, "ARV_N = [0]\ndef planta_arvore(", "def etapa_arvores():")
g = a + ta + "\n" + b
# 4) materiais novos
g = g.replace('''    M["cinza_torre"] = mat("Parede_torre_cinza", hexc("#b7b3aa"), 0.85)''', '''    M["cinza_torre"] = mat("Parede_torre_cinza", hexc("#b7b3aa"), 0.85)
    M["vidro_transp"] = mat("Vidro_vitrine_transp", hexc("#bcd6e6"), 0.05, 0.0, 0.22)
    M["piso_madeira"] = mat("Piso_madeira", hexc("#9a6a43"), 0.6)
    M["piso_porcelanato"] = mat("Piso_porcelanato", hexc("#e8e5df"), 0.3)
    M["piso_xadrez"] = mat("Piso_xadrez", hexc("#d0c4bb"), 0.5)
    M["piso_cimento"] = mat("Piso_cimento", hexc("#9c9a94"), 0.8)
    M["tatame"] = mat("Tatame", hexc("#3f7d4e"), 0.9)''')
# 5) etapas novas
g = g.replace('''    {"limpar": etapa_limpar,''', '''    {"texturas": etapa_texturas, "ceu": etapa_ceu, "limpar": etapa_limpar,''')
# 6) limpar zera interiores e falhas de escada
g = g.replace("PALMAS.clear(); ARV_N[0] = 0;", "INT_FEITOS.clear(); ESC_FALHAS.clear(); ESC_MAO.clear(); ARV_N[0] = 0;")
# 7) relatório de escadas
g = g.replace('''"escadas de agarrar:", len([o for o in bpy.data.objects if o.name.startswith("EscadaMao")]))''',
              '''"escadas de agarrar:", len([o for o in bpy.data.objects if o.name.startswith("EscadaMao") and o.parent]), "sem lugar p/ escada:", ESC_FALHAS, "interiores:", INT_FEITOS)''')
open(P + r"\gerar_centro_blender.py", "w", encoding="utf-8").write(g)
print("ok", g.count("def predio_comum"), g.count("def malha_escada_mao"), g.count("def planta_arvore"), g.count("def torre("))
