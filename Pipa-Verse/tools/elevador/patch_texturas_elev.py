import io
p = "gerar_elevador_t3.py"; s = io.open(p, encoding="utf-8").read()
a = '''        # 09/10 (Eduardo: "não tá o mesmo elevador que eu te passei"): nada é alterado no modelo — material, portas e números
        # ficam como no arquivo dele; só a posição/giro do conjunto inteiro muda
'''
assert s.count(a) == 1
s = s.replace(a, a + '''        # texturas do próprio modelo (CGTrader "Elevators inner", pacote exp tex.7z → Elevator_t3_tex): o .blend vinha só com a
        # grade de teste no lugar delas
        if o.type == 'MESH':
            for sl in o.material_slots: sl.material = mat_elevador()
''')
b = '''YCAB = YF - FRENTE_PORTA'''
assert s.count(b) == 1
s = s.replace('''# ================================================================ elevador do Eduardo (mesma peça no térreo e no topo)''',
'''# ================================================================ elevador do Eduardo (mesma peça no térreo e no topo)
TEX_ELEV = ASSETS + "Elevator_t3_tex/elevator_Material_"
def mat_elevador():
    """Material único do elevador com as 6 texturas do pacote (padrão Unity): Albedo × AO, Metallic (R = metal, alfa = suavidade),
    Normal (OpenGL), Emissive (botões/mostrador acesos). Height fica de fora (variação de ±8 %, o Normal já dá o relevo)."""
    m = bpy.data.materials.get("Elevator_t3_Material")
    if m: return m
    m = bpy.data.materials.new("Elevator_t3_Material"); m.use_nodes = True
    nt = m.node_tree; N = nt.nodes; Lk = nt.links
    bsdf = N.get("Principled BSDF")
    def img(nome, cor=True, x=-900, y=0):
        n = N.new("ShaderNodeTexImage"); n.location = (x, y)
        n.image = bpy.data.images.load(TEX_ELEV + nome + ".png", check_existing=True)
        n.image.colorspace_settings.name = "sRGB" if cor else "Non-Color"
        return n
    alb = img("Albedo", True, -900, 400); ao = img("AO", False, -900, 150)
    mix = N.new("ShaderNodeMix"); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; mix.location = (-550, 300)
    mix.inputs["Factor"].default_value = 1.0
    Lk.new(alb.outputs["Color"], mix.inputs[6]); Lk.new(ao.outputs["Color"], mix.inputs[7])
    Lk.new(mix.outputs[2], bsdf.inputs["Base Color"])
    met = img("Metallic", False, -900, -150)
    sep = N.new("ShaderNodeSeparateColor"); sep.location = (-550, -100)
    Lk.new(met.outputs["Color"], sep.inputs["Color"]); Lk.new(sep.outputs["Red"], bsdf.inputs["Metallic"])
    inv = N.new("ShaderNodeMath"); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1.0; inv.location = (-550, -300)
    Lk.new(met.outputs["Alpha"], inv.inputs[1]); Lk.new(inv.outputs[0], bsdf.inputs["Roughness"])
    nor = img("Normal", False, -900, -450)
    nm = N.new("ShaderNodeNormalMap"); nm.location = (-550, -500)
    Lk.new(nor.outputs["Color"], nm.inputs["Color"]); Lk.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    emi = img("Emissive", True, -900, -750)
    Lk.new(emi.outputs["Color"], bsdf.inputs["Emission Color"]); bsdf.inputs["Emission Strength"].default_value = 1.0
    return m
''')
io.open(p, "w", encoding="utf-8").write(s); print("ok")
