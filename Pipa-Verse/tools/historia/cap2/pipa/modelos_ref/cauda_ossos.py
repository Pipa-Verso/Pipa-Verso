# 28/10/2026 (Eduardo: "Não quero que você tire essas coisas, fitas, biruta, rabiola, faça a física pra elas"): ossos das caudas.
# Usado pelo exportar_unity.py (Blender). Cada peça comprida da cauda do modelo aprovado vira uma CADEIA de ossos ao longo da linha
# central dela; a malha (a mesma aprovada, com espessura) recebe pesos por distância ao longo da cadeia (2 ossos vizinhos, linear).
#   cadeias: rabo_<c> (fita larga / rabo tubular), fita_<c>_<j> (fitas finas, franjas), biruta (o cone), biruta_franja_<k>
#            (penduradas no fim da biruta), rabiola_linha (a linha da rabiola)
#   presos:  laco_<c>_<k>_* → na fita mais perto do grupo <c>; rabiola_tira_<k>/rabiola_no_<k> → na linha da rabiola;
#            biruta_linha_<k> → de "raiz" (na vela) até o 1º osso da biruta (estica com ela)
# Nomes dos ossos: "raiz" e "c<NN>_<KK>" (KK = 0..n; o último é a ponta, sem peso). O Unity (CaudaFisica.cs) acha as cadeias pelos
# nomes e pela hierarquia (pai do osso 0 = raiz ou o osso de outra cadeia onde ela está presa).
import bpy, numpy as np
from mathutils import Vector

ESPACO = 0.08          # um osso a cada ~8 cm
MIN_OSSOS, MAX_OSSOS = 2, 28

def _local(o, inv):
    M = inv @ o.matrix_world
    return np.array([tuple(M @ v.co) for v in o.data.vertices])

def _linha_central(o, inv, tipo):
    v = _local(o, inv)
    if tipo == "tira":                       # fita(): 3 vértices por fileira, o do meio é o centro
        return v.reshape(-1, 3, 3)[:, 1, :]
    lados = {"biruta": 20, "rabiola_linha": 8, "biruta_linha": 6}[tipo]
    return v.reshape(-1, lados, 3).mean(1)

def _proj(pts, linha):
    """Parâmetro s (m ao longo da linha) do ponto mais perto de cada ponto em pts."""
    a, b = linha[:-1], linha[1:]; ab = b - a; L2 = (ab * ab).sum(1) + 1e-12
    seg = np.r_[0, np.cumsum(np.sqrt(L2))]
    melhor_d = np.full(len(pts), 1e9); melhor_s = np.zeros(len(pts))
    for i in range(len(a)):
        t = np.clip(((pts - a[i]) @ ab[i]) / L2[i], 0, 1)
        q = a[i] + t[:, None] * ab[i]; d = ((pts - q) ** 2).sum(1)
        m = d < melhor_d; melhor_d[m] = d[m]; melhor_s[m] = seg[i] + t[m] * np.sqrt(L2[i])
    return melhor_s, melhor_d, seg[-1]

def _tipo(nome_peca):
    if nome_peca.startswith(("rabo_", "fita_", "biruta_franja_")): return "tira"
    if nome_peca == "biruta": return "biruta"
    if nome_peca == "rabiola_linha": return "rabiola_linha"
    if nome_peca.startswith("biruta_linha_"): return "biruta_linha"
    return None

