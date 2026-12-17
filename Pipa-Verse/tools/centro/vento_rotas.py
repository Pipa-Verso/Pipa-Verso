# ---------------------------------------------------------------- vento, pontos de pipa e rotas (marcados pela geometria)
# Vento global do jogo (Vento.cs): 7 m/s a 20 m, direcao 20° (0 = para −Z da Unity = −Y do Blender), rajadas 0,25.
VENTO_DIR_GRAUS = 20.0
VD = (-math.sin(math.radians(VENTO_DIR_GRAUS)), -math.cos(math.radians(VENTO_DIR_GRAUS)))   # para onde sopra (Blender XY)
VENTO = []; PONTOS_PIPA = []; ROTAS = []

def predios_info():
    out = []
    for e in bpy.data.objects:
        if e.type == 'EMPTY' and "planta" in e.keys() and e.name.startswith(("Predio_", "Torre_", "Terraco_")):
            p = json.loads(e["planta"]); out.append(dict(nome=e.name, x0=p["x0"], x1=p["x1"], y0=p["y0"], y1=p["y1"], h=p["altura"] + ALT_CALCADA))
    return out

def caixa_vento(nome, tipo, fator, cx, cy, sx, sy, h, colecao, rz=0.0, obs=""):
    """Volume de vento: caixa em arame (não renderiza), com props para o jogo."""
    m = Malha(); m.box(-sx / 2, sx / 2, -sy / 2, sy / 2, 0, h, 0, fundo=True)
    ob = m.objeto(nome, [M["vento_" + tipo]], colecao)
    ob.location = (cx, cy, ALT_CALCADA); ob.rotation_euler = (0, 0, rz)
    ob.display_type = 'WIRE'; ob.hide_render = True
    ob["vento"] = json.dumps(dict(tipo=tipo, fator=fator, obs=obs))
    VENTO.append(dict(nome=nome, tipo=tipo, fator=fator, centro=[round(cx, 2), round(cy, 2), round(ALT_CALCADA + h / 2, 2)],
                      tamanho=[round(sx, 2), round(sy, 2), round(h, 2)], giro_z_graus=round(math.degrees(rz), 1), obs=obs))
    return ob

def etapa_vento():
    c = col("Vento", col("Centro"))
    for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    VENTO.clear(); PONTOS_PIPA.clear()
    P_ = predios_info()
    ang_v = math.atan2(VD[1], VD[0])
    # 1) abrigos: a sotavento de cada prédio com h ≥ 12 m, comprimento 2·h (máx. 70 m), largura do prédio perpendicular ao vento
    for p in P_:
        if p["h"] < 12: continue
        w = abs((p["x1"] - p["x0"]) * VD[1]) + abs((p["y1"] - p["y0"]) * VD[0])           # largura projetada ⟂ vento
        L = min(2.0 * p["h"], 70.0)
        cx = (p["x0"] + p["x1"]) / 2; cy = (p["y0"] + p["y1"]) / 2
        r = 0.5 * (abs((p["x1"] - p["x0"]) * VD[0]) + abs((p["y1"] - p["y0"]) * VD[1]))  # meia profundidade ao longo do vento
        d = r + L / 2
        caixa_vento(f"Vento_Abrigo_{p['nome']}", "abrigo", round(max(0.3, 1.0 - 0.012 * p["h"]), 2), cx + VD[0] * d, cy + VD[1] * d, L, w, p["h"] * 0.8, c,
                    ang_v, "esteira do prédio: vento fraco e virando")
    # 2) corredores: ruas com eixo a ≤ 35° do vento, ladeadas por prédios com altura média ≥ 15 m
    for r in RUAS:
        eixo = (0.0, 1.0) if r["eixo"] == "v" else (1.0, 0.0)
        cosang = abs(eixo[0] * VD[0] + eixo[1] * VD[1])
        larg = (r["x1"] - r["x0"]) if r["eixo"] == "v" else (r["y1"] - r["y0"])
        comp = (r["y1"] - r["y0"]) if r["eixo"] == "v" else (r["x1"] - r["x0"])
        viz = [p for p in P_ if (r["eixo"] == "v" and min(abs(p["x1"] - r["x0"]), abs(p["x0"] - r["x1"])) < CALCADA + 1 and p["y1"] > r["y0"] and p["y0"] < r["y1"]) or
               (r["eixo"] == "h" and min(abs(p["y1"] - r["y0"]), abs(p["y0"] - r["y1"])) < CALCADA + 1 and p["x1"] > r["x0"] and p["x0"] < r["x1"])]
        if not viz: continue
        hm = sum(p["h"] for p in viz) / len(viz)
        if cosang >= math.cos(math.radians(35)) and hm >= 15:
            fator = round(min(1.5, 1.0 + 0.15 * hm / (larg + 2 * CALCADA)), 2)
            cx, cy = (r["x0"] + r["x1"]) / 2, (r["y0"] + r["y1"]) / 2
            sx, sy = (larg + 2 * CALCADA, comp) if r["eixo"] == "v" else (comp, larg + 2 * CALCADA)
            caixa_vento(f"Vento_Corredor_{r['nome']}", "corredor", fator, cx, cy, sx, sy, hm, c, 0.0, f"rua alinhada ao vento, H/W = {hm / (larg + 2 * CALCADA):.1f}")
        elif cosang < math.cos(math.radians(55)) and hm >= 15:
            cx, cy = (r["x0"] + r["x1"]) / 2, (r["y0"] + r["y1"]) / 2
            sx, sy = (larg + 2 * CALCADA, comp) if r["eixo"] == "v" else (comp, larg + 2 * CALCADA)
            caixa_vento(f"Vento_RuaTransversal_{r['nome']}", "abrigo", 0.6, cx, cy, sx, sy, hm * 0.7, c, 0.0, "rua cruzando o vento entre prédios altos: vento passa por cima")
    # 3) esquinas a barlavento das torres (h ≥ 40 m): aceleração nas duas quinas laterais
    for p in P_:
        if p["h"] < 40: continue
        cx = (p["x0"] + p["x1"]) / 2; cy = (p["y0"] + p["y1"]) / 2
        cantos = [(p["x0"], p["y0"]), (p["x0"], p["y1"]), (p["x1"], p["y0"]), (p["x1"], p["y1"])]
        # quinas laterais = as duas com menor |projeção no vento| relativa
        cantos.sort(key=lambda q: abs((q[0] - cx) * VD[0] + (q[1] - cy) * VD[1]))
        for i, (qx, qy) in enumerate(cantos[:2]):
            ox, oy = (qx - cx), (qy - cy); n_ = math.hypot(ox, oy) or 1
            caixa_vento(f"Vento_Esquina_{p['nome']}_{i + 1}", "esquina", 1.4, qx + ox / n_ * 4, qy + oy / n_ * 4, 8, 8, min(p["h"], 30), c, 0.0, "quina de torre: rajada forte e mudança de direção")
    print("volumes de vento:", len(VENTO), {t: sum(1 for v in VENTO if v["tipo"] == t) for t in ("corredor", "abrigo", "esquina")})
    etapa_pontos_pipa(P_)

