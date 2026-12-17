# [05/10/2026] Exporta SO o lago v2 (aprovado) para o Unity: Chao_lago, Chao_lago_margem, Chao_grama_cidade (materiais mudaram), Lago_agua,
# Riacho_agua, Pedras_lago -> tools/uniao/unity/lago.bin + lago.json (mesmo formato do cidade.*). Reusa as funcoes do exportar_reelo_unity.py.
import bpy, json, os, collections
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\uniao\exportar_reelo_unity.py", encoding="utf-8").read()
a = src.index("# ---------------- objetos"); b = src.index("# ---------------- malhas"); c = src.index("ordem = []")
g = {"__name__": "__lago__", "bpy": bpy}
exec(compile(src[:a], "exp_a", "exec"), g)
MAT_INFO = '''
mats_info = {}
def mat_info(m):
    if m.name not in mats_info: mats_info[m.name] = ler_material(m)
    return mats_info[m.name]
'''
exec(compile(MAT_INFO, "exp_m", "exec"), g)
exec(compile(src[b:c].replace('"cidade.bin"', '"lago.bin"'), "exp_b", "exec"), g)     # exportar_malha + fh
NOMES = ["Chao_grama_cidade", "Chao_lago", "Chao_lago_margem", "Lago_agua", "Riacho_agua", "Pedras_lago"]
saida = []
for n in NOMES:
    o = bpy.data.objects[n]
    if o.data.name not in g["malhas"]: g["malhas"][o.data.name] = g["exportar_malha"](o.data, o.data.name)
    saida.append({"n": n, "col": g["col_de"](o), "mw": g["unity_m"](o.matrix_world), "me": o.data.name})
g["fh"].close()
json.dump({"objetos": saida, "malhas": g["malhas"], "materiais": g["mats_info"], "imagens": g["imgs_out"]}, open(os.path.join(g["PASTA"], "lago.json"), "w", encoding="utf-8"))
print("lago exportado:", [(d["n"], g["malhas"][d["me"]]["nt"]) for d in saida], "materiais:", list(g["mats_info"]))
