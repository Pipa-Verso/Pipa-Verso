# Patch do gerador: assets da referência (portas, caixas, palmeiras, postes, escadas de agarrar)
p = r"D:\Pipa Verse\Pipa-Verse\tools\centro\gerar_centro_blender.py"
s = open(p, encoding="utf-8").read()
def rep(a, b, n=1):
    global s
    c = s.count(a); assert c == n, (c, a[:70]); s = s.replace(a, b)

rep("# ---------------------------------------------------------------- materiais", '''# ---------------------------------------------------------------- assets da referência (02_correcoes_0310.blend, coleção Biblioteca_ref)
ROT = {"S": 0.0, "N": math.pi, "O": -math.pi / 2, "L": math.pi / 2}   # frente do modelo (-Y) -> para fora da parede
def ref_mesh(n): return bpy.data.meshes.get(n)
def instancia(nome, malha, colecao, loc, rz=0.0, esc=1.0, pai=None):
    ob = bpy.data.objects.new(nome, malha); colecao.objects.link(ob)
    if pai is not None: ob.parent = pai
    ob.location = loc; ob.rotation_euler = (0, 0, rz); ob.scale = (esc, esc, esc); return ob
def ponto_lado(lado, u, X0, X1, Y0, Y1, fora):
    """Ponto na face 'lado' (coordenadas locais do prédio), u ao longo da parede, 'fora' metros para fora."""
    if lado == "S": return (u, Y0 - fora)
    if lado == "N": return (u, Y1 + fora)
    if lado == "O": return (X0 - fora, u)
    return (X1 + fora, u)
def caixa_glb(colecao, pai, H, ocupados, X0, X1, Y0, Y1):
    """Caixa d'água da referência: diâmetro 0,9 + 0,1·H (1,0–2,2 m), dentro da laje, sem encostar na casa de máquinas."""
    me = ref_mesh("CaixaGLB")
    if me is None: return None
    D = min(2.2, max(1.0, 0.9 + 0.1 * H)); esc = D / 2.19; r = D / 2 + 0.25
    if X1 - X0 < 2 * r + 1.2 or Y1 - Y0 < 2 * r + 1.2: return None
    for _ in range(60):
        cx = random.uniform(X0 + 0.5 + r, X1 - 0.5 - r); cy = random.uniform(Y0 + 0.5 + r, Y1 - 0.5 - r)
        if all(not (a - r < cx < b + r and c - r < cy < d + r) for a, b, c, d in ocupados):
            return instancia("CaixaDagua", me, colecao, (cx, cy, H), random.uniform(0, 6.28), esc, pai)
    return None

# Escada de agarrar = malha da referência EscadaMao_4089 recortada (degrau a cada 0,25 m contado da laje, 0,18 m da
# parede, meia-largura 0,22, montantes rentes à laje; vão de 0,62 m na mureta) — as medidas das animações aprovadas.
ESC_MAO = {}
def malha_escada_mao(H):
    k = round(H, 2)
    if k in ESC_MAO: return ESC_MAO[k]
    src = bpy.data.meshes.get("EscadaMao_ref")
    if src is None: return None
    TOP, PX, PAREDE = 17.58, -11.3851786, -52.391     # topo, centro e plano da parede da 4089 (parede em +Y, escada para -Y)
    V = [(v.co.x - PX, v.co.y - PAREDE, v.co.z - TOP + H) for v in src.vertices]
    F = []; mi = []
    for pg in src.polygons:
        if max(V[i][2] for i in pg.vertices) < 0.05: continue      # degraus/suportes abaixo do chão saem
        F.append(tuple(pg.vertices)); mi.append(pg.material_index)
    V = [(x, y, 0.0 if z < 0.0 else z) for x, y, z in V]           # pé dos montantes no chão
    me = bpy.data.meshes.new(f"EscadaMao_H{k:.2f}"); me.from_pydata(V, [], F)
    for m_ in src.materials: me.materials.append(m_)
    me.polygons.foreach_set("material_index", mi); me.validate(); me.update()
    me.use_fake_user = False
    ESC_MAO[k] = me; return me

# ---------------------------------------------------------------- materiais''')

