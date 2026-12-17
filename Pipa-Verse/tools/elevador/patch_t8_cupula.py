import io
p = "gerar_elevador_torres.py"; s = io.open(p, encoding="utf-8").read()
a0 = s.index("    # ---- topo: casa de máquinas oca, porta para o meio do telhado")
a1 = s.index("    # ---- âncoras do jogo")
bloco = s[a0:a1]
indentado = "\n".join(("    " + ln if ln.strip() else ln) for ln in bloco.split("\n"))
novo = '''    # ---- topo da T8 (redonda): o anel do telhado tem só 3,4 m (tambor da cúpula r 5,6 → parapeito r 9,04) — casa de máquinas
    # retangular não cabe; a saída do elevador fica DENTRO do tambor: parede de portal reta na corda (bordas rentes à curva),
    # forro curvo por cima do recuo, cabine dentro do tambor, porta para o anel (lado oeste: 3,4 m livres)
    if esp_.get("cupula"):
        cc = Vector(esp_["cupula"]["centro"]); R = esp_["cupula"]["raio"]; z0 = esp_["cupula"]["z"]; ang = math.radians(esp_["cupula"]["ang"])
        d = Vector((math.cos(ang), math.sin(ang), 0)); MEIA = 1.8; HP_ = 3.0; e = 0.2
        rc = math.sqrt(R * R - MEIA * MEIA)               # corda: as bordas da parede encostam no tambor
        p_front = cc + d * rc; p_front.z = z0
        rcm = L.vazio(f"Elevador_{T}_Topo", col, None, tuple(p_front)); rcm.rotation_euler = (0, 0, math.atan2(d.y, d.x) - math.pi / 2)
        bpy.context.view_layer.update(); Mc = rcm.matrix_world.copy()
        cor = peca("Coroamento")[0]; m_tambor = next((m for m in cor.data.materials if m and m.name.startswith("Parede")), m_cinza)
        ccor = copia(cor)
        aa, bb = caixa_mundo(Mc, (-MEIA, -0.6, -0.1), (MEIA, R - rc + 0.3, HP_))
        print(T, "tambor: faces tiradas no portal", cortar_caixa(ccor, aa, bb))
        cx("Portal_Esq", -MEIA, -VAO / 2, -e, 0, 0, HP_, m_tambor, pai=rcm)
        cx("Portal_Dir", VAO / 2, MEIA, -e, 0, 0, HP_, m_tambor, pai=rcm)
        cx("Portal_Cima", -VAO / 2, VAO / 2, -e, 0, H_VAO, HP_, m_tambor, pai=rcm)
        # forro do recuo: segmento entre a corda e o arco do tambor, na altura do topo do portal
        bm = bmesh.new(); pts = []
        for k in range(17):
            u = -MEIA + 2 * MEIA * k / 16
            pts.append((u, math.sqrt(max(0.0, R * R - u * u)) - rc))
        vs = [bm.verts.new((u, w, HP_)) for u, w in pts]
        f = bm.faces.new(vs); f.normal_update()
        ext = bmesh.ops.extrude_face_region(bm, geom=[f])
        for v in [x for x in ext["geom"] if isinstance(x, bmesh.types.BMVert)]: v.co.z += 0.12
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        me = bpy.data.meshes.new(f"{T}_Portal_Forro"); bm.to_mesh(me); bm.free()
        fo = bpy.data.objects.new(f"{T}_Portal_Forro", me); col.objects.link(fo); fo.parent = rcm; me.materials.append(m_tambor)
        e = 0.2
        YCT = -e - 0.01 - FRENTE_PORTA
        elevador("Elevador_Topo", rcm, (0, YCT, 0))
    else:
''' + indentado
s = s[:a0] + novo + s[a1:]
s = s.replace('''ESPECIAL = {"T8": {"LW": 8.0, "vest": 1.0,
                   "cm": ((449.26 - 9.4, 369.965 - 1.3, 73.65), (449.26 - 5.8, 369.965 + 1.3, 76.65)), "cm_face": "N"}}''',
'''ESPECIAL = {"T8": {"LW": 8.0, "vest": 1.0, "cupula": {"centro": (449.26, 369.965, 0.0), "raio": 5.6, "z": 73.65, "ang": 180.0}}}''')
# a T8 não tem casa de máquinas: o corte do friso do topo e o bb usam o tambor
s = s.replace('''    cmaq_bb = bb_mundo([cmaq]) if cmaq else (Vector(esp_["cm"][0]), Vector(esp_["cm"][1]))''',
'''    cmaq_bb = bb_mundo([cmaq]) if cmaq else (Vector((0, 0, -999)), Vector((0, 0, -998)))   # T8: sem casa de máquinas''')
io.open(p, "w", encoding="utf-8").write(s); print("ok")
