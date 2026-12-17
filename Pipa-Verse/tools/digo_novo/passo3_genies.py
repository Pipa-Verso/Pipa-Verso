# Passo 3 (Digo novo, 09/10): mesmo rig_genies_no_digo.py (aprovado em 06/10) aplicado ao Digo.glb do Eduardo.
# Põe o ESQUELETO DO JOGADOR (Genies) no modelo 3D do Digo (digo2), para ele usar todas as animações do jogador.
#  1) a malha do Digo é posta na pose de repouso do Genies (pose A): cada segmento do corpo do Digo é girado para a
#     direção do mesmo segmento do Genies, e essa pose vira a forma da malha;
#  2) cópia do esqueleto Genies ("Digo_novo_genies"): cada osso vai para a articulação do Digo (escala por segmento),
#     SEM mudar a orientação dos ossos — as rotações das animações valem iguais;
#  3) a malha é ligada a esse esqueleto com os pesos que ela já tinha (os nomes dos ossos principais são os mesmos).
# O Digo original (Digo_rig + char1.001) fica guardado e escondido na coleção "Digo_novo_original".
import bpy, math
from mathutils import Vector, Matrix

G = bpy.data.objects["Genies"]; D = bpy.data.objects["Digo_novo_rig"]
CORPO = bpy.data.objects["Digo_novo_malha"]
cena = bpy.context.scene

for n in ("Digo_novo_genies", "Digo_novo_corpo"):
    o = bpy.data.objects.get(n)
    if o: bpy.data.objects.remove(o, do_unlink=True)

# Genies no repouso (sem ação) para medir
if G.animation_data: G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis = Matrix.Identity(4)
if D.animation_data: D.animation_data.action = None
for pb in D.pose.bones: pb.matrix_basis = Matrix.Identity(4); pb.rotation_mode = 'QUATERNION'
bpy.context.view_layer.update()

def m3(m): return m.to_3x3().normalized()
def rest_w(arm, n): return arm.matrix_world @ arm.data.bones[n].matrix_local
def head_rest(arm, n): return arm.matrix_world @ arm.data.bones[n].head_local
def tail_rest(arm, n): return arm.matrix_world @ arm.data.bones[n].tail_local

LADOS = ("Left", "Right")
ABRIR_BRACO = globals().get("ABRIR_BRACO", 12.0)
SEG = [("Hips", "Spine", "Spine"), ("Spine", "Spine1", "Spine1"), ("Spine1", "Spine2", "Spine2"), ("Spine2", "Neck", "Neck"),
       ("Neck", "Head", "Head"), ("Head", None, None)]
for L in LADOS:
    SEG += [(f"{L}Shoulder", f"{L}Arm", f"{L}Arm"), (f"{L}Arm", f"{L}ForeArm", f"{L}ForeArm"), (f"{L}ForeArm", f"{L}Hand", f"{L}Hand"),
            (f"{L}Hand", f"{L}HandMiddle1", None), (f"{L}UpLeg", f"{L}Leg", f"{L}Leg"), (f"{L}Leg", f"{L}Foot", f"{L}Foot"),
            (f"{L}Foot", f"{L}ToeBase", f"{L}ToeBase"), (f"{L}ToeBase", None, None)]
FIM_G = {o: fg for o, fg, fd in SEG}; FIM_D = {o: fd for o, fg, fd in SEG}

def dir_rest(arm, osso, fim):
    h = head_rest(arm, osso)
    if fim is None:
        if osso == "Head": return Vector((0, 0, 1))
        if osso.endswith("ToeBase"): return Vector((0, -1, 0))   # os dois olham para −Y
        return (tail_rest(arm, osso) - h).normalized()
    return (head_rest(arm, fim) - h).normalized()

# ---------------------------------------------------------------- 1) Digo na pose A do Genies
ORDEM = ["Hips", "Spine", "Spine1", "Spine2", "Neck", "Head"]
for L in LADOS: ORDEM += [f"{L}Shoulder", f"{L}Arm", f"{L}ForeArm", f"{L}Hand", f"{L}UpLeg", f"{L}Leg", f"{L}Foot", f"{L}ToeBase"]
for osso in ORDEM:
    alinha = dir_rest(D, osso, FIM_D[osso]).rotation_difference(dir_rest(G, osso, FIM_G[osso])).to_matrix()
    if osso[4:] in ("Arm", "ForeArm", "Hand") or osso[5:] in ("Arm", "ForeArm", "Hand"):
        # braço encorpado: o braço inteiro do Digo fica ABRIR_BRACO graus para fora do osso (o tronco dele é bem mais largo
        # que o do jogador; com o mesmo ângulo o braço atravessava a camiseta)
        dg = dir_rest(G, osso, FIM_G[osso]); lado_x = 1.0 if osso.startswith("Left") else -1.0
        eixo = dg.cross(Vector((lado_x, 0, 0))).normalized()
        rot = Matrix.Rotation(math.radians(ABRIR_BRACO), 3, eixo)
        alinha = dir_rest(D, osso, FIM_D[osso]).rotation_difference(rot @ dg).to_matrix()
    if osso.endswith("Foot") or osso.endswith("ToeBase"):
        # pé: sola no chão nos dois (o tornozelo do Digo é mais alto: alinhar tornozelo→planta tombava o tênis 11°)
        alinha = Matrix.Identity(3)
    pb = D.pose.bones[osso]
    cab = D.matrix_world @ pb.head
    M = (alinha @ m3(rest_w(D, osso))).to_4x4(); M.translation = cab
    pb.matrix = D.matrix_world.inverted() @ M
    bpy.context.view_layer.update()

