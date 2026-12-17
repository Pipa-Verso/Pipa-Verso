import io
# lib: a seta é simétrica em X — o espelho não é necessário (e inverteria as normais)
p = "botoeira_lib.py"; s = io.open(p, encoding="utf-8").read()
s = s.replace('''    if cima: s.scale = (-1, 1, 1)           # o giro de 180° espelha em X; desfaz para a seta continuar para cima
''', '')
io.open(p, "w", encoding="utf-8").write(s)

def troca(s, a, b):
    assert s.count(a) == 1, a[:90]; return s.replace(a, b)

# ------------------------------------------------------------------ gerador geral
p = "gerar_elevador_torres.py"; s = io.open(p, encoding="utf-8").read()
s = troca(s, '''import importlib, fachadas_lib as L; importlib.reload(L)''', '''import importlib, fachadas_lib as L; importlib.reload(L)
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import botoeira_lib as BT; importlib.reload(BT)
U_BOT, Z_BOT = -(1.37 / 2 + 0.30), 1.10      # botoeira de chamada: à direita de quem olha a porta, a 1,10 m do piso''')
# térreo: na parede do fundo da recepção, ao lado da porta
s = troca(s, '''    elevador("Elevador_Terreo", raiz, (0, YCAB, CHAO))''', '''    elevador("Elevador_Terreo", raiz, (0, YCAB, CHAO))
    BT.botoeira(L, col, raiz, f"{T}_Botoeira_Terreo", U_BOT, YF, CHAO + Z_BOT, True)''')
# topo (casa de máquinas) e topo da T8 (portal no tambor)
s = troca(s, '''        YCT = -e - 0.01 - FRENTE_PORTA
        elevador("Elevador_Topo", rcm, (0, YCT, 0))
        cx("CM_Parede_Interna"''', '''        YCT = -e - 0.01 - FRENTE_PORTA
        elevador("Elevador_Topo", rcm, (0, YCT, 0))
        BT.botoeira(L, col, rcm, f"{T}_Botoeira_Topo", U_BOT, 0.0, Z_BOT, False)
        cx("CM_Parede_Interna"''')
s = troca(s, '''        YCT = -e - 0.01 - FRENTE_PORTA
        elevador("Elevador_Topo", rcm, (0, YCT, 0))
        fcm = "oeste, dentro do tambor da cúpula"''', '''        YCT = -e - 0.01 - FRENTE_PORTA
        elevador("Elevador_Topo", rcm, (0, YCT, 0))
        BT.botoeira(L, col, rcm, f"{T}_Botoeira_Topo", U_BOT, 0.0, Z_BOT, False)
        fcm = "oeste, dentro do tambor da cúpula"''')
# T8: remendo do parapeito em ARCO onde a faixa de pedra cortava o parapeito (o remendo reto do fechar_vaos não serve)
s = troca(s, '''        print(T, "faixa de pedra tirada:", nf, "faces")''', '''        print(T, "faixa de pedra tirada:", nf, "faces")
        cc_ = Vector(esp_["cupula"]["centro"]); dgp = bpy.context.evaluated_depsgraph_get()
        okp, locp, nnp, ip, obp, _ = bpy.context.scene.ray_cast(dgp, Vector((cc_.x + 9.17 * math.cos(math.radians(60)), cc_.y + 9.17 * math.sin(math.radians(60)), 120)), Vector((0, 0, -1)))
        m_par = obp.material_slots[obp.data.polygons[ip].material_index].material if okp else m_cinza
        r0_, r1_, za_, zb_ = 9.035, 9.305, 73.64, 74.65
        bm = bmesh.new(); anel = []
        for k in range(13):
            a_ = math.radians(80 + 20 * k / 12)
            anel.append([bm.verts.new((cc_.x + r * math.cos(a_), cc_.y + r * math.sin(a_), z)) for r, z in ((r0_, za_), (r1_, za_), (r1_, zb_), (r0_, zb_))])
        for k in range(12):
            a_, b_ = anel[k], anel[k + 1]
            for i in range(4): bm.faces.new((a_[i], a_[(i + 1) % 4], b_[(i + 1) % 4], b_[i]))
        bm.faces.new(anel[0][::-1]); bm.faces.new(anel[-1])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        me = bpy.data.meshes.new(f"{T}_Parapeito_Arco"); bm.to_mesh(me); bm.free(); me.materials.append(m_par)
        uvl = me.uv_layers.new()
        for f_ in me.polygons:
            n_ = f_.normal; aa = [abs(n_.x), abs(n_.y), abs(n_.z)]
            for li in f_.loop_indices:
                v_ = me.vertices[me.loops[li].vertex_index].co
                uvl.data[li].uv = ((v_.x / 3, v_.y / 3) if aa[2] > 0.7 else (math.atan2(v_.y - cc_.y, v_.x - cc_.x) * 9.17 / 3, v_.z / 3))
        pa = bpy.data.objects.new(f"{T}_Parapeito_Arco", me); col.objects.link(pa)
        print(T, "parapeito refeito em arco, material", m_par.name if m_par else None)''')
io.open(p, "w", encoding="utf-8").write(s)

# fechar_vaos: a T8 tem o próprio remendo em arco
p = "fechar_vaos.py"; s = io.open(p, encoding="utf-8").read()
s = troca(s, '''    if T not in TORRES: continue''', '''    if T not in TORRES or T == "T8": continue      # T8: parapeito em arco feito no gerador (sem a faixa de pedra)''')
io.open(p, "w", encoding="utf-8").write(s)

# ------------------------------------------------------------------ gerador da T3
p = "gerar_elevador_t3.py"; s = io.open(p, encoding="utf-8").read()
s = troca(s, '''import importlib, fachadas_lib as L; importlib.reload(L)''', '''import importlib, fachadas_lib as L; importlib.reload(L)
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/elevador")
import botoeira_lib as BT; importlib.reload(BT)''')
s = troca(s, '''cab_t = elevador("Elevador_Terreo", (XC, YCAB, CHAO), 0, "n0")''', '''cab_t = elevador("Elevador_Terreo", (XC, YCAB, CHAO), 0, "n0")
BT.botoeira(L, col, raiz, f"{T}_Botoeira_Terreo", XC - (VAO / 2 + 0.30), YF, CHAO + 1.10, True)   # à direita de quem olha''')
s = troca(s, '''cab_c = elevador("Elevador_Topo", (XCAB, yc_top, CM_Z0), 90, "n9")''', '''cab_c = elevador("Elevador_Topo", (XCAB, yc_top, CM_Z0), 90, "n9")
fr_top = L.vazio(f"{T}_Frente_Topo", col, raiz, (CM_X0, yc_top, CM_Z0)); fr_top.rotation_euler = (0, 0, math.radians(90))   # +Y local = −X (porta)
BT.botoeira(L, col, fr_top, f"{T}_Botoeira_Topo", -(VAO / 2 + 0.30), 0.0, 1.10, False)''')
io.open(p, "w", encoding="utf-8").write(s)
print("ok")
