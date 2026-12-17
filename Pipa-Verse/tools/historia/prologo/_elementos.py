
# ======================================================================= ELEMENTOS DO EDUARDO (15/10/2026)
# "Elementos do quarto": cama de solteiro com abajur, cama de casal, cadeira, computador e guarda-roupa branco SUBSTITUEM
# os que eu tinha feito. Cada modelo é encaixado no chão, encostado na parede (2 cm de folga) e sem sobrepor nada.
import numpy as np
ELEM = r"D:\Pipa Verse\Pipa-Verse\cenarios\Elementos do quarto"


def remover(colec, prefixos):
    for o in list(bpy.data.collections[colec].all_objects):
        if o.name.split(".")[0] in prefixos or any(o.name.startswith(p) for p in prefixos if p.endswith("_")):
            bpy.data.objects.remove(o, do_unlink=True)


def importar_elemento(arq, colec, nome, escala, rot_z, ancora_local, destino):
    """Importa o .glb, aplica escala e giro, e põe o ponto `ancora_local` (coordenadas originais do modelo) em `destino`."""
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(ELEM, arq))
    novos = [o for o in bpy.data.objects if o not in antes]
    raiz = bpy.data.objects.new(nome, None)
    bpy.data.collections[colec].objects.link(raiz)
    for o in novos:
        for c in list(o.users_collection):
            c.objects.unlink(o)
        bpy.data.collections[colec].objects.link(o)
        if o.parent is None:
            o.parent = raiz
    raiz.scale = (escala, escala, escala)
    raiz.rotation_euler = (0, 0, math.radians(rot_z))
    a = Vector(ancora_local) * escala
    a.rotate(raiz.rotation_euler)
    raiz.location = Vector(destino) - a
    bpy.context.view_layer.update()
    return raiz, [o for o in novos if o.type == "MESH"]


def caixa_mundo(objs):
    P = []
    for o in objs:
        n = len(o.data.vertices)
        if not n:
            continue
        co = np.empty(n * 3); o.data.vertices.foreach_get("co", co); co = co.reshape(n, 3)
        M = np.array(o.matrix_world)
        P.append(co @ M[:3, :3].T + M[:3, 3])
    P = np.vstack(P)
    return P.min(0), P.max(0)


def sobreposicao(nome_a, a, nome_b, b, folga=0.0):
    (a0, a1), (b0, b1) = a, b
    inter = np.minimum(a1, b1) - np.maximum(a0, b0)
    if (inter > folga).all():
        return f"  SOBREPOSTO: {nome_a} × {nome_b} ({np.round(inter * 100, 1)} cm)"
    return None


# ------------------------------------------------------------------ CRIANÇA: cama de solteiro com criado-mudo e abajur
remover(C, ["Cama_Estrado", "Cama_Cabeceira", "Cama_Colchao", "Cama_Lencol", "Cama_Travesseiro"])
# modelo em cm: cama x −57..58, y −101..101 (cabeceira em +y), criado-mudo à esquerda da cabeceira
camaC, camaC_m = importar_elemento("cama de solteiro e abajur.glb", C, "Cama_Solteiro_Abajur", 0.01, 0,
                                   (57.73, 101.09, 0.0), (3.2 - 0.02, 2.56, 0.0))
mnC, mxC = caixa_mundo(camaC_m)
print("cama solteiro: caixa", np.round(mnC, 3), np.round(mxC, 3))

# ------------------------------------------------------------------ ADULTO: cama de casal, cadeira, computador, guarda-roupa
remover(A, ["Cama_Base", "Cama_Colchao", "Cama_Edredom", "Cama_Travesseiro0", "Cama_Travesseiro1",
            "Cadeira_Assento", "Cadeira_Encosto", "Cadeira_Coluna", "Notebook_Base", "Notebook_Tela", "Notebook_Brilho",
            "Armario", "Armario_Porta_Aberta"])
O_ = 6.0
# cabeceira encostada na parede da frente (y = 0), pé da cama virado para a escrivaninha (Eduardo, 15/10)
camaA, camaA_m = importar_elemento("Cama casal.glb", A, "Cama_Casal", 1.0, 180, (0.0, 1.987, 0.0), (O_ + 3.4 - 0.02, 0.02, 0.0))
# cadeira: encosto em +y no modelo → gira 180° para olhar a escrivaninha (que fica em +y)
ex, ey = O_ + 1.95, 3.8 - 0.35
cad, cad_m = importar_elemento("Cadeira.glb", A, "Cadeira_Escritorio", 1.0, 180, (0.32, 0.328, 0.0), (ex - 0.10, ey - 0.66, 0.0))
# computador em decímetros: torre + monitor + mouse em cima da escrivaninha (tampo z 0,77)
pc, pc_m = importar_elemento("Computador.glb", A, "Computador", 0.1, 0, (0.05, 0.43, -0.021), (ex - 0.05, ey + 0.02, 0.77))
# guarda-roupa branco no lugar do armário (puxadores para dentro do quarto, −y)
gr, gr_m = importar_elemento("guarda roupa branco.glb", A, "GuardaRoupa_Branco", 1.0, 0, (0.0, 0.272, 0.0), (O_ + 0.02 + 0.458, 3.8 - 0.02, 0.0))

