import io
p = "gerar_elevador_torres.py"; s = io.open(p, encoding="utf-8").read()
def t(a, b):
    global s
    assert s.count(a) == 1, a[:90]; s = s.replace(a, b)

# T8 (redonda): volume de entrada saliente, recepção de 8 m, casa de máquinas nova no anel do telhado (porta ao longo do anel)
t('''TORRES = globals().get("TORRES") or''', '''# torre redonda T8: centro (449,26; 369,965), raio 9,96, telhado 73,65; tambor da cúpula com raio ≈ 5,67
ESPECIAL = {"T8": {"LW": 8.0, "vest": 1.0,
                   "cm": ((449.26 - 9.4, 369.965 - 1.3, 73.65), (449.26 - 5.8, 369.965 + 1.3, 76.65)), "cm_face": "N"}}
TORRES = globals().get("TORRES") or''')
t('''    corpo = peca("Corpo")[0]; cmaq = peca("CasaMaquinas")[0]''', '''    esp_ = ESPECIAL.get(T, {})
    corpo = peca("Corpo")[0]; cmaqs = peca("CasaMaquinas"); cmaq = cmaqs[0] if cmaqs else None''')
t('''    m_cinza = cmaq.data.materials[0]''', '''    m_cinza = cmaq.data.materials[0] if cmaq else next(m for m in corpo.data.materials if m and m.name.startswith("Parede"))''')
t('''    marqs = peca("Marquise"); m_concreto = next((m for o in marqs for m in o.data.materials if m and m.name.startswith("Concreto")), m_cinza)''',
  '''    marqs = peca("Marquise"); m_concreto = next((m for o in marqs + [corpo] for m in o.data.materials if m and m.name.startswith("Concreto")), m_cinza)''')
t('''    LW = min(LARG_LOBBY, comp_face - 4.0); PD = min(PROF_LOBBY, prof_torre - 4.5)
    X0, X1, YN, YF = -LW / 2, LW / 2, 0.0, -PD''', '''    LW = esp_.get("LW", min(LARG_LOBBY, comp_face - 4.0)); PD = min(PROF_LOBBY, prof_torre - 4.5)
    VEST = esp_.get("vest", 0.0)                 # frente de vidro avançada (volume de entrada saliente, torre redonda)
    X0, X1, YN, YF = -LW / 2, LW / 2, VEST, -PD + VEST''')
t('''    cmaq_bb = bb_mundo([cmaq])''', '''    cmaq_bb = bb_mundo([cmaq]) if cmaq else (Vector(esp_["cm"][0]), Vector(esp_["cm"][1]))''')
t('''    fcm = max(cand, key=lambda f: faces_cm[f][0].dot((centro_teto - Vector((faces_cm[f][1], faces_cm[f][2]))).normalized()))''',
  '''    fcm = esp_.get("cm_face") or max(cand, key=lambda f: faces_cm[f][0].dot((centro_teto - Vector((faces_cm[f][1], faces_cm[f][2]))).normalized()))''')
t('''    cmaq.hide_set(True); cmaq.hide_render = True''', '''    if cmaq: cmaq.hide_set(True); cmaq.hide_render = True''')
# volume de entrada saliente (só quando VEST > 0): laterais de pedra que entram na parede curva + laje por cima
t('''    # ---- entrada (vitrine igual às lojas) e letreiro''', '''    if VEST > 0:
        prof_in = -1.4                           # até onde as laterais entram na parede curva
        for nome_, u0, u1 in (("Vest_Lado_Esq", X0 - 0.3, X0), ("Vest_Lado_Dir", X1, X1 + 0.3)):
            o_ = cx(nome_, u0, u1, prof_in, YN + 0.05, CHAO, CHAO + H_LOBBY + 0.2, m_concreto)
        cx("Vest_Laje", X0 - 0.3, X1 + 0.3, prof_in, YN + 0.5, CHAO + H_LOBBY, 4.35, m_concreto)
        ORIGT = torre.matrix_world.translation
        for o_ in [x for x in col.objects if x.name.startswith(f"{T}_Vest_")]:
            me_ = o_.data; uv_ = me_.uv_layers.active or me_.uv_layers.new(); Mo = o_.matrix_world
            for f_ in me_.polygons:
                n_ = Mo.to_3x3() @ f_.normal; aa = [abs(n_.x), abs(n_.y), abs(n_.z)]
                for li in f_.loop_indices:
                    v_ = Mo @ me_.vertices[me_.loops[li].vertex_index].co - ORIGT
                    q = (v_.x, v_.y) if aa[2] >= max(aa[0], aa[1]) else (v_.x, v_.z) if aa[1] >= aa[0] else (v_.y, v_.z)
                    uv_.data[li].uv = (q[0] / 3.0, q[1] / 3.0)

    # ---- entrada (vitrine igual às lojas) e letreiro''')
# letreiro acompanha a frente (VEST): base e letras deslocadas
t('''    cx("Letreiro_Base", -2.6, 2.6, 0.9, 1.4, 4.35, 4.45, m_laranja)
    let = L.vazio(f"{T}_Letreiro_Giro", col, raiz, (0, 1.22, 4.82)); let.rotation_euler = (0, 0, math.pi)''',
  '''    dl = VEST - 0.9 if VEST > 0 else 0.0     # torre com volume de entrada: letreiro na frente da laje do volume
    cx("Letreiro_Base", -2.6, 2.6, 0.9 + dl, 1.4 + dl, 4.35, 4.45, m_laranja)
    let = L.vazio(f"{T}_Letreiro_Giro", col, raiz, (0, 1.22 + dl, 4.82)); let.rotation_euler = (0, 0, math.pi)''')
io.open(p, "w", encoding="utf-8").write(s); print("ok")
