# Lote 4 / filmar: traz para o TODAS o celular e a PEGADA aprovados (gesto_celular_APROVADA, 08/10) do gestos_genies (só leitura
# do arquivo, sem abrir outro Blender). Guarda os quatérnios dos dedos/polegar (quadro 0, lidos das CURVAS da ação) em
# lote4_pegada_celular.json e apaga a cópia da ação; o celular (vazio + malha filha) vira "Celular_filmar" (escondido).
import bpy, json
SRC = "D:/Pipa Verse/Pipa-Verse/Animacoes/Blender/gestos_genies_todos_aprovados_2026-10-09.blend"
OUT = "D:/Pipa Verse/Pipa-Verse/tools/animacao/moradores/lote4_pegada_celular.json"
for o in [o for o in bpy.data.objects if o.name.startswith("Celular_filmar")]:
    for c in list(o.children): bpy.data.objects.remove(c)
    bpy.data.objects.remove(o)
antes_a = set(bpy.data.actions); antes_o = set(bpy.data.objects)
with bpy.data.libraries.load(SRC, link=False) as (src, dst):
    nomes = list(src.objects)
    dst.actions = [n for n in src.actions if n == "gesto_celular_APROVADA"]
    dst.objects = [n for n in nomes if n == "Celular" or n.startswith(("Object_", "Opening_", "Sketchfab", "RootNode", "GLTF", "celular", "Celular."))]
    print("trazendo:", dst.objects)
novas = [a for a in bpy.data.actions if a not in antes_a]
a = next((x for x in novas if x.name.startswith("gesto_celular")), None)
print("ação copiada:", a.name if a else None)
def fcs(act):
    if hasattr(act, "fcurves") and len(act.fcurves): return list(act.fcurves)
    return [c for l in act.layers for s in l.strips for cb in s.channelbags for c in cb.fcurves]
peg = {}
for fc in fcs(a):
    dp = fc.data_path
    if not dp.endswith("rotation_quaternion") or 'pose.bones["RightHand' not in dp: continue
    nome = dp.split('"')[1]
    if nome[9:].rstrip("0123456789") not in ("Index", "Middle", "Ring", "Pinky", "Thumb"): continue
    peg.setdefault(nome, [1.0, 0.0, 0.0, 0.0])[fc.array_index] = fc.evaluate(0)
novos_o = [o for o in bpy.data.objects if o not in antes_o]
cel = next(o for o in novos_o if o.name.startswith("Celular"))
manter = {cel} | set(cel.children_recursive)
for o in novos_o:
    if o not in manter: bpy.data.objects.remove(o)
cel.name = "Celular_filmar"
for o in manter:
    if o.animation_data: o.animation_data_clear()
    if o.name not in bpy.context.scene.collection.all_objects: bpy.context.scene.collection.objects.link(o)
    o.hide_viewport = True; o.hide_render = True
cel.parent = None
for x in [x for x in bpy.data.actions if x not in antes_a]: bpy.data.actions.remove(x)
json.dump(peg, open(OUT, "w"), indent=1)
print("celular:", cel.name, cel.type, tuple(round(s, 4) for s in cel.scale), "filhos:", [(c.name, c.type, tuple(round(d, 3) for d in c.dimensions)) for c in cel.children_recursive])
print("pegada:", len(peg), {k: [round(x, 3) for x in v] for k, v in sorted(peg.items())[:3]})
