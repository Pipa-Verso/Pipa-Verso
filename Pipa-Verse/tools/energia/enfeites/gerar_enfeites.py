# [19/10/2026] Enfeites nos fios da Vila e da Laje Nova (pedido do Eduardo): tênis pendurados pelo cadarço na rua principal
# (avenida das lojas da Vila, y≈57; Rua Baixa da Laje Nova, y≈268) e rabiolas presas em vários fios.
# Roda no Blender visível (fila enf.sh) dentro de cenarios/Mapa Relo City/Rede Eletrica/Enfeites_Fios.blend.
# Fios = eixos reconstruídos da cena do Unity (cabos.py -> cabos.json). Coordenadas: X = x Unity, Y = z Unity, Z = altura.
# ETAPAS: ref (cabos + prédios de referência), tenis, rabiolas.
import bpy, bmesh, json, math, os, random
from mathutils import Vector, Matrix, Quaternion

AQUI = r"D:\Pipa Verse\Pipa-Verse\tools\energia\enfeites"
TENIS = r"D:\Pipa Verse\Pipa-Verse\cenarios\Tenis do poste\worn-out_shoes.glb"
C = json.load(open(os.path.join(AQUI, "cabos.json")))
ETAPAS = globals().get("ETAPAS", [])
# 01/12/2026 (bug 6, APROVADO pelo Eduardo: "tira os pontinhos no meio dos fios"): sem enfeite pendurado nos vãos. As etapas
# "tenis" e "rabiolas" só ESVAZIAM as coleções Tenis_nos_fios / Rabiolas_nos_fios (o RE_Tenis/RE_Rabiolas exportado sai vazio).
# No jogo atual quem tira é a PipaVerse.Mundo.SemRamais. True = como antes.
ENFEITES_NOS_FIOS = globals().get("ENFEITES_NOS_FIOS", False)
VAOS_TENIS = {"Vila": ["Fios_29_30", "Fios_27_28"], "LN": ["Fios_LN_028_029", "Fios_LN_030_031"]}
N_RABIOLAS = {"Vila": 14, "LN": 12}
ALTURA_LIVRE = 3.6                                 # ponta mais baixa de qualquer enfeite acima do chão (carro/ônibus passa)


def col(nome, pai=None):
    c = bpy.data.collections.get(nome)
    if not c: c = bpy.data.collections.new(nome); (pai or bpy.context.scene.collection).children.link(c)
    return c


def limpar(c):
    obs = list(c.all_objects)
    if obs: bpy.data.batch_remove(obs)


def mat(nome, cor, rug=0.5, metal=0.0, sss=0.0):
    m = bpy.data.materials.get(nome)
    if m: return m
    m = bpy.data.materials.new(nome); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*cor, 1); b.inputs["Roughness"].default_value = rug; b.inputs["Metallic"].default_value = metal
    if sss: b.inputs["Subsurface Weight"].default_value = sss
    m.diffuse_color = (*cor, 1); m.use_backface_culling = False; return m


def tubo(bm, pts, raio, mi, lados=6):
    aneis = []
    for k, p in enumerate(pts):
        d = (pts[min(k + 1, len(pts) - 1)] - pts[max(k - 1, 0)]).normalized()
        u = d.cross(Vector((0, 0, 1)))
        if u.length < 1e-4: u = Vector((1, 0, 0))
        u.normalize(); v = d.cross(u).normalized()
        aneis.append([bm.verts.new(p + (u * math.cos(2 * math.pi * q / lados) + v * math.sin(2 * math.pi * q / lados)) * raio) for q in range(lados)])
    for k in range(len(aneis) - 1):
        for q in range(lados):
            f = bm.faces.new((aneis[k][q], aneis[k][(q + 1) % lados], aneis[k + 1][(q + 1) % lados], aneis[k + 1][q])); f.material_index = mi


# ------------------------------------------------------------------ cabos
def cabo(v, i):
    return [Vector(p) for p in v["cabos"][i]]


def i_bt(v):
    return 3 if len(v["cabos"]) >= 6 else 0


