import io
p = "gerar_elevador_t3.py"; s = io.open(p, encoding="utf-8").read()
a = '''    g.location = centro; g.rotation_euler = (0, 0, math.radians(giro))
    bpy.context.view_layer.update()
    return g
'''
assert s.count(a) == 1
s = s.replace(a, '''    # o modelo não tem luz própria: placa de luz no teto da cabine + luz de área (acrescentadas, o modelo fica intacto)
    cx(f"{nome}_Luz_Teto", -0.55, 0.55, -0.6, 0.6, 2.47, 2.49, m_luz, pai=g)
    area(f"{nome}_Luz_Area", (0, 0, 2.45), 1.1, 1.2, 70.0, pai=g)
''' + a)
io.open(p, "w", encoding="utf-8").write(s); print("ok")