rep('''    m = Malha()
    m.box(X0, X1, Y0, Y1, 0, H + (0 if telha else H_PLATIBANDA), 0, topo=telha)
    if not telha:
        m.quad_z(X0 + 0.3, X1 - 0.3, Y0 + 0.3, Y1 - 0.3, H, 1)        # laje da cobertura (dentro da platibanda)
        m.box(X0 + 0.3, X1 - 0.3, Y0 + 0.3, Y1 - 0.3, H, H + H_PLATIBANDA, 0, topo=False)  # face interna da platibanda
    m.objeto("Corpo", [pm, M["laje"]], colecao, pai=e)''', '''    # escada de agarrar até o terraço (prédios de 2 andares com laje): de preferência lado sem rua, 2 m livres na frente
    esc = None
    if not telha and andares == 2 and H <= 8.5 and random.random() < 0.5 and ref_mesh("EscadaMao_ref") is not None:
        for lado in sorted("SNOL", key=lambda l: (l in lados, random.random())):
            Lw = (X1 - X0) if lado in "SN" else (Y1 - Y0)
            if Lw < 4: continue
            u = (X0 if lado in "SN" else Y0) + Lw * random.choice((0.2, 0.8))
            ax, ay = ponto_lado(lado, u, X0, X1, Y0, Y1, 0.0); bx, by = ponto_lado(lado, u, X0, X1, Y0, Y1, 2.0)
            zx0, zx1 = cx + min(ax, bx), cx + max(ax, bx); zy0, zy1 = cy + min(ay, by), cy + max(ay, by)
            if lado in "SN": zx0, zx1 = cx + u - 0.7, cx + u + 0.7
            else: zy0, zy1 = cy + u - 0.7, cy + u + 0.7
            if lado == "S": zy1 -= 0.3
            if lado == "N": zy0 += 0.3
            if lado == "O": zx1 -= 0.3
            if lado == "L": zx0 += 0.3
            if vazio(rua_mask, zx0, zx1, zy0, zy1) and vazio(ocup, zx0, zx1, zy0, zy1):
                esc = (lado, u); marca(ocup, zx0, zx1, zy0, zy1); break
    m = Malha()
    m.box(X0, X1, Y0, Y1, 0, H, 0, topo=telha)
    if not telha:
        m.quad_z(X0, X1, Y0, Y1, H + 0.001, 1)        # laje da cobertura
        t_ = 0.2; hp_ = H_PLATIBANDA
        for lado in "SNOL":
            if lado in "SN":
                ya, yb = (Y0, Y0 + t_) if lado == "S" else (Y1 - t_, Y1); pecas = [(X0, X1)]
            else:
                xa, xb = (X0, X0 + t_) if lado == "O" else (X1 - t_, X1); pecas = [(Y0 + t_, Y1 - t_)]
            if esc and esc[0] == lado:
                a, b = pecas[0]; pecas = [(a, esc[1] - 0.31), (esc[1] + 0.31, b)]   # vão de 0,62 m
            for a, b in pecas:
                if b - a < 0.05: continue
                if lado in "SN": m.box(a, b, ya, yb, H, H + hp_, 0)
                else: m.box(xa, xb, a, b, H, H + hp_, 0)
    m.objeto("Corpo", [pm, M["laje"]], colecao, pai=e)
    if esc:
        me_e = malha_escada_mao(H)
        if me_e:
            ex, ey = ponto_lado(esc[0], esc[1], X0, X1, Y0, Y1, 0.0)
            ob = instancia("EscadaMao", me_e, colecao, (ex, ey, 0.0), ROT[esc[0]], 1.0, e)
            ob["escada_mao"] = json.dumps(dict(lado=esc[0], topo=H + ALT_CALCADA, chao=ALT_CALCADA, passo=0.25, afasta=0.18, meia_largura=0.22, vao_mureta=0.62))''')

rep('''                    else:
                        janela(mj, lado, u, z + 1.0, 1.2, 1.4, X0, X1, Y0, Y1, mi_esq, 1)''', '''                    elif not (esc and esc[0] == lado and abs(u - esc[1]) < 1.1):
                        janela(mj, lado, u, z + 1.0, 1.2, 1.4, X0, X1, Y0, Y1, mi_esq, 1)''')
