# Monta Reelo City: traz (append) cada bairro para o arquivo aberto, debaixo de um Empty "Bairro_<nome>" na posição da planta geral.
# Vila do Relo: só LIGADA (link) na origem, para referência visual; não é copiada nem exportada (no jogo ela já existe).
# Vars: MAPAS_A_TRAZER (lista de nomes) — roda um por vez para não estourar a memória.
import bpy, os
from mathutils import Matrix, Vector
R = r"D:\Pipa Verse\Pipa-Verse\cenarios\Mapa Relo City"
PLANTA = {   # nome: (arquivo, posição do centro local (x, y, z) no mundo, coleções fora, objetos fora)
    "Praca":    (r"Praça do vento\Praca_do_Vento.blend", (-390.0, 65.0, 0.0), {"Planta_tecnica_marcadores"}, set()),
    "LajeNova": (r"Laje nova\Laje_Nova.blend", (420.0, 123.5, 0.25), {"Collection"}, set()),
    "Centro":   (r"Centro\Centro_Reelo.blend", (31.82, 380.0, 0.0), {"Vento", "Rotas", "Luzes_interiores", "glTF_not_exported"}, {"Terreno_base"}),
    "Parque":   (r"Parque Solto\Parque_Solto.blend", (-400.0, 362.5, 0.0), set(), set()),
    "Arena":    (r"Arena Relo\Arena_Reelo.blend", (440.0, 460.0, 0.0), {"04_Fundo"}, set()),
}
BIBLIO = ("Biblioteca", "_Biblioteca", "Biblioteca_ref", "Biblioteca_assets")
sc = bpy.context.scene
raiz_cidade = bpy.data.collections.get("Reelo_City") or bpy.data.collections.new("Reelo_City")
if raiz_cidade.name not in sc.collection.children: sc.collection.children.link(raiz_cidade)

def trazer(nome):
    arq, pos, fora_cols, fora_obs = PLANTA[nome]
    if bpy.data.collections.get("Bairro_" + nome): print(nome, "já está no arquivo"); return
    with bpy.data.libraries.load(os.path.join(R, arq), link=False) as (src, dst):
        dst.scenes = list(src.scenes)[:1]
    cena = dst.scenes[0]
    alvo = bpy.data.collections.new("Bairro_" + nome); raiz_cidade.children.link(alvo)
    vl = cena.view_layers[0]
    excl = set()
    def anda(lc):
        if lc.exclude: excl.add(lc.collection.name)
        for k in lc.children: anda(k)
    anda(vl.layer_collection)
    tirar = set()
    for c in list(cena.collection.children):
        if c.name in fora_cols or c.name.split(".")[0] in fora_cols:
            tirar |= set(c.all_objects); continue
        alvo.children.link(c)
    # filhos de coleções removidas que estavam aninhadas (ex.: Centro > Vento)
    for c in list(alvo.children_recursive):
        if c.name.split(".")[0] in fora_cols:
            tirar |= set(c.all_objects)
            for p in [p for p in [alvo] + list(alvo.children_recursive) if c.name in p.children]: p.children.unlink(c)
    for o in list(cena.collection.objects):
        if o.type in ('CAMERA', 'LIGHT'): tirar.add(o)
        else: alvo.objects.link(o)
    for n in fora_obs:
        tirar |= {o for o in alvo.all_objects if o.name.split(".")[0] == n}
    tirados = len(tirar)
    if tirar: bpy.data.batch_remove(ids=list(tirar))           # uma limpeza só (remover um por um leva minutos num arquivo grande)
    # Empty de posição: todo objeto sem pai vira filho dele (sem inversa -> desloca pelo Empty)
    e = bpy.data.objects.new("Bairro_" + nome, None); e.empty_display_type = 'ARROWS'; e.empty_display_size = 20
    alvo.objects.link(e); e.location = pos
    n = 0
    for o in list(alvo.all_objects):
        if o is e or o.parent is not None: continue
        o.parent = e; o.matrix_parent_inverse = Matrix.Identity(4); n += 1
    bpy.data.scenes.remove(cena)
    # coleções que estavam excluídas (bibliotecas) continuam fora da vista
    def acha(lc, nomec):
        if lc.collection.name == nomec: return lc
        for k in lc.children:
            r = acha(k, nomec)
            if r: return r
    for c in alvo.children_recursive:
        base = c.name.split(".")[0]
        if base in excl or base in BIBLIO:
            lc = acha(bpy.context.view_layer.layer_collection, c.name)
            if lc: lc.exclude = True
    print(f"{nome}: {len(alvo.all_objects)} objetos, {n} raízes no Empty em {pos}; tirados {tirados}")

def ligar_vila():
    if bpy.data.collections.get("Bairro_Vila"): return
    p = os.path.join(R, r"Vila do Relo\Vila do Relo.blend")
    quer = ("Casas", "Rua", "Patamares_pedra", "Mapa_ChaoIrregular", "Fiacao", "Mapa_Vasos", "Mapa_EscadasBlender", "Mapa_ModelosCenario", "Quadra", "Campinho")
    with bpy.data.libraries.load(p, link=True) as (src, dst):
        dst.collections = [c for c in src.collections if c in quer]
        dst.objects = [o for o in src.objects if o == "Morro_miolo"]
    alvo = bpy.data.collections.new("Bairro_Vila"); raiz_cidade.children.link(alvo)
    for c in dst.collections:
        if c: alvo.children.link(c)
    for o in dst.objects:
        if o: alvo.objects.link(o)
    print("Vila ligada (referência, não exporta):", len(alvo.all_objects), "objetos")

for nome in globals().get("MAPAS_A_TRAZER", []):
    if nome == "Vila": ligar_vila()
    else: trazer(nome)
bpy.context.view_layer.update()
