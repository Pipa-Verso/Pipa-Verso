# 16/10/2026 — pedido do Eduardo: "coloque a mesa ao lado da porta e encoste a cabeceira da cama e o criado mudo com o
# abajur na parede da janela". Mesa (com caderno, lápis e banquinho) gira 90° e vai para a parede da porta (x = 0), logo
# depois do batente; a cama com o criado-mudo e o abajur (um modelo só) desliza até a cabeceira tocar a parede da janela.
import bpy, math
from mathutils import Vector, Matrix

SAIDA = r"D:\Pipa Verse\Pipa-Verse\cenarios\casa_jogador\Casa_G129.blend"
O = bpy.data.objects


def bb(o):
    pts = []
    for d in [o] + list(o.children_recursive):
        if d.type == "MESH":
            pts += [d.matrix_world @ Vector(c) for c in d.bound_box]
    return [min(p[i] for p in pts) for i in range(3)], [max(p[i] for p in pts) for i in range(3)]


# ---------------- mesa ao lado da porta
mesa = [o for o in O if o.parent is None and o.name.startswith(("Mesa_", "Caderno", "Lapis", "Banquinho"))]
CENTRO_ANTES = Vector((1.6, 3.3, 0.0))          # centro do tampo antes
PORTA_FIM = bb(O["Porta"])[1][1]                 # fim do batente (y)
# tampo 0,95 × 0,50 girado: fica 0,50 de fundo (x) × 0,95 ao longo da parede (y), encostado em x = 0 (face da parede)
CENTRO_DEPOIS = Vector((0.25 + 0.01, PORTA_FIM + 0.15 + 0.475, 0.0))
giro = Matrix.Rotation(math.radians(90), 4, "Z")  # frente da mesa (antes −y, para o quarto) passa a olhar +x
for o in mesa:
    rel = o.matrix_world.translation - CENTRO_ANTES
    nova = Matrix.Translation(CENTRO_DEPOIS) @ giro @ Matrix.Translation(rel) @ o.matrix_world.to_3x3().to_4x4()
    o.matrix_world = nova

# ---------------- cama + criado-mudo + abajur: cabeceira na parede da janela (y = 3,6)
cama = O["Cama_Solteiro_Abajur"]
bpy.context.view_layer.update()
dy = (3.6 - 0.005) - bb(cama)[1][1]
cama.location.y += dy
bpy.context.view_layer.update()

# ---------------- conferidor: nada dentro de nada (móveis entre si e contra as paredes)
def sobrepoe(a, b, folga=0.003):
    return all(a[0][i] < b[1][i] - folga and b[0][i] < a[1][i] - folga for i in range(3))

moveis = {"Cama": cama, "GuardaRoupa": O["GuardaRoupa"], "Mesa_Tampo": O["Mesa_Tampo"], "Banquinho": O["Banquinho"],
          "Porta": O["Porta"], "Bau": O["Bau_Corpo"], "Bau_Tampa": O["Bau_Tampa"]}
for i in range(4):
    moveis[f"Mesa_Pe{i}"] = O[f"Mesa_Pe{i}"]
paredes = [O[n] for n in ("Parede_Porta", "Parede_Fundo", "Parede_Direita", "Parede_Frente")]
problemas = []
nomes = list(moveis)
for i, a in enumerate(nomes):
    if a == "Porta":
        continue
    for b in nomes[i + 1:]:
        if a.startswith("Mesa") and b.startswith("Mesa"):
            continue
        if a.startswith("Bau") and b.startswith("Bau"):
            continue
        if sobrepoe(bb(moveis[a]), bb(moveis[b])):
            problemas.append(f"{a} × {b}")
    for p in paredes:
        if sobrepoe(bb(moveis[a]), bb(p)):
            problemas.append(f"{a} × {p.name}")
# porta precisa abrir: nada no arco de abertura (0,85 m para dentro do quarto, na altura do vão)
arco = ([0.0, bb(O["Porta"])[0][1], 0.0], [0.85, PORTA_FIM, 2.0])
for a in nomes:
    if a != "Porta" and sobrepoe(bb(moveis[a]), arco):
        problemas.append(f"{a} no caminho da porta")
print("mesa:", [round(v, 2) for v in bb(O["Mesa_Tampo"])[0]], [round(v, 2) for v in bb(O["Mesa_Tampo"])[1]])
print("cama:", [round(v, 2) for v in bb(cama)[0]], [round(v, 2) for v in bb(cama)[1]])
print("CONFERIDOR:", "zero problemas" if not problemas else problemas)
if not problemas:
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=SAIDA)
    print("salvo")
