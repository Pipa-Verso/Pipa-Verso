# Entrada + recepção + elevador da TORRE T3 (09/10/2026, Eduardo: tirar as escadas de escalar das torres do Centro; "em vez de
# escada vamos ter uma entrada igual temos nas lojas mas para o jogador entrar no prédio e entrar em um elevador que levará até o
# topo" — cabine fechada, só térreo e topo).
# Coordenadas = Unity (Blender X = Unity x, Blender Y = Unity z, Z = altura). Entrada na face NORTE (+Y, rua a 15 m).
# As peças originais da torre que mudam ficam escondidas e ganham cópias "<nome>_elev" (corpo com o vão aberto, montantes,
# vitrines do térreo sem os 2 vãos do meio, marquise sem a faixa da escada, casa de máquinas oca com porta).
import bpy, bmesh, math, sys
from mathutils import Vector
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/fachadas")
import importlib, fachadas_lib as L; importlib.reload(L)
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import botoeira_lib as BT; importlib.reload(BT)

T = "T3"
# ---- medidas da torre (medidas no arquivo)
X0, X1, YN = 408.55, 419.25, 478.1          # vão da entrada (os 2 vãos do meio + pilar entre eles), face norte
CHAO = 0.15                                   # piso da calçada/torre
H_LOBBY = 3.9                                 # forro da recepção (marquise começa em 4,1)
Y_FUNDO = 466.1                               # parede do fundo da recepção (face da recepção)
XC = (X0 + X1) / 2                            # eixo da entrada e do elevador
# elevador do Eduardo (Elementos Cenario/Dentro das torres/Elevator_t3.blend): cabine 1,74 × 1,89 × 2,57, vão 1,37 × 2,37,
# portas de 0,89 que abrem até ±1,58 do eixo; frente das portas a 1,056 do centro da cabine
VAO, H_VAO, FRENTE_PORTA, CURSO = 1.37, 2.375, 1.056, 0.68
ASSETS = r"D:/Pipa Verse/Pipa-Verse/Elementos Cenario/Dentro das torres/"
# casa de máquinas no telhado (vira a saída do elevador; porta para o oeste, para o meio do telhado)
CM_X0, CM_X1, CM_Y0, CM_Y1, CM_Z0, CM_Z1 = 418.1, 424.1, 471.6, 476.6, 100.05, 103.05

ref = bpy.data.collections.get("Ref_Assets_T3")
if ref: L.limpar_colecao(ref); bpy.data.collections.remove(ref)
col = L.colecao(f"Elevador_{T}")
L.limpar_colecao(col)
raiz = L.vazio(f"Elevador_{T}", col)

# ---- materiais
m_piso = L.mat("Elev_Piso_Porcelanato", "#d9d4cb", 0.18)
m_parede = L.mat("Elev_Parede", "#f3efe7", 0.6, 0.0)          # parede/forro da recepção: pintura fosca
m_madeira = L.mat("Elev_Madeira", "#8a5a3b", 0.45)
m_tinta = L.mat("Elev_ACM_Tinta", "#26253a", 0.16, 0.25)
m_laranja = L.mat("Elev_ACM_Laranja", "#ff9d45", 0.16, 0.25)
m_inox = L.mat("Elev_Inox", "#dfe2e6", 0.32, 0.8)
m_espelho = L.mat("Elev_Espelho", "#e8eef2", 0.02, 1.0)
m_granito = L.mat("Elev_Granito", "#2c2c31", 0.2)
m_tela = L.mat("Elev_Tela", "#111114", 0.1)
m_aro = L.mat("MAT_Loja_Aluminio", "#b9bec4", 0.3, 0.9)
m_vidro = L.mat_vidro()
m_luz = L.mat_luz("Elev_Luz", "#fff3dc", 8.0)
m_digito = L.mat_luz("Elev_Digito", "#ff9d45", 6.0)
m_concreto = bpy.data.materials.get("Concreto_claro")
m_cinza = bpy.data.materials.get("Parede_torre_cinza")

def cx(n, a0, a1, b0, b1, c0, c1, m, pai=raiz, bev=0.0):
    return L.caixa_bevel(f"{T}_{n}", col, pai, (a1 - a0, b1 - b0, c1 - c0), ((a0 + a1) / 2, (b0 + b1) / 2, (c0 + c1) / 2), m, bevel=bev, seg=1)

