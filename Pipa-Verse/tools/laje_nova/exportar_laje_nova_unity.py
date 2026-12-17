# [05/10/2026] Laje Nova corrigida -> Unity, direto da Laje_Nova.blend (sem abrir o Reelo_City.blend, que passa de 25 GB).
# Ordem do Eduardo: "Leve direto para o unity". Reusa as funções de tools/uniao/exportar_reelo_unity.py (mesmo formato do
# cidade.*), com o bairro deslocado como na união (Empty Bairro_LajeNova em (-10, 290, 0,25)) e SEM o que a união tirou
# (tools/uniao/run_ajuste.py: Morro_Norte e as árvores em cima dele; coleção "Collection" e bibliotecas excluídas).
# Saída: tools/uniao/unity/laje_nova.bin + laje_nova.json -> importar no Unity com tools/ue/rs/importar_laje_nova.cs.
import bpy, json, os, collections
from mathutils import Matrix
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\uniao\exportar_reelo_unity.py", encoding="utf-8").read()
a = src.index("# ---------------- objetos"); b = src.index("# ---------------- malhas"); c = src.index("ordem = []")
g = {"__name__": "__laje_nova__", "bpy": bpy}
exec(compile(src[:a], "exp_a", "exec"), g)
exec(compile('''
mats_info = {}
def mat_info(m):
    if m.name not in mats_info: mats_info[m.name] = ler_material(m)
    return mats_info[m.name]
''', "exp_m", "exec"), g)
exec(compile(src[b:c].replace('"cidade.bin"', '"laje_nova.bin"'), "exp_b", "exec"), g)     # exportar_malha + fh

OFF = Matrix.Translation((-10.0, 290.0, 0.25))
excl = g["excl"]
def fora(o):
    if o.name.split(".")[0] == "Morro_Norte": return True
    if any(c.name == "LN_Vegetacao" for c in o.users_collection):
        w = OFF @ o.matrix_world.translation
        if -136 <= w.x <= 116 and 361 <= w.y <= 421 and w.z > 11.5: return True
    return False
objs = [o for o in bpy.data.collections["Laje_Nova"].all_objects
        if o.library is None and o.type in ('MESH', 'EMPTY') and g["col_de"](o) not in excl and o.instance_collection is None
        and o.visible_get() and not fora(o)]
nomes = {o.name for o in objs}
modo = {}
for o in objs:
    modo[o.name] = "mesh" if (o.type == 'MESH' and len(o.data.polygons) > 0) else ("empty" if o.type == 'EMPTY' else "skip")
filhos = collections.defaultdict(list)
for o in objs: filhos[o.parent.name if (o.parent and o.parent.name in nomes) else None].append(o)
def util(o):
    return modo[o.name] == "mesh" or any(util(k) for k in filhos[o.name])
for o in objs:
    if modo[o.name] == "empty" and not util(o): modo[o.name] = "skip"
saida = [{"n": "Bairro_LajeNova", "p": None, "modo": "empty", "col": "Bairro_LajeNova", "mw": g["unity_m"](OFF), "props": {}}]
ordem = []
def bfs(o):
    ordem.append(o)
    for k in filhos[o.name]: bfs(k)
for o in filhos[None]: bfs(o)
malhas = g["malhas"]; tris = 0
for o in ordem:
    m = modo[o.name]
    if m == "skip": continue
    pai = o.parent.name if (o.parent and modo.get(o.parent.name, "skip") != "skip") else "Bairro_LajeNova"
    d = {"n": o.name, "p": pai, "modo": m, "col": g["col_de"](o), "mw": g["unity_m"](OFF @ o.matrix_world),
         "props": {k: (o[k] if isinstance(o[k], (int, float, str)) else str(o[k])) for k in o.keys() if not k.startswith("_")}}
    if m == "mesh":
        if o.data.name not in malhas:
            malhas[o.data.name] = g["exportar_malha"](o.data, o.data.name); tris += malhas[o.data.name]["nt"]
        d["me"] = o.data.name
    saida.append(d)
g["fh"].close()
json.dump({"objetos": saida, "malhas": malhas, "materiais": g["mats_info"], "imagens": g["imgs_out"]},
          open(os.path.join(g["PASTA"], "laje_nova.json"), "w", encoding="utf-8"))
print("Laje Nova exportada:", len(saida), "objetos", dict(collections.Counter(d["modo"] for d in saida)), "malhas", len(malhas), "tris", tris,
      "materiais", len(g["mats_info"]), "| fora:", sum(1 for o in bpy.data.collections["Laje_Nova"].all_objects if fora(o)))
print("por coleção:", dict(collections.Counter(d["col"] for d in saida)))