rep('''                else:
                    for k in range(n):
                        janela(mj, lado, u0 + passo * (k + 0.5), 1.3, 1.2, 1.4, X0, X1, Y0, Y1, mi_esq, 1)''', '''                else:
                    for k in range(n):
                        if esc and esc[0] == lado and abs(u0 + passo * (k + 0.5) - esc[1]) < 1.1: continue
                        janela(mj, lado, u0 + passo * (k + 0.5), 1.3, 1.2, 1.4, X0, X1, Y0, Y1, mi_esq, 1)''')

# vitrines deixam o vão da porta livre; porta GLB da referência + vasos no chão
rep('''                    nv = max(1, int(L / 4.5)); pv = L / nv
                    for k in range(nv):
                        u = u0 + pv * (k + 0.5); w = pv - 0.8''', '''                    nv = max(1, int(L / 4.5)); pv = L / nv
                    um = u0 + L / 2
                    for k in range(nv):
                        u = u0 + pv * (k + 0.5); w = pv - 0.8
                        if abs(u - um) < (w / 2 + 0.9):           # vitrine que cruza a porta: vira duas meias vitrines
                            for uu, ww in ((um - 0.9 - (um - 0.9 - (u - w / 2)) / 2, um - 0.9 - (u - w / 2)), (um + 0.9 + ((u + w / 2) - um - 0.9) / 2, (u + w / 2) - um - 0.9)):
                                if ww > 0.8: janela(comercio, lado, uu, 0.5, ww, 3.0, X0, X1, Y0, Y1, 2, 1, peit=False)
                            continue''')
rep('''                    um = u0 + L / 2
                    janela(comercio, lado, um, 0.0, 1.2, 2.4, X0, X1, Y0, Y1, 2, 3, peit=False)''', '''                    nome_p = "AbGLB_porta_predio" if andares >= 4 else "AbGLB_porta_loja"
                    if ref_mesh(nome_p):
                        px_, py_ = ponto_lado(lado, um, X0, X1, Y0, Y1, 0.06)
                        instancia("Porta", ref_mesh(nome_p), colecao, (px_, py_, 0.0), ROT[lado], 1.0, e)
                        for sgn in (-1, 1):   # vasos no chão dos dois lados da porta
                            pl = ref_mesh(random.choice(["PlantaGLB_dypsis", "PlantaGLB_strelitzia_lite", "PlantaGLB_yucca_lite"]))
                            if pl and random.random() < 0.5:
                                vx, vy = ponto_lado(lado, um + sgn * 1.3, X0, X1, Y0, Y1, 0.55)
                                instancia("Vaso", pl, colecao, (vx, vy, 0.0), random.uniform(0, 6.28), 0.9, e)
                    else:
                        janela(comercio, lado, um, 0.0, 1.2, 2.4, X0, X1, Y0, Y1, 2, 3, peit=False)''')

rep('''        mk.box(kx, kx + w, ky, ky + d, H, H + 2.6, 0)
        mk.objeto("CasaMaquinas", [pm], colecao, pai=e)
        mc = Malha(); r = 0.9 if andares < 7 else 1.2''', '''        mk.box(kx, kx + w, ky, ky + d, H, H + 2.6, 0)
        mk.objeto("CasaMaquinas", [pm], colecao, pai=e)
        ocupados = [(kx, kx + w, ky, ky + d)]
        if esc:
            gx, gy = ponto_lado(esc[0], esc[1], X0, X1, Y0, Y1, -1.0); ocupados.append((gx - 1.0, gx + 1.0, gy - 1.0, gy + 1.0))
        if caixa_glb(colecao, e, H, ocupados, X0, X1, Y0, Y1) is not None:
            marca(ocup, x0, x1, y0, y1); e["planta"] = json.dumps(dict(x0=x0, x1=x1, y0=y0, y1=y1, altura=H, andares=andares)); return e
        mc = Malha(); r = 0.9 if andares < 7 else 1.2''')