def area(n, loc, sx, sy, energia, pai=raiz):
    ld = bpy.data.lights.get(f"{T}_{n}") or bpy.data.lights.new(f"{T}_{n}", 'AREA')
    ld.shape = 'RECTANGLE'; ld.size = sx; ld.size_y = sy; ld.energy = energia; ld.color = (1.0, 0.95, 0.86)
    lo = bpy.data.objects.new(f"{T}_{n}", ld); col.objects.link(lo); lo.parent = pai; lo.location = loc
    return lo

def marco(n, x, y, z, pai=raiz):
    """Ponto de referência para o jogo (vazio): vira âncora no Unity."""
    o = L.vazio(f"{T}_{n}", col, pai, (x, y, z)); o.empty_display_type = 'ARROWS'; o.empty_display_size = 0.5
    return o

# ================================================================ peças originais: cópias alteradas
def copia(nome):
    o = bpy.data.objects[nome]
    for v in [x for x in bpy.data.objects if x.name == nome + "_elev"]: bpy.data.objects.remove(v, do_unlink=True)
    c = o.copy(); c.data = o.data.copy(); c.name = nome + "_elev"
    for cl in o.users_collection: cl.objects.link(c)
    o.hide_set(True); o.hide_render = True
    return c

def furar(o, a, b):
    """Tira de 'o' o volume da caixa a–b (booleano exato) e apaga as faces novas que ficaram por dentro do vão."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = Vector(((a[0] + b[0]) / 2 + v.co.x * (b[0] - a[0]), (a[1] + b[1]) / 2 + v.co.y * (b[1] - a[1]), (a[2] + b[2]) / 2 + v.co.z * (b[2] - a[2])))
    me = bpy.data.meshes.new("_corte"); bm.to_mesh(me); bm.free()
    corte = bpy.data.objects.new("_corte", me); bpy.context.scene.collection.objects.link(corte)
    corte.matrix_world = corte.matrix_world  # identidade (coordenadas já no mundo)
    mod = o.modifiers.new("furo", 'BOOLEAN'); mod.operation = 'DIFFERENCE'; mod.object = corte; mod.solver = 'EXACT'
    dg = bpy.context.evaluated_depsgraph_get(); novo = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    o.modifiers.remove(mod); old = o.data; o.data = novo; bpy.data.meshes.remove(old) if old.users == 0 else None
    bpy.data.objects.remove(corte, do_unlink=True); bpy.data.meshes.remove(me)
    # faces criadas pelo corte (dentro do vão): fora
    M = o.matrix_world; Mi = M.inverted(); e = 0.03
    bm = bmesh.new(); bm.from_mesh(o.data)
    tirar = [f for f in bm.faces if all(a[i] - e <= (M @ f.calc_center_median())[i] <= b[i] + e for i in range(3))
             and (a[1] + e < (M @ f.calc_center_median())[1] < b[1] - e or (M @ f.calc_center_median())[2] > a[2] + e)]
    bmesh.ops.delete(bm, geom=tirar, context='FACES'); bm.to_mesh(o.data); bm.free()

def apagar_faces(o, teste):
    M = o.matrix_world; bm = bmesh.new(); bm.from_mesh(o.data)
    tirar = [f for f in bm.faces if teste(M @ f.calc_center_median(), [M @ v.co for v in f.verts])]
    bmesh.ops.delete(bm, geom=tirar, context='FACES'); bm.to_mesh(o.data); bm.free()
    return len(tirar)

for n in ("Corpo.002", "Montantes", "Terreo_lojas", "Marquise.002", "CasaMaquinas.002"):
    if bpy.data.objects.get(n) is None: raise SystemExit("falta " + n)
corpo = copia("Corpo.002")
furar(corpo, (X0, Y_FUNDO - 0.05, CHAO - 0.05), (X1, YN + 0.3, CHAO + H_LOBBY + 0.1))
mont = copia("Montantes")
# a peça Montantes tem frisos que são caixas na planta INTEIRA da torre (face de cima a 0,27 e a 100,17): cobriam o piso
# da recepção e o piso da cabine do elevador. Abre na recepção + poço (térreo) e dentro da casa de máquinas (topo).
furar(mont, (X0, Y_FUNDO - 0.2 - 0.01 - FRENTE_PORTA - 1.45, CHAO - 0.1), (X1, YN + 0.3, CHAO + H_LOBBY + 0.1))
furar(mont, (CM_X0 + 0.2, CM_Y0 + 0.2, CM_Z0 - 0.1), (CM_X1 - 0.2, CM_Y1 - 0.2, CM_Z0 + 0.35))
terreo = copia("Terreo_lojas")
n_t = apagar_faces(terreo, lambda c, vs: X0 - 0.02 <= c.x <= X1 + 0.02 and c.y > YN - 0.3 and c.z < 4.0)
marq = copia("Marquise.002")
# faixa lisa atrás da antiga escada de escalar (sobe a torre inteira) — sem escada, fica sem sentido
n_m = apagar_faces(marq, lambda c, vs: (max(v.z for v in vs) - min(v.z for v in vs)) > 20)
# a marquise tinha um recorte para a escada passar (x 404,21–405,81, face sul): fecha com a mesma laje
rem = cx("Marquise_Remendo", 404.21, 405.81, 449.3, 450.8, 4.1, 4.35, m_concreto)
# mesmo mapeamento do concreto da torre: UV em metros a partir da origem da torre, ladrilho 3 m (sem isso a textura esticava)
ORIG = bpy.data.objects["Torre_T3_NE_torre_vidro_escura"].matrix_world.translation
def uv_caixa(o, tile=3.0):
    me = o.data; uv = me.uv_layers.active or me.uv_layers.new(); M = o.matrix_world
    for f in me.polygons:
        n = (M.to_3x3() @ f.normal); a = [abs(n.x), abs(n.y), abs(n.z)]
        for li in f.loop_indices:
            v = M @ me.vertices[me.loops[li].vertex_index].co - ORIG
            uv.data[li].uv = ((v.x, v.y) if a[2] >= max(a[0], a[1]) else (v.x, v.z) if a[1] >= a[0] else (v.y, v.z))
            uv.data[li].uv = (uv.data[li].uv[0] / tile, uv.data[li].uv[1] / tile)
uv_caixa(rem)
esc = bpy.data.objects.get("EscadaMao.002")
if esc: esc.hide_set(True); esc.hide_render = True
cm_orig = bpy.data.objects["CasaMaquinas.002"]; cm_orig.hide_set(True); cm_orig.hide_render = True
for o in bpy.data.objects:
    if o.name.startswith("CasaMaquinas.002_elev"): bpy.data.objects.remove(o, do_unlink=True)
print("vitrines tiradas:", n_t, "faces da faixa tiradas:", n_m)

# ================================================================ entrada: vitrine de vidro com porta dupla (igual às lojas)
base = L.vazio(f"{T}_Entrada", col, raiz, (0, 0, CHAO))
L.vitrine(f"{T}_Vitrine", col, base, X0, X1, YN - 0.16, 0.2, 3.6, m_aro, m_vidro, m_piso, m_parede, m_parede, m_luz, porta=2.0, modulo=1.35, lados=False, interior=False)
# letreiro em cima da marquise: "TORRE T3" em ACM branco com contorno escuro, sobre uma base laranja fina
cx("Letreiro_Base", XC - 2.6, XC + 2.6, 479.0, 479.5, 4.35, 4.45, m_laranja)
let = L.vazio(f"{T}_Letreiro_Giro", col, raiz, (XC, 479.32, 4.82)); let.rotation_euler = (0, 0, math.pi)   # a lib faz a frente para −Y; a rua aqui é +Y
L.palavra(f"{T}_Letreiro", col, let, "TORRE " + T, "LilitaOne-Regular", 0.62, 0.1, (0, 0, 0), m_parede, m_tinta, contorno=0.035)

# ================================================================ recepção
YF = Y_FUNDO
cx("Piso", X0, X1, YF, YN - 0.05, CHAO, CHAO + 0.02, m_piso)
cx("Forro", X0, X1, YF, YN - 0.05, CHAO + H_LOBBY, CHAO + H_LOBBY + 0.12, m_parede)
cx("Parede_Oeste", X0, X0 + 0.12, YF, YN - 0.05, CHAO, CHAO + H_LOBBY, m_parede)
cx("Parede_Leste", X1 - 0.12, X1, YF, YN - 0.05, CHAO, CHAO + H_LOBBY, m_parede)
# fundo: parede com o vão do elevador; painel de madeira em volta da porta
# 09/10: a parede fecha até a passagem da cabine (1,37 × 2,375) e as portas correm por trás dela
MEIA_FRENTE, ALT_FRENTE = VAO / 2, H_VAO
d0, d1 = XC - MEIA_FRENTE, XC + MEIA_FRENTE; HP = CHAO + ALT_FRENTE
cx("Fundo_Esq", X0, d0, YF - 0.2, YF, CHAO, CHAO + H_LOBBY, m_parede)
cx("Fundo_Dir", d1, X1, YF - 0.2, YF, CHAO, CHAO + H_LOBBY, m_parede)
cx("Fundo_Cima", d0, d1, YF - 0.2, YF, HP, CHAO + H_LOBBY, m_parede)
# balcão da recepção (esquerda de quem entra) e banco (direita)
# móveis do Eduardo (GLB): importados de novo a cada geração, intactos (só posição/giro; o sofá vem em polegadas)
def importar_glb(arq, nome, loc, giro, esc=1.0):
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=ASSETS + arq)
    novos = [o for o in bpy.data.objects if o not in antes]
    for o in novos:
        for c in list(o.users_collection): c.objects.unlink(o)
        col.objects.link(o)
    raizes = [o for o in novos if o.parent is None]
    g = L.vazio(f"{T}_{nome}", col, raiz, (0, 0, 0))
    for r in raizes: r.parent = g
    g.scale = (esc,) * 3; g.rotation_euler = (0, 0, math.radians(giro))
    bpy.context.view_layer.update()
    bb = [o.matrix_world @ Vector(c) for o in novos if o.type == 'MESH' for c in o.bound_box]
    c = Vector(((min(v.x for v in bb) + max(v.x for v in bb)) / 2, (min(v.y for v in bb) + max(v.y for v in bb)) / 2, min(v.z for v in bb)))
    g.location = Vector(loc) - c
    bpy.context.view_layer.update()
    return g, novos
# sofá (conjunto 3,74 × 2,32): encostado na parede oeste, sofá grande de frente para o corredor
sofa, _ = importar_glb("sofa_t3.glb", "Sofa", (X0 + 0.17 + 1.16, 471.6, CHAO + 0.02), 90, 0.0254)
# balcão vazado (1,95 × 0,44): na parede leste, frente fechada para quem entra, espaço do atendente atrás
balcao, _ = importar_glb("balcao_recepcao_vazado_t3.glb", "Balcao", (X1 - 0.12 - 0.9 - 0.22, 471.6, CHAO + 0.02), 90)
cx("Tapete", XC - 1.6, XC + 1.6, YN - 3.2, YN - 0.6, CHAO + 0.02, CHAO + 0.03, m_tinta)
# placa do prédio na parede do fundo, ao lado do elevador
cx("Placa_Fundo", XC - 3.9, XC - 2.6, YF + 0.0, YF + 0.02, CHAO + 1.6, CHAO + 2.1, m_tinta)
L.texto(f"{T}_Placa_Texto", col, raiz, "TORRE " + T, "LilitaOne-Regular", 0.2, 0.01, (XC - 3.25, YF + 0.025, CHAO + 1.85), m_parede, bevel=0.0, rot=(0, 0, math.pi))
# luzes da recepção (faixas no forro + luz de área)
for k, y in enumerate((469.0, 472.5, 476.0)):
    cx(f"Luz_Forro_{k}", X0 + 1.0, X1 - 1.0, y - 0.1, y + 0.1, CHAO + H_LOBBY - 0.02, CHAO + H_LOBBY, m_luz)
area("Luz_Recepcao", (XC, 472.0, CHAO + H_LOBBY - 0.05), X1 - X0 - 1.0, 10.0, 900.0)

# ================================================================ elevador do Eduardo (mesma peça no térreo e no topo)
TEX_ELEV = ASSETS + "Elevator_t3_tex/elevator_Material_"
def mat_elevador():
    """Material único do elevador com as 6 texturas do pacote (padrão Unity): Albedo × AO, Metallic (R = metal, alfa = suavidade),
    Normal (OpenGL), Emissive (botões/mostrador acesos). Height fica de fora (variação de ±8 %, o Normal já dá o relevo)."""
    m = bpy.data.materials.get("Elevator_t3_Material")
    if m: return m
    m = bpy.data.materials.new("Elevator_t3_Material"); m.use_nodes = True
    nt = m.node_tree; N = nt.nodes; Lk = nt.links
    bsdf = N.get("Principled BSDF")
    def img(nome, cor=True, x=-900, y=0):
        n = N.new("ShaderNodeTexImage"); n.location = (x, y)
        n.image = bpy.data.images.load(TEX_ELEV + nome + ".png", check_existing=True)
        n.image.colorspace_settings.name = "sRGB" if cor else "Non-Color"
        return n
    alb = img("Albedo", True, -900, 400); ao = img("AO", False, -900, 150)
    mix = N.new("ShaderNodeMix"); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.location = (-550, 300)
    mix.inputs["Factor"].default_value = 1.0
    Lk.new(alb.outputs["Color"], mix.inputs[6]); Lk.new(ao.outputs["Color"], mix.inputs[7])
    Lk.new(mix.outputs[2], bsdf.inputs["Base Color"])
    met = img("Metallic", False, -900, -150)
    sep = N.new("ShaderNodeSeparateColor"); sep.location = (-550, -100)
    Lk.new(met.outputs["Color"], sep.inputs["Color"]); Lk.new(sep.outputs["Red"], bsdf.inputs["Metallic"])
    inv = N.new("ShaderNodeMath"); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1.0; inv.location = (-550, -300)
    Lk.new(met.outputs["Alpha"], inv.inputs[1]); Lk.new(inv.outputs[0], bsdf.inputs["Roughness"])
    nor = img("Normal", False, -900, -450)
    nm = N.new("ShaderNodeNormalMap"); nm.location = (-550, -500)
    Lk.new(nor.outputs["Color"], nm.inputs["Color"]); Lk.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    emi = img("Emissive", True, -900, -750)
    Lk.new(emi.outputs["Color"], bsdf.inputs["Emission Color"]); bsdf.inputs["Emission Strength"].default_value = 1.0
    return m

m_por_obj = {"Cabin": m_inox, "Cube.002": m_granito, "Helpders": m_inox, "Mirror_main": m_espelho, "Door_left": m_inox, "Door_right": m_inox}
def elevador(nome, centro, giro, digito):
    """Cópia nova do Elevator_t3.blend: origem no centro do piso da cabine, frente (portas) para +Y local; portas FECHADAS
    (lado de abrir guardado em 'abre_x' para o jogo); materiais da recepção (o arquivo vem com a imagem da textura vazia)."""
    with bpy.data.libraries.load(ASSETS + "Elevator_t3.blend", link=False) as (src, dst):
        dst.objects = list(src.objects)
    objs = [o for o in dst.objects if o is not None]
    nomes = {o: o.name for o in objs}
    g = L.vazio(f"{T}_{nome}", col, raiz, (0, 0, 0))
    for o in objs:
        col.objects.link(o)
    bpy.context.view_layer.update()
    cab = [o for o in objs if nomes[o].startswith("Cabin")][0]
    vs = [cab.matrix_world @ v.co for v in cab.data.vertices]
    c = Vector(((min(v.x for v in vs) + max(v.x for v in vs)) / 2, (min(v.y for v in vs) + max(v.y for v in vs)) / 2, min(v.z for v in vs)))
    for o in objs:
        mw = o.matrix_world.copy(); mw.translation -= c
        o.parent = g; o.matrix_world = mw
        base = "Cube.002" if nomes[o].startswith("Cube.002") else nomes[o].split(".")[0]
        o.name = f"{T}_{nome}_{base}"
        # 09/10 (Eduardo: "não tá o mesmo elevador que eu te passei"): nada é alterado no modelo — material, portas e números
        # ficam como no arquivo dele; só a posição/giro do conjunto inteiro muda
        # texturas do próprio modelo (CGTrader "Elevators inner", pacote exp tex.7z → Elevator_t3_tex): o .blend vinha só com a
        # grade de teste no lugar delas
        if o.type == 'MESH':
            for sl in o.material_slots: sl.material = mat_elevador()
    g.location = centro; g.rotation_euler = (0, 0, math.radians(giro))
    bpy.context.view_layer.update()
    return g

YCAB = YF - 0.2 - 0.01 - FRENTE_PORTA       # frente das portas logo atrás da parede (correm por trás dela)
cab_t = elevador("Elevador_Terreo", (XC, YCAB, CHAO), 0, "n0")
BT.botoeira(L, col, raiz, f"{T}_Botoeira_Terreo", XC - (VAO / 2 + 0.30), YF, CHAO + 1.10, True)   # à direita de quem olha
# poço em volta (as portas abertas correm até ±1,58: paredes do poço além disso)
cx("Poco_Esq", XC - 1.85, XC - 1.65, YCAB - 1.2, YF - 0.2, CHAO, CHAO + 3.0, m_cinza)
cx("Poco_Dir", XC + 1.65, XC + 1.85, YCAB - 1.2, YF - 0.2, CHAO, CHAO + 3.0, m_cinza)
cx("Poco_Fundo", XC - 1.85, XC + 1.85, YCAB - 1.4, YCAB - 1.2, CHAO, CHAO + 3.0, m_cinza)

# ================================================================ topo: casa de máquinas oca com a porta do elevador (oeste)
yc_top = (CM_Y0 + CM_Y1) / 2
e = 0.2
cx("CM_Parede_Norte", CM_X0, CM_X1, CM_Y1 - e, CM_Y1, CM_Z0, CM_Z1, m_cinza)
cx("CM_Parede_Sul", CM_X0, CM_X1, CM_Y0, CM_Y0 + e, CM_Z0, CM_Z1, m_cinza)
cx("CM_Parede_Leste", CM_X1 - e, CM_X1, CM_Y0, CM_Y1, CM_Z0, CM_Z1, m_cinza)
cx("CM_Laje", CM_X0, CM_X1, CM_Y0, CM_Y1, CM_Z1, CM_Z1 + 0.15, m_concreto)
# parede oeste com o vão da porta
q0, q1 = yc_top - MEIA_FRENTE, yc_top + MEIA_FRENTE; HT = CM_Z0 + ALT_FRENTE
cx("CM_Oeste_Sul", CM_X0, CM_X0 + e, CM_Y0, q0, CM_Z0, CM_Z1, m_cinza)
cx("CM_Oeste_Norte", CM_X0, CM_X0 + e, q1, CM_Y1, CM_Z0, CM_Z1, m_cinza)
cx("CM_Oeste_Cima", CM_X0, CM_X0 + e, q0, q1, HT, CM_Z1, m_cinza)
# elevador do topo logo atrás da porta (portas para −X = giro +90°)
XCAB = CM_X0 + e + 0.01 + FRENTE_PORTA      # frente das portas logo atrás da parede da casa de máquinas
cab_c = elevador("Elevador_Topo", (XCAB, yc_top, CM_Z0), 90, "n9")
fr_top = L.vazio(f"{T}_Frente_Topo", col, raiz, (CM_X0, yc_top, CM_Z0)); fr_top.rotation_euler = (0, 0, math.radians(90))   # +Y local = −X (porta)
BT.botoeira(L, col, fr_top, f"{T}_Botoeira_Topo", -(VAO / 2 + 0.30), 0.0, 1.10, False)
cx("CM_Parede_Interna", XCAB + 1.15, XCAB + 1.35, CM_Y0, CM_Y1, CM_Z0, CM_Z1, m_cinza)

# ================================================================ âncoras do jogo
marco("Chamar_Terreo", XC, YF + 1.2, CHAO)            # onde o jogador para para chamar o elevador
marco("Cabine_Terreo_Centro", XC, YCAB, CHAO)
marco("Chamar_Topo", CM_X0 - 1.2, yc_top, CM_Z0)
marco("Cabine_Topo_Centro", XCAB, yc_top, CM_Z0)
marco("Entrada_Rua", XC, YN + 2.5, CHAO)

bpy.context.view_layer.update()
print("ok", T, "peças", len(col.all_objects), "triângulos", L.triangulos(col))
