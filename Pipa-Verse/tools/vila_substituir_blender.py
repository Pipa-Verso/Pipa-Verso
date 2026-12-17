# Substitui a Vila do Alto (export antigo da cena Unity) no ReeloCity_Completo.blend pelo mapa novo 02_correcoes_0310.blend (05/10/2026).
# Apaga ReeloCity/ChaoIrregular/EscadasBlender e os visuais de EscadasLaje; mantem Colisao, Interiores e os colisores das escadas.
# Anexa as colecoes do mapa novo (sem Grama_antiga, Mata, Modelos_aberturas, objetos de runtime, Morro_anel) e pendura as raizes
# no Empty da Vila (-520, 0, 0). Salva como ReeloCity_Completo_vila_nova.blend. Roda via tools/bl.sh. Sem laços O(N^2).
import bpy, time, collections
from mathutils import Matrix, Vector
T0 = time.time()
ORIGEM = r"D:\Pipa Verse\Pipa-Verse\cenarios\novo_mapa\02_correcoes_0310.blend"
SAIDA = r"D:\Pipa Verse\Pipa-Verse\cenarios\ReeloCity_Completo_vila_nova.blend"
raiz = bpy.data.objects["00 Vila do Alto | arquitetura da demo"]; col_vila = bpy.data.collections["00 Vila do Alto | arquitetura da demo"]
filhos = collections.defaultdict(list)
for o in bpy.data.objects: filhos[o.parent].append(o)
def desc(o):
    out = []; fila = [o]
    while fila:
        x = fila.pop(); out.append(x); fila.extend(filhos[x])
    return out
# 1. apaga o visual antigo
apagar = []
for c in filhos[raiz]:
    if c.name in ("ReeloCity", "ChaoIrregular", "EscadasBlender"): apagar += desc(c)
    elif c.name == "EscadasLaje": apagar += [o for o in desc(c) if o.type == 'MESH']
n_ap = len(apagar); nomes_ap = {o.name for o in apagar}; sobram = [c.name for c in filhos[raiz] if c.name not in nomes_ap]
for o in apagar: bpy.data.objects.remove(o)
for me in list(bpy.data.meshes):
    if me.users == 0: bpy.data.meshes.remove(me)
print("apagados:", n_ap, "| sobram na Vila:", sobram, f"({time.time()-T0:.0f}s)")
# 2. anexa as colecoes do mapa novo
QUERO = ["Patamares_pedra", "Morro", "Mapa_ChaoIrregular", "Mapa_EscadasBlender", "Mapa_EscadasLaje", "Mapa_EscadasFerro", "Mapa_Vasos", "Mapa_ModelosCenario", "Casas", "Rua", "Fiacao"]
antes = set(bpy.data.objects.keys())
with bpy.data.libraries.load(ORIGEM, link=False) as (de, para):
    para.collections = [n for n in de.collections if n in QUERO]
novas = [c for c in para.collections if c is not None]
for c in novas: col_vila.children.link(c)
novos = [o for o in bpy.data.objects if o.name not in antes]
print("colecoes anexadas:", [c.name for c in novas], "objetos novos:", len(novos), f"({time.time()-T0:.0f}s)")
anel = bpy.data.objects.get("Morro_anel")
if anel and anel.name not in antes: bpy.data.objects.remove(anel); print("Morro_anel removido")
novos = [o for o in novos if o.name in bpy.data.objects and o.name != "Morro_anel"]
# 3. objetos anexados sem colecao (pais indiretos, ex. Cidade_original) entram na colecao da Vila; raizes penduradas no Empty
sem_col = [o for o in novos if not o.users_collection]
for o in sem_col: col_vila.objects.link(o)
raizes = [o for o in novos if o.parent is None]
for o in raizes: o.parent = raiz; o.matrix_parent_inverse = Matrix.Identity(4)
bpy.context.view_layer.update()
print("sem colecao ligados:", [o.name for o in sem_col][:10], "| raizes penduradas:", len(raizes), sorted(o.name for o in raizes)[:15])
for n in ("inst24_1_tri_pedra_fff4e0_1_1_n", "Morro_miolo"):
    b = bpy.data.objects.get(n)
    if b:
        pts = [b.matrix_world @ Vector(c) for c in b.bound_box]; print(n, "bb:", [round(min(p[i] for p in pts), 1) for i in range(3)], [round(max(p[i] for p in pts), 1) for i in range(3)])
print("objetos no arquivo:", len(bpy.data.objects), f"({time.time()-T0:.0f}s)")
bpy.ops.wm.save_as_mainfile(filepath=SAIDA, copy=False)
print("salvo", bpy.data.filepath, f"({time.time()-T0:.0f}s)")