def montar(pipa, objs, vazio, dg):
    """objs: peças da Cauda (malhas originais). Devolve (armature, malha 'Cauda' com pesos) no espaço da pipa."""
    inv = vazio.matrix_world.inverted()
    pecas = {o.name[len(pipa) + 1:]: o for o in objs}
    # ---- cadeias
    cadeias = []          # dict(nome, pontos (n+1,3), pai=(cadeia, osso) ou None, comp)
    def nova(nome_peca, linha, pai=None):
        seg = np.r_[0, np.cumsum(np.linalg.norm(np.diff(linha, axis=0), axis=1))]; L = seg[-1]
        n = int(min(MAX_OSSOS, max(MIN_OSSOS, round(L / ESPACO))))
        s = np.linspace(0, L, n + 1)
        P = np.stack([np.interp(s, seg, linha[:, k]) for k in range(3)], 1)
        cadeias.append(dict(peca=nome_peca, P=P, pai=pai, L=L, n=n, linha=linha))
        return len(cadeias) - 1
    for nome_peca, o in sorted(pecas.items()):
        t = _tipo(nome_peca)
        if t in ("tira", "biruta", "rabiola_linha") and not nome_peca.startswith("biruta_franja_"): nova(nome_peca, _linha_central(o, inv, t))
    ib = next((i for i, c in enumerate(cadeias) if c["peca"] == "biruta"), None)
    for nome_peca, o in sorted(pecas.items()):
        if nome_peca.startswith("biruta_franja_") and ib is not None:
            nova(nome_peca, _linha_central(o, inv, "tira"), pai=(ib, cadeias[ib]["n"]))
    def osso(c, k): return f"c{c:02d}_{k:02d}"
    # ---- armature
    arm_d = bpy.data.armatures.new(pipa + "_ossos"); arm = bpy.data.objects.new("Ossos", arm_d)
    bpy.context.scene.collection.objects.link(arm)
    bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); bpy.context.view_layer.objects.active = arm
    # 11/11/2026 (1C): contexto explícito — depois de um open_mainfile no mesmo script da fila o contexto fica sem objeto ativo
    # ("Context missing active object" na Raia_estrela_laranja, a 1ª com cauda do export das 16).
    ctx_arm = dict(object=arm, active_object=arm, selected_objects=[arm], selected_editable_objects=[arm])
    with bpy.context.temp_override(**ctx_arm):
        bpy.ops.object.mode_set(mode='EDIT')
    eb = arm_d.edit_bones
    r = eb.new("raiz"); r.head = (0, 0, 0); r.tail = (0, 0, 0.05)
    for c, ch in enumerate(cadeias):
        P = ch["P"]; ant = None
        for k in range(ch["n"] + 1):
            b = eb.new(osso(c, k)); b.head = Vector(P[k])
            d = (P[k + 1] - P[k]) if k < ch["n"] else (P[k] - P[k - 1]) / (np.linalg.norm(P[k] - P[k - 1]) + 1e-9) * 0.02   # ponta: 2 cm
            b.tail = Vector(P[k] + d) if np.linalg.norm(d) > 1e-5 else Vector(P[k] + np.array([0, 0, -0.01]))
            b.use_connect = False; b.use_deform = k < ch["n"]
            if ant is not None: b.parent = ant
            elif ch["pai"] is not None: b.parent = eb[osso(*ch["pai"])]
            else: b.parent = r
            ant = b
    with bpy.context.temp_override(**ctx_arm):
        bpy.ops.object.mode_set(mode='OBJECT')
    # ---- malha avaliada (com espessura) de cada peça + pesos
    copias = []
    def pesos_cadeia(ob, c, s):
        ch = cadeias[c]; x = np.clip(s / max(ch["L"], 1e-6) * ch["n"], 0, ch["n"] - 1e-6); k = np.floor(x).astype(int); t = x - k
        vgs = {}
        for i in range(len(s)):
            for kk, w in ((k[i], 1 - t[i]), (k[i] + 1, t[i])):
                if w < 1e-4: continue
                nm = osso(c, kk)
                if nm not in vgs: vgs[nm] = ob.vertex_groups.get(nm) or ob.vertex_groups.new(name=nm)
                vgs[nm].add([i], float(w), 'ADD')
    for nome_peca, o in sorted(pecas.items()):
        oe = o.evaluated_get(dg); me = bpy.data.meshes.new_from_object(oe, preserve_all_data_layers=True, depsgraph=dg)
        me.transform(inv @ o.matrix_world)
        ob = bpy.data.objects.new("Cauda_tmp", me); bpy.context.scene.collection.objects.link(ob); copias.append(ob)
        V = np.array([tuple(v.co) for v in me.vertices])
        c = next((i for i, ch in enumerate(cadeias) if ch["peca"] == nome_peca), None)
        if c is not None:
            s, _, _ = _proj(V, cadeias[c]["linha"]); pesos_cadeia(ob, c, s); continue
        if nome_peca.startswith("biruta_linha_") and ib is not None:
            s, _, L = _proj(V, _linha_central(o, inv, "biruta_linha")); t = np.clip(s / max(L, 1e-6), 0, 1)
            gr = ob.vertex_groups.new(name="raiz"); gb = ob.vertex_groups.new(name=osso(ib, 0))
            for i in range(len(V)):
                if 1 - t[i] > 1e-4: gr.add([i], float(1 - t[i]), 'REPLACE')
                if t[i] > 1e-4: gb.add([i], float(t[i]), 'REPLACE')
            continue
        # presos: a cadeia mais perto (laço → fitas do mesmo grupo; tira/nó da rabiola → linha da rabiola)
        if nome_peca.startswith("laco_"):
            g = nome_peca.split("_")[1]; cand = [i for i, ch in enumerate(cadeias) if ch["peca"].startswith(f"fita_{g}_")]
        else:
            cand = [i for i, ch in enumerate(cadeias) if ch["peca"] == "rabiola_linha"]
        if not cand: cand = list(range(len(cadeias)))
        cen = V.mean(0, keepdims=True); melhor = min(cand, key=lambda i: _proj(cen, cadeias[i]["linha"])[1][0])
        s, _, _ = _proj(cen, cadeias[melhor]["linha"])
        pesos_cadeia(ob, melhor, np.full(len(V), s[0]))
    bpy.ops.object.select_all(action='DESELECT')
    for ob in copias: ob.select_set(True)
    bpy.context.view_layer.objects.active = copias[0]
    if len(copias) > 1:
        with bpy.context.temp_override(active_object=copias[0], selected_editable_objects=copias, selected_objects=copias):
            bpy.ops.object.join()
    cauda = copias[0]; cauda.name = "Cauda"; cauda.data.name = "Cauda"
    import bmesh
    bm = bmesh.new(); bm.from_mesh(cauda.data); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.to_mesh(cauda.data); bm.free()
    return arm, cauda, [dict(peca=ch["peca"], ossos=ch["n"], comp=round(float(ch["L"]), 3)) for ch in cadeias]

def ligar(arm, cauda):
    """Depois do LOD (decimar mantém os pesos): modificador Armature + pai (pele no glTF)."""
    m = cauda.modifiers.new("ossos", 'ARMATURE'); m.object = arm
    cauda.parent = arm
