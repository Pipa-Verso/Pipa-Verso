# REFERÊNCIA PES 2013 no esqueleto Genies (15/10/2026) — só para o Eduardo VER e aprovar no Blender. NADA vai para o Unity.
# Roda pela fila do futebol_pes_referencia.blend (tools/animacao/fila_pes). Relê do disco C:\tools\pes\referencia_animacoes\<pasta>\
# (rot_genies.json + ref.json) e (re)cria, para cada pasta pedida:
#   Action PES_<nn>_<nome> (30 fps, quadros do PES, todos os ossos keyados, Cycles = laço), marcadores (fases / CONTATO),
#   cópia vinculada do avatar (PES_<nn>: armature + Default + unified-face com a MESMA malha), rótulo 3D, bola Ø22 cm no contato.
# Uso (stub na fila):  PASTAS = ["10_chute_forte"]  (None = todas)  ;  exec(open(<este arquivo>).read())
# Aplicação (como_aplicar do rot_genies.json): pose_armature = global_q · C⁻¹ · repouso; C = canônica → repouso do Genies
# (identidade em tronco/pernas/cabeça; nos braços/mãos é a abertura em A, medida pelo osso e pela linha dos nós dos dedos).
import bpy, json, os, re, math
from mathutils import Vector, Quaternion, Matrix
from mathutils.bvhtree import BVHTree

RAIZ = r"C:\tools\pes\referencia_animacoes"
PASTAS = globals().get("PASTAS")
DX, DY = 3.5, 5.5
POR_BLOCO, BLOCO_X = 12, 58.0     # linhas 01–11 no bloco da esquerda, 12–22 no da direita
ORIGEM = Vector((40.0, 0.0, 0.0))           # canto da grade (longe do avatar original em 4, 48)
PELVE_CANON_PES = 0.92                      # altura da pelve na canônica do PES (gerar_referencia.py, P0)
R_BOLA = 0.11

sc = bpy.context.scene; G0 = bpy.data.objects["Genies"]; A = G0.data
CORPO0 = bpy.data.objects["Default"]; ROSTO0 = bpy.data.objects.get("unified-face")


def pastas_disco():
    ps = [d for d in os.listdir(RAIZ) if re.match(r"^\d\d[a-z]?_", d) and os.path.isfile(os.path.join(RAIZ, d, "rot_genies.json"))]
    return sorted(ps, key=lambda d: (int(d[:2]), d[2] if d[2] != "_" else ""))


def colecao():
    c = bpy.data.collections.get("PES_Referencia")
    if not c:
        c = bpy.data.collections.new("PES_Referencia"); sc.collection.children.link(c)
    return c


# ---------------------------------------------------------------- repouso e C de cada osso
REST = {b.name: b.matrix_local.copy() for b in A.bones}
ORDEM = sorted(A.bones, key=lambda b: len(b.parent_recursive))
H = {b.name: b.head_local.copy() for b in A.bones}
CANON_DIR, CANON_ATR = Vector((0, 0, -1)), Vector((0, -1, 0))     # braço caído; linha mínimo→indicador para a frente


def base(d, a):
    d = d.normalized(); a = (a - d * a.dot(d)).normalized(); return Matrix((d, a, d.cross(a))).transposed()


CINV = {}
for l in ("Left", "Right"):
    atr = H[l + "HandIndex1"] - H[l + "HandPinky1"]
    dirs = {l + "Arm": H[l + "ForeArm"] - H[l + "Arm"], l + "ForeArm": H[l + "Hand"] - H[l + "ForeArm"],
            l + "Hand": H[l + "HandMiddle1"] - H[l + "Hand"]}
    for j in (1, 2, 3): dirs[l + "ForeArmTwist%dBind" % j] = dirs[l + "ForeArm"]
    for n, d in dirs.items():
        C = base(d, atr) @ base(CANON_DIR, CANON_ATR).transposed()
        CINV[n] = C.transposed()
S = REST["Hips"].translation.z / PELVE_CANON_PES                     # escala PES (1,80 m) → Genies


def q_json(q): return Quaternion((q[3], q[0], q[1], q[2]))


