# Correção dos ERROS DE PROPORÇÃO (Genies × esqueleto do PES) nas Actions PES_*_APROVADA (15/10/2026, LEI do CLAUDE.md item 4:
# "vale também para animação vinda de outro jogo/clipe"). Não muda o desenho do PES:
#  (1) MEMBRO NO CORPO: mesma detecção do tools/animacao/checar_corpo.py (malha, normal + paridade de raios). Em cada quadro com
#      membro dentro, gira o membro inteiro na raiz (Arm / UpLeg) o MÍNIMO (passos de 0,5°) no eixo que leva o vértice mais fundo
#      para fora pela normal da superfície atingida, até a região ficar ≥ 5 mm fora; a correção é espalhada ±4 quadros (cosseno)
#      para não dar tranco; repete até 3 passadas.
#  (2) CHÃO: por quadro, sobe/desce só o Hips (vertical): nenhuma parte da malha abaixo do chão; o pé de apoio (pé mais baixo,
#      parado) encostado a 2 mm (≤ 8 mm). Voo/salto não é mexido. Suavizado (σ 1,5 q) sem deixar nada afundar.
# Mede antes/depois: penetração (cm), chão (cm), Biomecanica (nº de juntas×quadros fora; não pode piorar).
# Uso pela fila: ITENS = ["10_chute_forte", "10_chute_forte__0x0D0", ...]; exec(open(este).read())
import bpy, math, json, os, re
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\animacao\biomecanica.py", encoding="utf-8").read())
SAI = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\futebol\fotos_pes"
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; MESH = bpy.data.objects["Default"]; ROSTO = bpy.data.objects.get("unified-face")
P = G.pose.bones; A = G.data; W = G.matrix_world
GRP = {gr.index: gr.name for gr in MESH.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in MESH.data.vertices]
DIRS = [Vector(d) for d in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
MEMBROS = {}
for l in ("Left", "Right"):
    MEMBROS[l + "Braco"] = ((l + "Hand", l + "ForeArm", l + "Arm"), (l + "Shoulder",), l + "Arm", 0.10)
    MEMBROS[l + "Perna"] = ((l + "Foot", l + "ToeBase", l + "Leg", l + "UpLeg"), (), l + "UpLeg", 0.12)
PES_V = [i for i, d in enumerate(DONO) if d.startswith(("LeftFoot", "LeftToe", "RightFoot", "RightToe"))]
FOLGA = 0.005


def malha():
    dg = bpy.context.evaluated_depsgraph_get()
    ev = MESH.evaluated_get(dg); me = ev.to_mesh(); Wm = MESH.matrix_world
    vs = [Wm @ v.co for v in me.vertices]; polys = [tuple(p.vertices) for p in me.polygons]; ev.to_mesh_clear()
    fv, fp = [], []
    if ROSTO:
        er = ROSTO.evaluated_get(dg); mr = er.to_mesh(); Wr = ROSTO.matrix_world
        fv = [Wr @ v.co for v in mr.vertices]; fp = [tuple(p.vertices) for p in mr.polygons]; er.to_mesh_clear()
    return vs, polys, fv, fp


def arvore(nome, vs, polys, fv, fp):
    partes, extra, junta, raio = MEMBROS[nome]; jt = W @ P[junta].head; excl = partes + extra
    tris = [p for p in polys if not any(DONO[i].startswith(excl) or (vs[i] - jt).length < raio - 0.01 for i in p)]
    base = len(vs)
    return BVHTree.FromPolygons(vs + fv, tris + [tuple(base + i for i in p) for p in fp]), jt


def dentro(arv, v):
    loc, nrm, idx, dist = arv.find_nearest(v)
    if loc is None: return 9.0, None, None
    if (v - loc).dot(nrm) >= 0: return dist, loc, nrm
    n = 0
    for dd in DIRS:
        h = arv.ray_cast(v + dd * 0.0005, dd, 0.6)
        if h[0] is not None and h[1].dot(dd) > 0: n += 1
    return (-dist if n >= 5 else dist), loc, nrm


def medir_membro(nome, M=None, regiao=None):
    """pior penetração (m, >0 = dentro), vértice, normal; com 'regiao' devolve a menor folga com sinal só nesses vértices."""
    vs, polys, fv, fp = M or malha(); partes, extra, junta, raio = MEMBROS[nome]
    arv, jt = arvore(nome, vs, polys, fv, fp)
    if regiao is not None:
        return min(dentro(arv, vs[i])[0] for i in regiao)
    pior = (0.0, None, None)
    for i, d in enumerate(DONO):
        if not d.startswith(partes) or (vs[i] - jt).length < raio: continue
        s, loc, nrm = dentro(arv, vs[i])
        if s < 0 and -s > pior[0]: pior = (-s, i, nrm)
    return pior


# ------------------------------------------------------------------ chaves da Action
def curvas(act):
    cb = act.layers[0].strips[0].channelbag(act.slots[0]); d = {}
    for fc in cb.fcurves:
        m = re.match(r'pose\.bones\["(.+)"\]\.(\w+)', fc.data_path)
        if m: d[(m.group(1), m.group(2), fc.array_index)] = fc
    return d


def ler_q(C, osso, f): return Quaternion([C[(osso, "rotation_quaternion", i)].keyframe_points[f].co[1] for i in range(4)])


def gravar_q(C, osso, f, q):
    for i in range(4):
        k = C[(osso, "rotation_quaternion", i)].keyframe_points[f]; k.co[1] = q[i]; k.handle_left[1] = q[i]; k.handle_right[1] = q[i]


def girar_chave(C, osso, f, eixo, graus, q_orig):
    """grava na chave f: rotação extra 'graus' em volta de 'eixo' (armature), na cabeça do osso, sobre q_orig (basis)."""
    pb = P[osso]; b = A.bones[osso]; par = b.parent
    sc.frame_set(f)
    L = (par.matrix_local.inverted() @ b.matrix_local) if par else b.matrix_local
    Mq = ((P[par.name].matrix if par else Matrix.Identity(4)) @ L).to_quaternion()
    Rx = Quaternion(eixo, math.radians(graus))
    gravar_q(C, osso, f, Mq.inverted() @ Rx @ Mq @ q_orig)


def bio_quadros(bio, n):
    out = []
    for f in range(n):
        sc.frame_set(f); out.append(bio.medir())
    return out


def excesso(m):
    """quanto cada junta passa do limite (0 = dentro)."""
    e = {}
    for k, v in m.items():
        lo, hi = LIMITES[k.split('_', 1)[1] if k.startswith(('Right_', 'Left_')) else k]
        e[k] = max(0.0, lo - v, v - hi)
    return e


def chao(n):
    out = []
    for f in range(n):
        sc.frame_set(f); vs, polys, fv, fp = malha()
        zc = min(v.z for v in vs + fv) - W.translation.z
        ip = min(PES_V, key=lambda i: vs[i].z); out.append((zc, vs[ip].z - W.translation.z, ip, vs[ip].copy()))
    return out


def apoio_quadros(ch, n):
    sup = []
    for f, (zc, zp, ip, pp) in enumerate(ch):
        a = ch[f - 1][3] if f > 0 else pp; b = ch[f + 1][3] if f < n - 1 else pp
        sup.append(((a - pp).to_2d().length + (b - pp).to_2d().length) < 0.03 and zp <= 0.05)
    return sup


def escorrega(ch, sup, n):
    """maior deslize horizontal do ponto mais baixo do pé entre quadros de apoio seguidos (m)."""
    return max([(ch[f][3] - ch[f - 1][3]).to_2d().length for f in range(1, n) if sup[f] and sup[f - 1]], default=0.0)


def cadeia(dono):
    """juntas da mais próxima do contato para a raiz do membro."""
    l = "Left" if dono.startswith("Left") else "Right"; d = re.sub(r"Twist\d", "", dono.replace("Bind", ""))
    if d.startswith(l + "Hand"): return [l + "Hand", l + "ForeArm", l + "Arm"]
    if d.startswith(l + "ForeArm"): return [l + "ForeArm", l + "Arm"]
    if d.startswith(l + "Arm"): return [l + "Arm"]
    if d.startswith((l + "Foot", l + "ToeBase", l + "Toe")): return [l + "Foot", l + "UpLeg"]
    if d.startswith(l + "Leg"): return [l + "Leg", l + "UpLeg"]
    return [l + "UpLeg"]


def detectar(n):
    ach = []
    for f in range(n):
        sc.frame_set(f); M = malha()
        for nome in MEMBROS:
            pr, iv, nrm = medir_membro(nome, M)
            if pr > 0.0005: ach.append((f, nome, pr, iv, nrm))
    return ach


def corrigir(chave, bio, LIM_GRAUS=5.0):
    act = bpy.data.actions[f"PES_{chave}{SUFIXO}"]; G.animation_data.action = act; G.animation_data.action_slot = act.slots[0]
    n = int(act.frame_range[1]) + 1; C = curvas(act); rel = {"item": chave, "quadros": n}
    orig = {k: [tuple(kp.co) for kp in fc.keyframe_points] for k, fc in C.items()}

    def restaurar():
        for k, fc in C.items():
            for kp, co in zip(fc.keyframe_points, orig[k]): kp.co = co; kp.handle_left = co; kp.handle_right = co
            fc.update()
    bio0 = bio_quadros(bio, n); ch0 = chao(n); sup0 = apoio_quadros(ch0, n)
    # ---------------- (1) membro no corpo — junta mais próxima do contato, no máximo LIM_GRAUS por junta
    antes = detectar(n); falhas = []; giros = {}; ach = antes
    for passada in range(3):
        if not ach: break
        corr = {}
        for f, nome, pr, iv, nrm in sorted(ach, key=lambda x: -x[2]):
            sc.frame_set(f); vs = malha()[0]; p = vs[iv]
            regiao = [i for i, d in enumerate(DONO) if d.startswith(MEMBROS[nome][0]) and (vs[i] - p).length < 0.06]
            ok = None
            for junta in cadeia(DONO[iv]):
                if f in corr.get(junta, {}): ok = junta; break
                J = W @ P[junta].head; eixo = (p - J).cross(nrm)
                if eixo.length < 1e-6: continue
                eixo.normalize(); q0 = ler_q(C, junta, f)
                for k in range(1, int(LIM_GRAUS * 2) + 1):
                    g = 0.5 * k; girar_chave(C, junta, f, eixo, g, q0); sc.frame_set(f)
                    if medir_membro(nome, None, regiao) >= FOLGA:
                        ok = junta; corr.setdefault(junta, {})[f] = (g, eixo); break
                gravar_q(C, junta, f, q0)
                if ok: break
            if not ok: falhas.append((f, nome, round(pr * 100, 1), DONO[iv]))
        PESO = [1.0, 0.85, 0.55, 0.25]
        for junta, d in corr.items():
            final = {}
            for f0, (g, e) in d.items():
                for dt in range(-3, 4):
                    f = f0 + dt
                    if 0 <= f < n and g * PESO[abs(dt)] > final.get(f, (0, None))[0]: final[f] = (g * PESO[abs(dt)], e)
            for f, (g, e) in sorted(final.items()):
                girar_chave(C, junta, f, e, g, ler_q(C, junta, f)); giros[junta] = max(giros.get(junta, 0), g)
        for fc in C.values(): fc.update()
        ach = detectar(n)
        if falhas: break
    depois = ach
    colisao_ok = not depois and not falhas
    if not colisao_ok and SEPARADO:                    # colisão sem solução em ≤ LIM_GRAUS: volta as rotações, segue só com o chão
        restaurar(); giros_tentados = giros; giros = {}
    else: giros_tentados = giros
    # ---------------- (2) chão — Hips só na vertical; pé de apoio a 2 mm; fora do apoio interpola; nada abaixo do chão
    ch = chao(n); sup = apoio_quadros(ch, n)
    alvo = [max(0.002 - ch[f][1], 0.0005 - ch[f][0]) if sup[f] else None for f in range(n)]
    idx = [f for f in range(n) if alvo[f] is not None]
    delta = []
    for f in range(n):
        if alvo[f] is not None: v = alvo[f]
        elif not idx: v = 0.0
        else:
            a = max([g for g in idx if g < f], default=None); b = min([g for g in idx if g > f], default=None)
            v = alvo[a] if b is None else alvo[b] if a is None else alvo[a] + (alvo[b] - alvo[a]) * (f - a) / (b - a)
        delta.append(max(v, 0.0005 - ch[f][0]))
    Rh = A.bones["Hips"].matrix_local.to_3x3().inverted()
    for f, dz in enumerate(delta):
        dl = Rh @ Vector((0, 0, dz))
        for i in range(3):
            k = C[("Hips", "location", i)].keyframe_points[f]; v = k.co[1] + dl[i]; k.co[1] = v; k.handle_left[1] = v; k.handle_right[1] = v
    for fc in C.values(): fc.update()
    ch2 = chao(n); sup2 = apoio_quadros(ch2, n); bio1 = bio_quadros(bio, n)
    # ---------------- aceite
    piora = {}; muda = (0.0, None, None)
    for f in range(n):
        e0 = excesso(bio0[f]); e1 = excesso(bio1[f])
        for k in e1:
            if e1[k] > e0[k] + 0.5: piora[k] = max(piora.get(k, 0), round(e1[k] - e0[k], 1))
            dlt = abs(bio1[f][k] - bio0[f][k])
            if dlt > muda[0]: muda = (round(dlt, 1), k, f)
    # pé de apoio = pé parado E sendo a parte mais baixa do corpo (deitado/caído no chão: o corpo apoia, não o pé)
    pe_max = max([ch2[f][1] for f in range(n) if sup2[f] and ch2[f][0] >= ch2[f][1] - 0.005], default=0.0)
    rel.update({"dentro_antes_cm": round(max([a[2] for a in antes], default=0) * 100, 1), "dentro_antes_quadros": len({a[0] for a in antes}),
                "dentro_depois_cm": round(max([a[2] for a in depois], default=0) * 100, 1), "dentro_depois_quadros": len({a[0] for a in depois}),
                "sem_solucao": falhas[:6], "giro_por_junta": {k: round(v, 1) for k, v in giros.items()},
                "chao_min_antes_cm": round(min(c[0] for c in ch0) * 100, 1), "chao_min_depois_cm": round(min(c[0] for c in ch2) * 100, 1),
                "pe_apoio_antes_max_mm": round(max([ch0[f][1] for f in range(n) if sup0[f]], default=0) * 1000, 1),
                "pe_apoio_depois_max_mm": round(pe_max * 1000, 1),
                "escorrega_apoio_mm": (round(escorrega(ch0, sup0, n) * 1000, 1), round(escorrega(ch2, sup2, n) * 1000, 1)),
                "hips_ajuste_cm": (round(min(delta) * 100, 1), round(max(delta) * 100, 1)),
                "bio_piora": piora, "maior_mudanca_junta": muda})
    def resumo(lst):
        r = {}
        for f, nome, pr, *_ in lst:
            x = r.setdefault(nome, [0.0, f, f, set()]); x[0] = max(x[0], pr); x[1] = min(x[1], f); x[2] = max(x[2], f); x[3].add(f)
        return {k: f"{v[0]*100:.1f} cm, q{v[1]}–{v[2]} ({len(v[3])} q)" for k, v in r.items()}
    rel['colisoes_antes'] = resumo(antes); rel['colisoes_depois'] = resumo(depois if colisao_ok else antes)
    rel['colisao_resolvida'] = colisao_ok; rel['giros_tentados'] = {k: round(v, 1) for k, v in giros_tentados.items()}
    aceito = (colisao_ok or SEPARADO) and pe_max <= 0.008 and min(c[0] for c in ch2) >= -0.0005 and not piora and muda[0] <= 5.0
    rel["aceito"] = aceito
    rel["mudou"] = (bool(giros) or max(abs(x) for x in delta) > 0.001) and aceito
    if not aceito: restaurar(); rel["acao"] = "ORIGINAL mantida"
    return rel


def restaurar_de(arquivo, nomes):
    """copia as chaves das Actions 'nomes' de outro .blend sobre as daqui (mesma estrutura)."""
    antes = set(bpy.data.actions)
    with bpy.data.libraries.load(arquivo, link=False) as (src, dst): dst.actions = [x for x in src.actions if x in nomes]
    for a2 in [a for a in bpy.data.actions if a not in antes]:
        nome = a2.name.rsplit(".", 1)[0]
        a1 = bpy.data.actions[nome]; C1 = curvas(a1); C2 = curvas(a2)
        for k, fc in C1.items():
            for kp, kq in zip(fc.keyframe_points, C2[k].keyframe_points): kp.co = kq.co; kp.handle_left = kq.co; kp.handle_right = kq.co
            fc.update()
        bpy.data.actions.remove(a2); print("restaurada", nome)


ITENS = globals().get("ITENS", [])
SEPARADO = globals().get("SEPARADO", False)   # True: chão vale sozinho; colisão só entra se resolver em ≤ 5°
SUFIXO = globals().get("SUFIXO", "_APROVADA")   # "" para as ainda não aprovadas
vl = bpy.context.view_layer; lc = vl.layer_collection.children["PES_Referencia"]; lc.exclude = True
for nm in ("Genies", "Default", "unified-face"): bpy.data.objects[nm].hide_set(False)
G.animation_data.action = None
for pb in P: pb.rotation_mode = 'QUATERNION'; pb.location = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0); pb.scale = (1, 1, 1)
vl.update(); BIO = Biomecanica(G)
arq = os.path.join(SAI, "correcao_proporcao.json")
tudo = json.load(open(arq, encoding="utf-8")) if os.path.isfile(arq) else {}
RESTAURAR = globals().get("RESTAURAR")
if RESTAURAR: restaurar_de(*RESTAURAR)
try:
    for it in ITENS:
        r = corrigir(it, BIO); tudo[it] = r; print(json.dumps(r, ensure_ascii=False))
        json.dump(tudo, open(arq, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
finally:
    G.animation_data.action = None
    for nm in ("Genies", "Default", "unified-face"): bpy.data.objects[nm].hide_set(True)
    lc.exclude = False