# articulações do Digo já na pose A (mundo)
DJ = {o: D.matrix_world @ D.pose.bones[o].head for o in ORDEM}
for L in LADOS:
    DJ[f"{L}HandFim"] = D.matrix_world @ D.pose.bones[f"{L}Hand"].tail
    DJ[f"{L}ToeFim"] = D.matrix_world @ D.pose.bones[f"{L}ToeBase"].tail

# malha: cópia com a pose aplicada
corpo = CORPO.copy(); corpo.data = CORPO.data.copy(); corpo.name = "Digo_novo_corpo"
for c in CORPO.users_collection: c.objects.link(corpo)
mw = corpo.matrix_world.copy(); corpo.parent = None; corpo.matrix_world = mw
mod = next(m for m in corpo.modifiers if m.type == 'ARMATURE'); mod.object = D
bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get()
ev = corpo.evaluated_get(dg); nova = bpy.data.meshes.new_from_object(ev, preserve_all_data_layers=True, depsgraph=dg)
velha = corpo.data; corpo.data = nova; nova.name = "Digo_novo_corpo_poseA"
corpo.modifiers.remove(mod)
bpy.data.meshes.remove(velha)
# o Digo original volta ao repouso e vai para a coleção escondida
for pb in D.pose.bones: pb.matrix_basis = Matrix.Identity(4)
orig = bpy.data.collections.get("Digo_novo_original") or bpy.data.collections.new("Digo_novo_original")
if orig.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(orig)
for o in (D, CORPO, None):
    if o is None: continue
    for c in list(o.users_collection): c.objects.unlink(o)
    orig.objects.link(o)
bpy.context.view_layer.layer_collection.children[orig.name].exclude = True

# ---------------------------------------------------------------- 2) esqueleto Genies ajustado ao Digo
GL = {b.name: (b.head_local.copy(), b.tail_local.copy()) for b in G.data.bones}   # G sem rotação/escala
def gl(n): return GL[n][0]
K = {}
for o in ORDEM:
    f = FIM_G[o]
    if f is not None and FIM_D[o] is not None:
        K[o] = (DJ[FIM_D[o]] - DJ[o]).length / (gl(f) - gl(o)).length
for L in LADOS:
    gfim = GL[f"{L}HandMiddle3"][1]
    K[f"{L}Hand"] = (DJ[f"{L}HandFim"] - DJ[f"{L}Hand"]).length / (gfim - gl(f"{L}Hand")).length
    K[f"{L}ToeBase"] = K[f"{L}Foot"]
# cabeça: do osso Head até o topo da malha
topo_d = max((corpo.matrix_world @ v.co).z for v in corpo.data.vertices)
gm = [o for o in bpy.data.objects if o.type == 'MESH' and o.find_armature() == G]
topo_g = max((o.matrix_world @ Vector(c)).z for o in gm for c in o.bound_box) - G.matrix_world.translation.z
K["Head"] = (topo_d - DJ["Head"].z) / (topo_g - gl("Head").z)

nov = G.copy(); nov.data = G.data.copy(); nov.name = "Digo_novo_genies"; nov.data.name = "Digo_novo_genies"
nov.animation_data_clear()
bpy.data.collections["Digo_novo"].objects.link(nov)
for c in list(nov.users_collection):
    if c.name != "Digo_novo": c.objects.unlink(nov)
nov.matrix_world = Matrix.Identity(4)

def segmento(b):
    while b is not None:
        if b.name in K: return b.name
        b = b.parent
    return None

SEGS = {b.name: segmento(b) for b in G.data.bones}
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
for o in bpy.context.selected_objects: o.select_set(False)
nov.select_set(True); bpy.context.view_layer.objects.active = nov
with bpy.context.temp_override(window=win, area=area, active_object=nov, object=nov):
    bpy.ops.object.mode_set(mode='EDIT')
    eb = nov.data.edit_bones
    # sem conexão: cada cabeça vai para o seu lugar sem puxar o pai
    for e in eb: e.use_connect = False
    for e in eb:
        s = SEGS[e.name]
        if s is None: continue
        rolo = e.roll
        h, t = GL[e.name]
        e.head = DJ[s] + K[s] * (h - gl(s))
        e.tail = DJ[s] + K[s] * (t - gl(s))
        e.roll = rolo
    bpy.ops.object.mode_set(mode='OBJECT')

# confere: a orientação de repouso de cada osso tem de ser a mesma do Genies
pior = max((m3(nov.data.bones[b.name].matrix_local).to_quaternion().rotation_difference(m3(b.matrix_local).to_quaternion()).angle, b.name) for b in G.data.bones)
print("maior diferença de orientação de repouso:", round(math.degrees(pior[0]), 4), "° em", pior[1])

# ---------------------------------------------------------------- 3) malha ligada ao esqueleto novo
for vg in corpo.vertex_groups:
    if vg.name not in nov.data.bones: print("grupo sem osso:", vg.name)
corpo.parent = nov; corpo.matrix_parent_inverse = nov.matrix_world.inverted()
m = corpo.modifiers.new("Armature", 'ARMATURE'); m.object = nov
print("escalas por segmento:", {k: round(v, 3) for k, v in K.items()})
print("Digo_genies:", len(nov.data.bones), "ossos; malha", corpo.name, len(corpo.data.vertices), "vértices")