def poses(rg):
    """devolve {osso: [(quat basis), ...]} e a lista de locations do Hips."""
    n = rg["n_quadros"]; glo = rg["global"]; hp = rg["hips_pos_m"]
    out = {b.name: [] for b in A.bones}; loc_h = []
    rh = REST["Hips"].translation
    for f in range(n):
        P = {}
        for b in ORDEM:
            nm = b.name; R = REST[nm]; p = b.parent.name if b.parent else None
            baseM = (P[p] @ REST[p].inverted() @ R) if p else R.copy()
            if nm in glo:
                rot = q_json(glo[nm][f]).to_matrix() @ CINV.get(nm, Matrix.Identity(3)) @ R.to_3x3()
                M = rot.to_4x4(); M.translation = baseM.translation
                if nm == "Hips":
                    x, y, z = hp[f]; M.translation = Vector((rh.x + S * x, rh.y + S * y, S * z))
            else:
                M = baseM
            P[nm] = M
            basis = ((REST[p].inverted() @ R).inverted() @ P[p].inverted() @ M) if p else (R.inverted() @ M)
            out[nm].append(basis.to_quaternion())
            if nm == "Hips": loc_h.append(basis.translation.copy())
    return out, loc_h


def criar_acao(nome, rg, ref):
    old = bpy.data.actions.get(nome)
    if old: bpy.data.actions.remove(old)
    act = bpy.data.actions.new(nome); act.use_fake_user = True
    slot = act.slots.new(id_type='OBJECT', name="Genies")          # identificador OBGenies: entra sozinho no original (conferidores)
    strip = act.layers.new("PES").strips.new(type='KEYFRAME'); cb = strip.channelbag(slot, ensure=True)
    rot, loc_h = poses(rg); n = rg["n_quadros"]
    for b in A.bones:
        nm = b.name; qs = rot[nm]
        if nm not in rg["global"] and nm != "Hips":
            qs = [qs[0]]                                            # sem dado no PES: 1 chave (repouso)
        prev = None; seq = []
        for q in qs:
            q = q.copy()
            if prev is not None and prev.dot(q) < 0: q.negate()
            seq.append(q); prev = q
        for i in range(4):
            fc = cb.fcurves.new(f'pose.bones["{nm}"].rotation_quaternion', index=i, group_name=nm)
            fc.keyframe_points.add(len(seq)); fc.keyframe_points.foreach_set("co", [v for f, q in enumerate(seq) for v in (f, q[i])])
            fc.keyframe_points.foreach_set("interpolation", [1] * len(seq)); fc.modifiers.new('CYCLES'); fc.update()
        locs = loc_h if nm == "Hips" else [Vector((0, 0, 0))]
        for i in range(3):
            fc = cb.fcurves.new(f'pose.bones["{nm}"].location', index=i, group_name=nm)
            fc.keyframe_points.add(len(locs)); fc.keyframe_points.foreach_set("co", [v for f, l in enumerate(locs) for v in (f, l[i])])
            fc.keyframe_points.foreach_set("interpolation", [1] * len(locs)); fc.modifiers.new('CYCLES'); fc.update()
    act.use_frame_range = True; act.frame_start = 0; act.frame_end = n - 1; act.use_cyclic = True
    for fa in ref.get("fases", []):
        act.pose_markers.new(f"F {fa['fase']} q{fa['de']}–{fa['ate']}").frame = fa["de"]
    for c in ref.get("contatos", []):
        act.pose_markers.new(f"CONTATO {c['parte']} q{c['quadro']}").frame = c["quadro"]
    return act, slot


def copia(nn):
    col = colecao(); nome = "PES_" + nn
    arm = bpy.data.objects.get(nome)
    if arm is None:
        arm = G0.copy(); arm.name = nome; arm.animation_data_clear(); col.objects.link(arm)
        for src, suf in ((CORPO0, "corpo"), (ROSTO0, "rosto")):
            if src is None: continue
            m = src.copy(); m.name = f"{nome}_{suf}"; m.parent = arm; m.matrix_parent_inverse = src.matrix_parent_inverse.copy()
            for md in m.modifiers:
                if md.type == 'ARMATURE': md.object = arm
            col.objects.link(m)
    arm.hide_viewport = False; arm.hide_set(False); arm.show_in_front = False
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.scale = (1, 1, 1)
    return arm


def rotulo(arm, nn, txt):
    nome = f"PES_{nn}_rotulo"; ob = bpy.data.objects.get(nome)
    if ob is None:
        cu = bpy.data.curves.new(nome, 'FONT'); ob = bpy.data.objects.new(nome, cu); colecao().objects.link(ob)
    ob.data.body = txt; ob.data.size = 0.24; ob.data.align_x = 'CENTER'
    ob.parent = arm; ob.matrix_parent_inverse = Matrix.Identity(4)
    ob.location = (0, 0, 1.62); ob.rotation_euler = (math.radians(90), 0, 0)


