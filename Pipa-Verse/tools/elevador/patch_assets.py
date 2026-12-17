import io
p = "gerar_elevador_t3.py"; s = io.open(p, encoding="utf-8").read()
def t(a, b):
    global s
    assert s.count(a) == 1, a[:80]; s = s.replace(a, b)

t('''CAB_L, CAB_P, CAB_H, VAO = 2.0, 1.6, 2.5, 1.1  # cabine: largura, profundidade, altura; vão da porta''',
'''# elevador do Eduardo (Elementos Cenario/Dentro das torres/Elevator_t3.blend): cabine 1,74 × 1,89 × 2,57, vão 1,37 × 2,37,
# portas de 0,89 que abrem até ±1,58 do eixo; frente das portas a 1,056 do centro da cabine
VAO, H_VAO, FRENTE_PORTA, CURSO = 1.37, 2.375, 1.056, 0.68
ASSETS = r"D:/Pipa Verse/Pipa-Verse/Elementos Cenario/Dentro das torres/"''')
t('''d0, d1 = XC - VAO / 2, XC + VAO / 2; HP = CHAO + 2.2''', '''d0, d1 = XC - VAO / 2, XC + VAO / 2; HP = CHAO + H_VAO''')
t('''# portas de correr da parada (2 folhas de inox) — no Unity abrem para os lados
for k, (a, b) in enumerate(((d0, XC), (XC, d1))):
    cx(f"Porta_Terreo_{k}", a + 0.003, b - 0.003, YF - 0.12, YF - 0.08, CHAO + 0.01, HP, m_inox)
''', '')
a0 = s.index('cx("Balcao_Frente"'); a1 = s.index('cx("Tapete"')
s = s[:a0] + '''# móveis do Eduardo (GLB): importados de novo a cada geração, intactos (só posição/giro; o sofá vem em polegadas)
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
''' + s[a1:]
a0 = s.index('# ================================================================ cabine (mesma peça no térreo e no topo)')
a1 = s.index('# ================================================================ topo: casa de máquinas')
s = s[:a0] + '''# ================================================================ elevador do Eduardo (mesma peça no térreo e no topo)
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
        if o.type == 'MESH':
            m = m_por_obj.get(base, m_digito if (base.startswith("n") or base.startswith("arrow")) else m_inox)
            for sl in o.material_slots: sl.material = m
        if base in ("Door_left", "Door_right"):
            lado = 1.0 if base == "Door_left" else -1.0
            o["abre_x"] = lado
            mw = o.matrix_world.copy(); mw.translation.x -= CURSO * lado; o.matrix_world = mw   # fecha: as folhas se encontram no meio
        if base.startswith("n") and base[1:].isdigit():
            o.hide_set(base != digito); o.hide_render = base != digito
    g.location = centro; g.rotation_euler = (0, 0, math.radians(giro))
    bpy.context.view_layer.update()
    return g

YCAB = YF - 0.2 - 0.01 - FRENTE_PORTA
cab_t = elevador("Elevador_Terreo", (XC, YCAB, CHAO), 0, "n0")
# poço em volta (as portas abertas correm até ±1,58: paredes do poço além disso)
cx("Poco_Esq", XC - 1.85, XC - 1.65, YCAB - 1.2, YF - 0.2, CHAO, CHAO + 3.0, m_cinza)
cx("Poco_Dir", XC + 1.65, XC + 1.85, YCAB - 1.2, YF - 0.2, CHAO, CHAO + 3.0, m_cinza)
cx("Poco_Fundo", XC - 1.85, XC + 1.85, YCAB - 1.4, YCAB - 1.2, CHAO, CHAO + 3.0, m_cinza)

''' + s[a1:]
t('''q0, q1 = yc_top - VAO / 2, yc_top + VAO / 2; HT = CM_Z0 + 2.2''', '''q0, q1 = yc_top - VAO / 2, yc_top + VAO / 2; HT = CM_Z0 + H_VAO''')
t('''for k, (a, b) in enumerate(((q0, yc_top), (yc_top, q1))):
    cx(f"Porta_Topo_{k}", CM_X0 + 0.02, CM_X0 + 0.06, a + 0.003, b - 0.003, CM_Z0 + 0.01, HT, m_inox)
''', '')
t('''cx("CM_Mostrador", CM_X0 - 0.03, CM_X0, yc_top - 0.25, yc_top + 0.25, HT + 0.25, HT + 0.5, m_tela)''', '''cx("CM_Mostrador", CM_X0 - 0.03, CM_X0, yc_top - 0.25, yc_top + 0.25, HT + 0.12, HT + 0.37, m_tela)''')
t('''(CM_X0 - 0.035, yc_top, HT + 0.375), m_digito''', '''(CM_X0 - 0.035, yc_top, HT + 0.245), m_digito''')
a0 = s.index('# cabine do topo logo atrás da porta'); a1 = s.index('cx("CM_Luz_Porta"')
s = s[:a0] + '''# elevador do topo logo atrás da porta (portas para −X = giro +90°)
XCAB = CM_X0 + e + 0.01 + FRENTE_PORTA
cab_c = elevador("Elevador_Topo", (XCAB, yc_top, CM_Z0), 90, "n9")
cx("CM_Parede_Interna", XCAB + 1.15, XCAB + 1.35, CM_Y0, CM_Y1, CM_Z0, CM_Z1, m_cinza)
''' + s[a1:]
t('''cx("CM_Luz_Porta", CM_X0 - 0.12, CM_X0, q0, q1, HT + 0.62, HT + 0.66, m_luz)''', '''cx("CM_Luz_Porta", CM_X0 - 0.12, CM_X0, q0, q1, HT + 0.5, HT + 0.54, m_luz)''')
t('''marco("Cabine_Terreo_Centro", XC, YF - 0.2 - 0.04 - CAB_P / 2, CHAO)''', '''marco("Cabine_Terreo_Centro", XC, YCAB, CHAO)''')
t('''marco("Cabine_Topo_Centro", CM_X0 + e + 0.04 + CAB_P / 2, yc_top, CM_Z0)''', '''marco("Cabine_Topo_Centro", XCAB, yc_top, CM_Z0)''')
t('''col = L.colecao(f"Elevador_{T}")''', '''ref = bpy.data.collections.get("Ref_Assets_T3")
if ref: L.limpar_colecao(ref); bpy.data.collections.remove(ref)
col = L.colecao(f"Elevador_{T}")''')
io.open(p, "w", encoding="utf-8").write(s); print("ok")