def dentro_abrigo(x, y):
    for v in VENTO:
        if v["tipo"] != "abrigo": continue
        cx, cy = v["centro"][0], v["centro"][1]; a = math.radians(v["giro_z_graus"])
        lx = (x - cx) * math.cos(a) + (y - cy) * math.sin(a); ly = -(x - cx) * math.sin(a) + (y - cy) * math.cos(a)
        if abs(lx) <= v["tamanho"][0] / 2 and abs(ly) <= v["tamanho"][1] / 2: return True
    return False

def etapa_pontos_pipa(P_):
    """Pontos de soltar pipa: terraços + espaços abertos no chão (≥ 10 m de prédio, fora de abrigo, céu livre a barlavento)."""
    c = col("PontosPipa", col("Centro"))
    for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    for t in TERRACOS:
        PONTOS_PIPA.append(dict(nome="PontoPipa_" + t["nome"], x=round(t["x"], 2), y=round(t["y"], 2), z=round(t["topo"], 2), tipo="terraço"))
    cands = []
    for _ in range(6000):
        x = random.uniform(LIM["x0"] + 6, LIM["x1"] - 6); y = random.uniform(LIM["y0"] + 6, LIM["y1"] - 6)
        if not vazio(ocup, x - 6, x + 6, y - 6, y + 6): continue
        if not vazio(rua_mask, x - 2, x + 2, y - 2, y + 2) and not any(k["x0"] <= x <= k["x1"] and k["y0"] <= y <= k["y1"] for k in CANT): continue
        if dentro_abrigo(x, y): continue
        dmin = min((max(p["x0"] - x, 0, x - p["x1"]) ** 2 + max(p["y0"] - y, 0, y - p["y1"]) ** 2) ** 0.5 for p in P_)
        if dmin < 10: continue
        # céu livre a barlavento: nenhum prédio com h > 10 m nos 30 m de onde o vento vem
        bloqueado = False
        for s in range(5, 31, 5):
            ux, uy = x - VD[0] * s, y - VD[1] * s
            if any(p["x0"] <= ux <= p["x1"] and p["y0"] <= uy <= p["y1"] and p["h"] > 10 for p in P_): bloqueado = True; break
        if bloqueado: continue
        cands.append((dmin, x, y))
    cands.sort(reverse=True); escolhidos = []
    for dmin, x, y in cands:
        if all(math.hypot(x - a, y - b) > 35 for a, b in escolhidos): escolhidos.append((x, y))
        if len(escolhidos) >= 10: break
    for i, (x, y) in enumerate(escolhidos):
        PONTOS_PIPA.append(dict(nome=f"PontoPipa_Chao_{i + 1:02d}", x=round(x, 2), y=round(y, 2), z=ALT_CALCADA, tipo="chão aberto"))
    for p in PONTOS_PIPA:
        if p["tipo"] == "terraço": continue
        o = bpy.data.objects.new(p["nome"], None); o.empty_display_type = 'CONE'; o.empty_display_size = 1.5
        o.location = (p["x"], p["y"], p["z"]); c.objects.link(o)
    print("pontos de pipa:", len(PONTOS_PIPA), "(terraços", len(TERRACOS), ")")

