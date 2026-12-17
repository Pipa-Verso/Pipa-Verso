# [05/10] Regrava SO texturas + materiais (cidade.json -> materiais_v2.json) com o nome de arquivo corrigido; nao mexe em malhas nem no .blend.
import bpy, json, os
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\uniao\exportar_reelo_unity.py", encoding="utf-8").read()
g = {"__name__": "__mat__", "bpy": bpy}
exec(compile(src[:src.index("# ---------------- objetos")], "exportar_reelo_unity.py", "exec"), g)
J = json.load(open(os.path.join(g["PASTA"], "cidade.json"), encoding="utf-8"))
out = {}
for nome in J["materiais"]:
    m = bpy.data.materials.get(nome)
    out[nome] = g["ler_material"](m) if m else J["materiais"][nome]
json.dump(out, open(os.path.join(g["PASTA"], "materiais_v2.json"), "w", encoding="utf-8"))
print("materiais:", len(out), "imagens:", len(g["imgs_out"]), "sujo:", bpy.data.is_dirty)