def ponto_no_cabo(pts, t):
    """ponto e tangente do cabo no parâmetro t (0..1), interpolando os pontos medidos (13 por vão)"""
    n = len(pts) - 1; x = min(max(t, 0.0), 1.0) * n; k = min(int(x), n - 1); f = x - k
    return pts[k].lerp(pts[k + 1], f), (pts[k + 1] - pts[k]).normalized()


def chao_sob(v, i):
    """altura do chão: cabo BT a 8,5 m (Vila, postes de 9 m) / 7,4 m (Laje Nova) do chão nas pontas"""
    bt = cabo(v, i_bt(v)); ponta = min(bt[0].z, bt[-1].z)
    return ponta - (8.5 if v["bairro"] == "Vila" else 7.4)


def etapa_ref():
    c = col("_Referencia"); limpar(c)
    bm = bmesh.new()
    for v in C:
        for i in range(len(v["cabos"])):
            pts = cabo(v, i)
            if len(pts) >= 2: tubo(bm, pts, 0.018 if i == i_bt(v) else 0.01, 0, 6)
    me = bpy.data.meshes.new("Ref_Cabos_Vila_LN"); bm.to_mesh(me); bm.free(); me.materials.append(mat("REF_Cabo", (0.05, 0.05, 0.05), 0.6))
    c.objects.link(bpy.data.objects.new("Ref_Cabos_Vila_LN", me))
    # prédios e chão perto dos fios (caixas da cena do Unity)
    O = json.load(open(os.path.join(AQUI, "..", "cidade", "cena_objs.json"), encoding="utf-8"))
    bm = bmesh.new(); n = 0
    for o in O:
        if not o["c"].startswith(("Bairro_Vila", "Bairro_LajeNova", "CasasNovas")): continue
        if o["y1"] - o["y0"] < 2.0: continue
        pe = o["pe"]; cx = sum(p[0] for p in pe) / 4; cy = sum(p[1] for p in pe) / 4
        if not ((-100 < cx < 100 and -120 < cy < 80) or (-190 < cx < 170 and 200 < cy < 450)): continue
        if max(abs(pe[0][0] - pe[2][0]), abs(pe[0][1] - pe[2][1])) > 80: continue
        b_ = [bm.verts.new((x, y, o["y0"])) for x, y in pe]; t_ = [bm.verts.new((x, y, o["y1"])) for x, y in pe]
        try:
            bm.faces.new(b_[::-1]); bm.faces.new(t_)
            for k in range(4): bm.faces.new((b_[k], b_[(k + 1) % 4], t_[(k + 1) % 4], t_[k]))
        except ValueError: pass
        n += 1
    me = bpy.data.meshes.new("Ref_Predios_Vila_LN"); bm.to_mesh(me); bm.free(); me.materials.append(mat("REF_Predio", (0.78, 0.74, 0.68), 0.9))
    c.objects.link(bpy.data.objects.new("Ref_Predios_Vila_LN", me))
    for nome, (x0, x1, y0, y1, z) in (("Ref_Chao_Vila", (-100, 100, -120, 80, 0.0)), ("Ref_Chao_LN", (-190, 170, 200, 450, 0.25))):
        me = bpy.data.meshes.new(nome); me.from_pydata([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], [], [(0, 1, 2, 3)])
        me.materials.append(mat("REF_Chao", (0.45, 0.45, 0.43), 1.0)); c.objects.link(bpy.data.objects.new(nome, me))
    for o in c.objects: o.hide_select = True
    print("referência: cabos de", len(C), "vãos,", n, "prédios")