rep('''    mc = Malha(); mc.cil(X1 - 3, Y1 - 3, H, H + 2.6, 1.3, 1.2, 12, 0, topo=True)
    mc.objeto("CaixaDagua", [M["caixa"]], colecao, pai=e)''', '''    kx0, ky0 = X0 + 1.5, Y0 + 1.5
    if caixa_glb(colecao, e, H, [(kx0, kx0 + min(6, (X1 - X0) * 0.4), ky0, ky0 + min(5, (Y1 - Y0) * 0.4))], X0, X1, Y0, Y1) is None:
        mc = Malha(); mc.cil(X1 - 3, Y1 - 3, H, H + 2.6, 1.3, 1.2, 12, 0, topo=True)
        mc.objeto("CaixaDagua", [M["caixa"]], colecao, pai=e)''')

rep('''    me = random.choice(PALMAS[:4]) if tipo == "palmeira" else random.choice(PALMAS[4:])
    ARV_N[0] += 1''', '''    refs = [bpy.data.meshes.get(n) for n in ("palmeira", "palmeira.001", "palmeira.002", "palmeira.003")]
    refs = [r_ for r_ in refs if r_]
    if tipo == "palmeira" and refs:
        me = random.choice(refs); ARV_N[0] += 1
        zmin = min(v.co.z for v in me.vertices); s = random.uniform(0.85, 1.1)
        ob = bpy.data.objects.new(f"Palmeira_{ARV_N[0]:03d}", me)
        ob.location = (x, y, ALT_CALCADA - zmin * s); ob.rotation_euler = (0, 0, random.uniform(0, 6.28)); ob.scale = (s, s, s)
        c.objects.link(ob); marca(ocup, x - 0.4, x + 0.4, y - 0.4, y + 0.4); return ob
    me = random.choice(PALMAS[:4]) if tipo == "palmeira" else random.choice(PALMAS[4:])
    ARV_N[0] += 1''')

rep('''def quadra_de(x, y):''', '''def etapa_postes():
    """Postes da referência (9 m; braço para -X local) na calçada a 0,6 m do meio-fio, a cada ~30 m, braço sobre a rua."""
    c = col("Postes", col("Centro")); n = 0
    simples, caixa = ref_mesh("PosteGLB_Simples"), ref_mesh("PosteGLB_ComCaixa")
    if simples is None: print("sem PosteGLB na biblioteca"); return
    passo = 30.0
    for r in RUAS:
        if r["eixo"] == "v": lados_ = [(r["x0"] - 0.6, math.pi), (r["x1"] + 0.6, 0.0)]; a, b = r["y0"], r["y1"]
        else: lados_ = [(r["y0"] - 0.6, -math.pi / 2), (r["y1"] + 0.6, math.pi / 2)]; a, b = r["x0"], r["x1"]
        for i_l, (f, rot) in enumerate(lados_):
            t = a + (8.0 if i_l == 0 else 8.0 + passo / 2)
            while t < b - 6:
                x, y = (f, t) if r["eixo"] == "v" else (t, f)
                livre_ = vazio(rua_mask, x - 0.35, x + 0.35, y - 0.35, y + 0.35) and vazio(ocup, x - 1.0, x + 1.0, y - 1.0, y + 1.0)
                if r["eixo"] == "v": longe = vazio(rua_mask, x - 4, x - 1.0, y - 5, y + 5) if i_l == 0 else vazio(rua_mask, x + 1.0, x + 4, y - 5, y + 5)
                else: longe = vazio(rua_mask, x - 5, x + 5, y - 4, y - 1.0) if i_l == 0 else vazio(rua_mask, x - 5, x + 5, y + 1.0, y + 4)
                if livre_ and longe:
                    n += 1
                    instancia(f"Poste_{n:03d}", caixa if (caixa and n % 6 == 0) else simples, c, (x, y, ALT_CALCADA), rot)
                    marca(ocup, x - 0.4, x + 0.4, y - 0.4, y + 0.4); t += passo
                else:
                    t += 3.0
    print("postes:", n)

def quadra_de(x, y):''')
rep('''"canteiros": etapa_canteiros, "quadras": etapa_quadras,''', '''"canteiros": etapa_canteiros, "quadras": etapa_quadras, "postes": etapa_postes,''')
# contagem de escadas no fim
rep('''    print("prédios comuns:", n, "torres:", len(TORRES))''', '''    print("prédios comuns:", n, "torres:", len(TORRES), "escadas de agarrar:", len([o for o in bpy.data.objects if o.name.startswith("EscadaMao")]))''')
open(p, "w", encoding="utf-8").write(s)
print("patch ok")