def bola_mesh():
    me = bpy.data.meshes.get("bola_pes_ref_22cm")
    if me is None:
        import bmesh
        me = bpy.data.meshes.new("bola_pes_ref_22cm"); bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=16, radius=R_BOLA); bm.to_mesh(me); bm.free()
        for p in me.polygons: p.use_smooth = True
        mat = bpy.data.materials.get("bola_pes_ref") or bpy.data.materials.new("bola_pes_ref")
        mat.diffuse_color = (1.0, 0.55, 0.05, 1.0); me.materials.append(mat)
    return me


def dono_vertices(ob):
    g = {gr.index: re.sub(r"Twist\d", "", gr.name.replace("Bind", "")) for gr in ob.vertex_groups}
    return [g[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in ob.data.vertices]


DONO = dono_vertices(CORPO0)
PARTES = {"pé D": ("RightFoot", "RightToe"), "pé E": ("LeftFoot", "LeftToe"), "sola/corpo": ("RightFoot", "RightToe"),
          "peito": ("Spine2", "Spine1"), "cabeça": ("Head",), "mão D": ("RightHand",), "mão E": ("LeftHand",),
          "mãos": ("RightHand", "LeftHand")}


def pontos_parte(arm, parte, fr):
    sc.frame_set(fr); dg = bpy.context.evaluated_depsgraph_get()
    corpo = bpy.data.objects[arm.name + "_corpo"]; ev = corpo.evaluated_get(dg); me = ev.to_mesh(); W = corpo.matrix_world
    pre = PARTES[parte]; pts = [W @ me.vertices[i].co for i, d in enumerate(DONO) if d.startswith(pre)]
    lados = {}
    if parte == "mãos":
        for l in ("RightHand", "LeftHand"): lados[l] = [W @ me.vertices[i].co for i, d in enumerate(DONO) if d.startswith(l)]
    ev.to_mesh_clear()
    if parte == "cabeça":
        ro = bpy.data.objects.get(arm.name + "_rosto")
        if ro:
            er = ro.evaluated_get(dg); mr = er.to_mesh(); pts += [ro.matrix_world @ v.co for v in mr.vertices]; er.to_mesh_clear()
    return pts, lados


def bola(arm, nn, ref):
    nome = f"PES_{nn}_bola"; ob = bpy.data.objects.get(nome)
    cs = [c for c in ref.get("contatos", []) if c["parte"] in PARTES]
    if not cs:
        if ob: bpy.data.objects.remove(ob)
        return None
    c = cs[0]; q = int(c["quadro"]); n = ref["n_quadros"]
    a, _ = pontos_parte(arm, c["parte"], max(0, q - 1)); b, _ = pontos_parte(arm, c["parte"], min(n - 1, q + 1))
    pts, lados = pontos_parte(arm, c["parte"], q)
    ca = sum(a, Vector()) / len(a); cbv = sum(b, Vector()) / len(b); cen = sum(pts, Vector()) / len(pts)
    v = cbv - ca
    if v.length < 0.005:
        hp = arm.matrix_world @ arm.pose.bones["Hips"].head; v = cen - hp; v.z = 0
    v.normalize()
    if c["parte"] == "mãos":
        cR = sum(lados["RightHand"], Vector()) / len(lados["RightHand"]); cL = sum(lados["LeftHand"], Vector()) / len(lados["LeftHand"])
        centro = (cR + cL) / 2
        peito = arm.matrix_world @ arm.pose.bones["Spine2"].head; sai = (centro - peito).normalized()
        for _ in range(200):                                   # bola entre/à frente das palmas, encostando sem entrar
            if min((x - centro).length for x in pts) >= R_BOLA: break
            centro = centro + sai * 0.003
    else:
        p = max(pts, key=lambda x: x.dot(v)); centro = p + v * R_BOLA
        for _ in range(6):
            near = min(pts, key=lambda x: (x - centro).length)
            d = centro - near
            if d.length < 1e-6: break
            centro = near + d.normalized() * R_BOLA; centro.z = max(centro.z, R_BOLA)
    folga = min((x - centro).length for x in pts) - R_BOLA
    if ob is None:
        ob = bpy.data.objects.new(nome, bola_mesh()); colecao().objects.link(ob)
    ob.parent = arm; ob.matrix_parent_inverse = Matrix.Identity(4); ob.location = arm.matrix_world.inverted() @ centro
    return (c["parte"], q, round(folga * 1000, 1), round(centro.z - R_BOLA, 3))


def itens(pasta):
    """[(chave, dir_dos_json, ID ou None)] — a principal e depois as variantes da pasta."""
    out = [(pasta, os.path.join(RAIZ, pasta), None)]
    vd = os.path.join(RAIZ, pasta, "variantes")
    if os.path.isdir(vd):
        for v in sorted(os.listdir(vd)):
            if os.path.isfile(os.path.join(vd, v, "rot_genies.json")): out.append((pasta + "__" + v, os.path.join(vd, v), v))
    return out


def objnome(chave):
    nn = chave.split("_")[0]; return "PES_" + nn + ("_" + chave.split("__")[1] if "__" in chave else "")


def posicionar(todas):
    """linha = animação (principal + variantes), coluna = variante; centra o trajeto do Hips na célula."""
    for i, d in enumerate(todas):
        for j, (chave, dj, vid) in enumerate(itens(d)):
            arm = bpy.data.objects.get(objnome(chave))
            if arm is None: continue
            h = json.load(open(os.path.join(dj, "rot_genies.json"), encoding="utf-8"))["hips_pos_m"]
            xs = [p[0] for p in h]; ys = [p[1] for p in h]
            ext = Vector((-(min(xs) + max(xs)) / 2 * S, -(min(ys) + max(ys)) / 2 * S, 0))
            arm.location = ORIGEM + Vector(((i // POR_BLOCO) * BLOCO_X + j * DX, (i % POR_BLOCO) * DY, 0)) + ext
        # placa da linha (à esquerda): "nn nome — N animações"
        nome = f"PES_linha_{d}"; ob = bpy.data.objects.get(nome)
        if ob is None:
            cu = bpy.data.curves.new(nome, 'FONT'); ob = bpy.data.objects.new(nome, cu); colecao().objects.link(ob)
        r0 = json.load(open(os.path.join(RAIZ, d, "ref.json"), encoding="utf-8"))
        ob.data.body = f"{d[:d.index('_')]}  {r0['animacao']}  ({len(itens(d))})"; ob.data.size = 0.9; ob.data.align_x = 'RIGHT'
        ob.location = ORIGEM + Vector(((i // POR_BLOCO) * BLOCO_X - 2.0, (i % POR_BLOCO) * DY, 0.02)); ob.rotation_euler = (0, 0, 0)
    bpy.context.view_layer.update()


def carregar(chave, dj, vid):
    rg = json.load(open(os.path.join(dj, "rot_genies.json"), encoding="utf-8"))
    ref = json.load(open(os.path.join(dj, "ref.json"), encoding="utf-8"))
    nome = "PES_" + chave; on = objnome(chave)
    aviso = "" if (rg["clipe_id"] == ref["clipe_id"] and rg["n_quadros"] == ref["n_quadros"]) else f" !! rot {rg['clipe_id']}/{rg['n_quadros']}q ≠ ref {ref['clipe_id']}/{ref['n_quadros']}q"
    act, slot = criar_acao(nome, rg, ref)
    arm = copia(on[4:])
    if arm.animation_data is None: arm.animation_data_create()
    arm.animation_data.action = act; arm.animation_data.action_slot = slot
    nn = chave.split("_")[0]
    rotulo(arm, on[4:], f"{nn} {ref['animacao']} — {rg['clipe_id']}" + ("" if vid else " (principal)"))
    return arm, act, ref, aviso


todas = pastas_disco()
pedir = todas if PASTAS is None else [p for p in todas if p in PASTAS]
SEM_BOLA = globals().get("SEM_BOLA", False)
feitos = []
for p in pedir:
    for chave, dj, vid in itens(p):
        arm, act, ref, aviso = carregar(chave, dj, vid); feitos.append((chave, arm, ref, aviso))
posicionar(todas)
for chave, arm, ref, aviso in feitos:
    info = None if SEM_BOLA else bola(arm, arm.name[4:], ref)
    print(f"{chave}: {ref['n_quadros']} q, bola {info}{aviso}")
nmax = 1
for d in todas:
    for chave, dj, vid in itens(d):
        nmax = max(nmax, json.load(open(os.path.join(dj, "rot_genies.json"), encoding="utf-8"))["n_quadros"])
sc.render.fps = 30; sc.frame_start = 0; sc.frame_end = nmax - 1
sc.frame_set(0)
print("S =", round(S, 4), "| linhas:", len(todas), "| animações:", sum(len(itens(d)) for d in todas))