# ------------------------------------------------------------------ tênis
def preparar_tenis():
    """importa o par escaneado; o pé ESQUERDO (deitado: comprimento em Y, bico em -Y, sola em Z=0) vira a malha base,
    o direito é o esquerdo espelhado. Origem no ponto do cadarço (onde ele sai do tênis, em cima, a 60 % do calcanhar)."""
    if bpy.data.meshes.get("Tenis_Esquerdo") and bpy.data.meshes.get("Tenis_Direito"): return
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=TENIS)
    novos = [o for o in bpy.data.objects if o not in antes]
    esq = next(o for o in novos if o.type == 'MESH' and "Gauche" in o.data.materials[0].name)
    me = esq.data.copy(); me.name = "Tenis_Esquerdo"
    me.transform(esq.matrix_world)
    xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
    y_calc, y_bico = max(ys), min(ys); L = y_calc - y_bico
    laco = Vector(((min(xs) + max(xs)) / 2, y_calc - 0.6 * L, max(zs) - 0.012))       # cadarço amarrado no peito do pé
    me.transform(Matrix.Translation(-laco))
    dir_ = me.copy(); dir_.name = "Tenis_Direito"; dir_.transform(Matrix.Scale(-1, 4, Vector((1, 0, 0)))); dir_.flip_normals()
    for o in novos: bpy.data.objects.remove(o)
    print("tênis: comprimento", round(L, 3), "m; ponto do cadarço", [round(c, 3) for c in laco])


def centro_massa(me):
    s = Vector(); n = 0
    for v in me.vertices: s += v.co; n += 1
    return s / n


def pendurar_tenis(nome, v, t, c, semente):
    rnd = random.Random(semente)
    pts = cabo(v, i_bt(v)); P, tg = ponto_no_cabo(pts, t)
    lado = Vector((-tg.y, tg.x, 0)).normalized()
    e = bpy.data.objects.new(nome, None); c.objects.link(e); e.location = P; bpy.context.view_layer.update()
    e["tipo"] = "tenis_no_fio"; e["vao"] = v["nome"]
    me_cad = bpy.data.meshes.new(nome + "_Cadarco"); bm = bmesh.new()
    alturas = (rnd.uniform(0.42, 0.62), rnd.uniform(0.30, 0.50))
    for k, (meh, s) in enumerate((("Tenis_Esquerdo", 1), ("Tenis_Direito", -1))):
        me = bpy.data.meshes[meh]
        cm = centro_massa(me)                                    # no espaço do tênis; origem = ponto do cadarço
        # pendurado: o centro de massa fica bem embaixo do ponto do cadarço (gira o vetor cadarço->CM para -Z)
        q = cm.normalized().rotation_difference(Vector((0, 0, -1)))
        giro = Quaternion(Vector((0, 0, 1)), rnd.uniform(-math.pi, math.pi))
        R = (giro @ q).to_matrix().to_4x4()
        sai = P + lado * (s * 0.012) + tg * (s * 0.02)           # cada ponta do cadarço desce de um lado do fio
        ponta = sai - Vector((0, 0, alturas[k])) + lado * (s * 0.08) + tg * (s * rnd.uniform(0.02, 0.07))
        o = bpy.data.objects.new(f"{nome}_{'Esq' if s > 0 else 'Dir'}", me); c.objects.link(o)
        o.matrix_world = Matrix.Translation(ponta) @ R; o.parent = e; o.matrix_parent_inverse = e.matrix_world.inverted()
        # cadarço: do tênis sobe até o fio (leve curva), duas pernas por pé (as duas pontas do laço)
        for d in (-0.012, 0.012):
            a = ponta + tg * d
            cam = [a.lerp(sai, f) + lado * (s * 0.012 * math.sin(math.pi * f)) for f in [i / 10 for i in range(11)]]
            tubo(bm, cam, 0.0028, 0, 6)
    # volta do cadarço por cima do fio (meia volta envolvendo o cabo)
    for d in (-0.012, 0.012):
        arco = [P + tg * d + (lado * math.cos(a_) + Vector((0, 0, 1)) * math.sin(a_)) * 0.024 for a_ in [math.pi * i / 10 for i in range(11)]]
        tubo(bm, arco, 0.0028, 0, 6)
    bm.to_mesh(me_cad); bm.free(); me_cad.materials.append(mat("Cadarco_Cinza", (0.10, 0.10, 0.11), 0.85))
    oc = bpy.data.objects.new(nome + "_Cadarco", me_cad); c.objects.link(oc); oc.parent = e; oc.matrix_parent_inverse = e.matrix_world.inverted()
    bpy.context.view_layer.update()
    z_min = min((oo.matrix_world @ Vector(b)).z for oo in e.children for b in oo.bound_box)
    return z_min - chao_sob(v, i_bt(v))