def etapa_rotas():
    """Rota direta cronometrável (norte–sul pela calçada oeste da avenida) + direta leste–oeste + 2 alternativas."""
    c = col("Rotas", col("Centro"))
    for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    ROTAS.clear()
    xa = AV_X0 - 1.6                                         # calçada oeste da avenida
    ybul = (CANT[1]["y0"] + CANT[1]["y1"]) / 2
    def rua(n): return [r for r in RUAS if r["nome"] == n][0]
    so_v1, no_v1 = rua("SO_v1"), rua("NO_v1")
    rotas = {
        "Rota_direta_NS": [(xa, LIM["y0"] + 1), (xa, LIM["y1"] - 1)],
        "Rota_direta_LO": [(LIM["x0"] + 1, ybul), (LIM["x1"] - 1, ybul)],
        "Rota_alternativa_ruas_oeste": [(xa, LIM["y0"] + 1), (xa, rua("SO_h5")["y1"] + 1.6), ((so_v1["x0"] + so_v1["x1"]) / 2 + 3, rua("SO_h5")["y1"] + 1.6),
                                        ((so_v1["x0"] + so_v1["x1"]) / 2 + 3, ybul), ((no_v1["x0"] + no_v1["x1"]) / 2 + 3, ybul), ((no_v1["x0"] + no_v1["x1"]) / 2 + 3, LIM["y1"] - 1)],
        "Rota_alternativa_leste": [(-xa, LIM["y0"] + 1), (-xa, ybul), (LIM["x1"] - 12, ybul), (LIM["x1"] - 12, LIM["y1"] - 1)],
    }
    for nome, pts in rotas.items():
        cu = bpy.data.curves.new(nome, 'CURVE'); cu.dimensions = '3D'; sp = cu.splines.new('POLY'); sp.points.add(len(pts) - 1)
        for i, (x, y) in enumerate(pts): sp.points[i].co = (x, y, ALT_CALCADA + 0.3, 1)
        cu.bevel_depth = 0.25
        ob = bpy.data.objects.new(nome, cu); c.objects.link(ob); ob.hide_render = True
        ob.data.materials.append(M["rota"])
        L = sum(math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(pts[:-1], pts[1:]))
        ROTAS.append(dict(nome=nome, comprimento_m=round(L, 1), tempo_correndo_s=round(L / 5.2, 1), tempo_andando_s=round(L / 2.0, 1), pontos=[[round(x, 2), round(y, 2)] for x, y in pts]))
    print("rotas:", [(r["nome"], r["comprimento_m"], r["tempo_correndo_s"]) for r in ROTAS])

def etapa_dados():
    """Grava tools/centro/centro_dados.json (Blender: X leste, Y norte, Z cima; Unity = (x, z, y))."""
    P_ = predios_info()
    esc_m = []; esc_l = []; ints = []
    for o in bpy.data.objects:
        if "escada_mao" in o.keys() and o.parent:
            d = json.loads(o["escada_mao"]); w = o.matrix_world.translation; d.update(pai=o.parent.name, x=round(w.x, 3), y=round(w.y, 3), giro_z_graus=round(math.degrees(o.matrix_world.to_euler().z), 1)); esc_m.append(d)
        if "escada_laje" in o.keys():
            d = json.loads(o["escada_laje"]); d.update(terraco=o.name); esc_l.append(d)
        if "interior" in o.keys():
            p = json.loads(o["planta"]); ints.append(dict(tipo=o["interior"], predio=o.name, **{k: round(v, 2) for k, v in p.items() if k in ("x0", "x1", "y0", "y1")}))
    dados = dict(
        escala="1 unidade = 1 m; Blender X leste, Y norte, Z cima; Unity = (x, z, y)",
        limites=LIM, calcada=dict(largura=CALCADA, altura=ALT_CALCADA),
        jogador=dict(andar=2.0, correr=5.2, altura=1.84, raio=0.32, degrau_max=0.2, rampa_max_graus=50),
        vento_global=dict(velocidade_20m=7.0, direcao_graus=VENTO_DIR_GRAUS, rajadas=0.25, vetor_blender=[round(VD[0], 3), round(VD[1], 3)]),
        ruas=RUAS, canteiros=CANT, predios=[dict(nome=p["nome"], x0=round(p["x0"], 2), x1=round(p["x1"], 2), y0=round(p["y0"], 2), y1=round(p["y1"], 2), altura=round(p["h"], 2)) for p in P_],
        escadas_mao=esc_m, escadas_laje=esc_l, interiores=ints, vento=VENTO, pontos_pipa=PONTOS_PIPA, rotas=ROTAS)
    json.dump(dados, open(os.path.join(PASTA, "centro_dados.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("dados:", len(P_), "construções,", len(esc_m), "escadas de agarrar,", len(esc_l), "escadas de laje,", len(ints), "interiores")