# o que ficaria encostado na cama nova sai do caminho: caixa da infância, foto, carretel, papéis e celular
def mover(prefixos, dx, dy, colec=A):
    for o in bpy.data.collections[colec].all_objects:
        if any(o.name.startswith(p) for p in prefixos) and o.parent is None:
            o.location.x += dx; o.location.y += dy

mover(["Caixa_", "Papel_Seda_", "Foto_", "Pipinha_", "Carretel_"], -0.30, 0.0)
mover(["Foto_Equipe"], -0.06, 0.08)
mover(["Papeis"], -0.62, 0.0)
mover(["Celular"], 0.16, -0.02)
bpy.context.view_layer.update()

# ------------------------------------------------------------------ conferência de encaixe (nada sobreposto, nada na parede)
def objs_com(colec, prefixos):
    return [o for o in bpy.data.collections[colec].all_objects if o.type == "MESH" and any(o.name.startswith(p) for p in prefixos)]

rel_enc, erros_enc = [], 0
mnA, mxA = caixa_mundo(camaA_m)
blocos = {
    "Cama casal": (mnA, mxA), "Cadeira": caixa_mundo(cad_m), "Computador": caixa_mundo(pc_m),
    "Guarda-roupa branco": caixa_mundo(gr_m), "Escrivaninha": caixa_mundo(objs_com(A, ["Escrivaninha"])),
    "Caixa da infância": caixa_mundo(objs_com(A, ["Caixa_"])), "Carretel": caixa_mundo(objs_com(A, ["Carretel_"])),
    "Foto da equipe": caixa_mundo(objs_com(A, ["Foto_Equipe"])), "Celular": caixa_mundo(objs_com(A, ["Celular"])),
    "Papéis": caixa_mundo(objs_com(A, ["Papeis"])), "Caneca": caixa_mundo(objs_com(A, ["Caneca"])),
}
blocosC = {"Cama solteiro": (mnC, mxC), "Guarda-roupa": caixa_mundo(objs_com(C, ["GuardaRoupa"])),
           "Mesa": caixa_mundo(objs_com(C, ["Mesa_"])), "Banquinho": caixa_mundo(objs_com(C, ["Banquinho"]))}
for grupo in (blocos, blocosC):
    ns = list(grupo)
    for i in range(len(ns)):
        for j in range(i + 1, len(ns)):
            a, b = ns[i], ns[j]
            if {a, b} in ({"Computador", "Escrivaninha"}, {"Celular", "Escrivaninha"}, {"Papéis", "Escrivaninha"}, {"Caneca", "Escrivaninha"}):
                continue   # em cima do tampo: só não pode entrar nele (conferido abaixo)
            r = sobreposicao(a, grupo[a], b, grupo[b], 0.002)
            if r:
                rel_enc.append(r); erros_enc += 1
for nome, (a0, a1) in list(blocos.items()):
    if a0[0] < O_ - 0.001 or a1[0] > O_ + 3.4 + 0.001 or a0[1] < -0.001 or a1[1] > 3.8 + 0.001 or a0[2] < -0.025:
        rel_enc.append(f"  NA PAREDE/CHÃO: {nome} {np.round(a0, 3)}..{np.round(a1, 3)}"); erros_enc += 1
for nome, (a0, a1) in list(blocosC.items()):
    if a0[0] < -0.001 or a1[0] > 3.2 + 0.001 or a0[1] < -0.001 or a1[1] > 3.6 + 0.001 or a0[2] < -0.025:
        rel_enc.append(f"  NA PAREDE/CHÃO: {nome} {np.round(a0, 3)}..{np.round(a1, 3)}"); erros_enc += 1
tampo = 0.77
for nome in ("Computador", "Celular", "Papéis", "Caneca"):
    if blocos[nome][0][2] < tampo - 0.025:
        rel_enc.append(f"  DENTRO DA MESA: {nome} começa em z={blocos[nome][0][2]:.3f}"); erros_enc += 1
print("ENCAIXE:", erros_enc); print("\n".join(rel_enc))

# roupas na cama REMOVIDAS (Eduardo, 15/10/2026: "Remova as roupas")
eR = 0

if erros_enc + eR == 0:
    # sobras de rodadas anteriores (texturas embutidas dos .glb, malhas antigas) não podem ir para o arquivo
    bpy.data.orphans_purge(do_local_ids=True, do_linked_ids=True, do_recursive=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=SAIDA)
    print("APROVADO NO CONFERIDOR — salvo", SAIDA)
else:
    print("REPROVADO NO CONFERIDOR — não salvo")