def etapa_tenis():
    if not ENFEITES_NOS_FIOS:                      # 01/12/2026 (bug 6): só esvazia
        limpar(col("Tenis_nos_fios")); print("tênis nos fios: 0 (ENFEITES_NOS_FIOS = False)"); return
    preparar_tenis()
    c = col("Tenis_nos_fios"); limpar(c)
    por = {v["nome"]: v for v in C}
    for bairro, vaos in VAOS_TENIS.items():
        for k, n in enumerate(vaos):
            h = pendurar_tenis(f"Tenis_{bairro}_{k + 1}", por[n], 0.38 + 0.2 * k, c, 100 + k + (50 if bairro == "LN" else 0))
            print(f"Tenis_{bairro}_{k + 1} no vão {n}: ponta mais baixa a {h:.2f} m do chão")


# ------------------------------------------------------------------ rabiolas
CORES = [(0.80, 0.05, 0.05), (0.95, 0.80, 0.05), (0.05, 0.25, 0.80), (0.10, 0.55, 0.15), (0.92, 0.92, 0.90), (0.03, 0.03, 0.03),
         (0.95, 0.40, 0.03), (0.90, 0.30, 0.55), (0.45, 0.12, 0.55), (0.30, 0.70, 0.90)]


def laco(bm, centro, eixo, rnd, mi):
    """um 'lacinho' da rabiola: tira de sacolinha (17 x 3 cm) amarrada no meio na linha -> duas asas curvas e torcidas"""
    u = eixo.orthogonal().normalized(); w = eixo.cross(u).normalized()
    ang = rnd.uniform(0, 2 * math.pi); base = (u * math.cos(ang) + w * math.sin(ang)).normalized()
    for s in (1, -1):
        dirw = (base * s + eixo * rnd.uniform(-0.35, 0.35)).normalized()
        larg = eixo.cross(dirw).normalized()
        curva = rnd.uniform(-0.6, 0.6); torc = rnd.uniform(-0.8, 0.8); comp = rnd.uniform(0.075, 0.095)
        nu, nv = 6, 2; grade = []
        for i in range(nu + 1):
            f = i / nu; L = comp * f
            lw = larg.copy(); lw.rotate(Quaternion(dirw, torc * f))
            meia = 0.015 * (0.35 + 0.65 * min(1, f * 3))                     # estreita no nó, abre na ponta
            p0 = centro + dirw * L + (dirw.cross(lw)).normalized() * (curva * L * L * 6)
            grade.append([bm.verts.new(p0 + lw * (meia * (j / nv * 2 - 1))) for j in range(nv + 1)])
        for i in range(nu):
            for j in range(nv):
                f = bm.faces.new((grade[i][j], grade[i + 1][j], grade[i + 1][j + 1], grade[i][j + 1])); f.material_index = mi
    # nó (bolinha de plástico amassado)
    r = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.006)
    bmesh.ops.translate(bm, vec=centro, verts=r["verts"])
    for f in {f for v in r["verts"] for f in v.link_faces}: f.material_index = mi


def caminho_pendurado(P, tg, comp, rnd, vento):
    """linha que sai do fio e desce: cai quase reta, com balanço de vento e um 'S' suave (rabiola pesa nos laços)"""
    pts = []; n = max(8, int(comp / 0.05))
    fase = rnd.uniform(0, 6.28); amp = rnd.uniform(0.04, 0.12)
    for i in range(n + 1):
        f = i / n; z = -comp * f
        desv = vento * (0.18 * comp * f * f) + tg * (amp * math.sin(fase + f * 7.0) * f)
        pts.append(P + desv + Vector((0, 0, z)))
    return pts


def rabiola(nome, v, i_cabo, t, c, rnd):
    pts_c = cabo(v, i_cabo); P, tg = ponto_no_cabo(pts_c, t); lado = Vector((-tg.y, tg.x, 0)).normalized()
    chao = chao_sob(v, i_bt(v)); maximo = (P.z - chao) - ALTURA_LIVRE
    if maximo < 0.6: return None
    cores = rnd.sample(range(len(CORES)), 2 if rnd.random() < 0.6 else 1)
    bm = bmesh.new(); r_fio = 0.035
    # enrolada no fio: 1,5 a 3 voltas de linha em volta do cabo (laços presos nas voltas)
    voltas = rnd.uniform(1.5, 3.0); helice = []
    for i in range(int(voltas * 16) + 1):
        a_ = 2 * math.pi * i / 16; f = i / (voltas * 16)
        helice.append(P + tg * (f * 0.18 - 0.09) + (lado * math.cos(a_) + Vector((0, 0, 1)) * math.sin(a_)) * r_fio)
    tubo(bm, helice, 0.0015, 0, 4)
    vento = (lado * rnd.choice((1, -1)) + tg * rnd.uniform(-0.5, 0.5)).normalized()
    pernas = [rnd.uniform(1.0, min(3.2, maximo))]
    if rnd.random() < 0.45: pernas.append(rnd.uniform(0.5, min(2.0, maximo)))      # dobrada no fio: as duas pontas caem
    for k, comp in enumerate(pernas):
        ini = helice[-1] if k == 0 else helice[0]
        cam = caminho_pendurado(ini, tg, comp, rnd, vento)
        tubo(bm, cam, 0.0015, 0, 4)
        dist = 0.0; prox = rnd.uniform(0.04, 0.1); seq = 0
        for j in range(1, len(cam)):
            dist += (cam[j] - cam[j - 1]).length
            if dist >= prox:
                eixo = (cam[j] - cam[j - 1]).normalized()
                laco(bm, cam[j], eixo, rnd, 1 + cores[seq % len(cores)]); seq += 1; prox = dist + rnd.uniform(0.10, 0.13)
    # alguns laços também ficam presos na volta do fio
    for j in range(0, len(helice), 7): laco(bm, helice[j], tg, rnd, 1 + cores[0])
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    me.materials.append(mat("Linha_Pipa", (0.85, 0.83, 0.78), 0.6))
    for k, cr in enumerate(CORES): me.materials.append(mat(f"Sacolinha_{k}", cr, 0.42, 0.0, 0.08))
    o = bpy.data.objects.new(nome, me); c.objects.link(o); o["tipo"] = "rabiola_no_fio"; o["vao"] = v["nome"]
    return min((o.matrix_world @ vv.co).z for vv in me.vertices) - chao


def etapa_rabiolas():
    c = col("Rabiolas_nos_fios"); limpar(c)
    if not ENFEITES_NOS_FIOS:                      # 01/12/2026 (bug 6): só esvazia
        print("rabiolas nos fios: 0 (ENFEITES_NOS_FIOS = False)"); return
    rnd = random.Random(2026)
    usados = {n for l in VAOS_TENIS.values() for n in l}
    for bairro, n in N_RABIOLAS.items():
        vaos = [v for v in C if v["bairro"] == bairro and v["nome"] not in usados and v["L"] > 8 and all(len(x) >= 5 for x in v["cabos"])]
        rnd.shuffle(vaos); feitos = 0
        for v in vaos:
            if feitos >= n: break
            # pipa presa: cabos de cima (média tensão / baixa tensão) mais que telecom
            ncab = len(v["cabos"]); i = rnd.choice(list(range(min(ncab, 4))) if ncab >= 6 else list(range(ncab)))
            h = rabiola(f"Rabiola_{bairro}_{feitos + 1:02d}", v, i, rnd.uniform(0.2, 0.8), c, rnd)
            if h is None: continue
            feitos += 1; print(f"Rabiola_{bairro}_{feitos:02d} vão {v['nome']} cabo {i}: ponta mais baixa a {h:.2f} m do chão")


for e in ETAPAS:
    globals()["etapa_" + e]()
    print("etapa", e, "ok")
