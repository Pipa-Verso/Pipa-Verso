import io
p = "fachadas_lib.py"; s = io.open(p, encoding="utf-8").read()
a = "    return g, yf + 0.02, yv - P\n"
assert s.count(a) == 1
s = s.replace(a, '''    # luz de verdade no teto (loja acesa): área no Blender; no Unity vira luz pontual/área sem sombra
    ld = bpy.data.lights.get(f"{nome}_Luz") or bpy.data.lights.new(f"{nome}_Luz", 'AREA')
    ld.shape = 'RECTANGLE'; ld.size = max(0.3, x1 - x0 - 0.3); ld.size_y = max(0.2, prof - 0.15); ld.energy = 45.0 * (x1 - x0); ld.color = (1.0, 0.95, 0.86)
    lo = bpy.data.objects.new(f"{nome}_Luz", ld); col.objects.link(lo); lo.parent = g
    lo.location = ((x0 + x1) / 2, (yf + yv) / 2, alt - 0.12)
    return g, yf + 0.02, yv - P
''')
io.open(p, "w", encoding="utf-8").write(s)
for f, ant, novo in (("fachada_reelo_pipas.py", 'L.vitrine("Vitrine_Vidro"', 'L.vitrine("Vitrine_Vidro_Pipas"'),
                     ("fachada_reelo_wear.py", 'L.vitrine("Vitrine_Vidro"', 'L.vitrine("Vitrine_Vidro_Wear"'),
                     ("fachada_barbearia.py", 'L.vitrine("Porta_Vidro", col, fa, 39.27, 40.28, 54.61, 0.48, 2.14, M["Aluminio"], VID, M["Preto"], M["FundoLoja"], M["Creme"], LUZ, porta=0.91, lados=True)',
                      'L.vitrine("Porta_Vidro_Barbearia", col, fa, 39.27, 40.28, 54.61, 0.48, 2.14, M["Aluminio"], VID, M["Preto"], M["FundoLoja"], M["Creme"], LUZ, porta=0.91, lados=False)\n'
                      'for i, x in enumerate((39.15, 40.28)):      # laterais fechadas em marinho: a porta vira um portal, não uma cabine\n'
                      '    caixa(f"Portal_Lateral_{i}", x, x + 0.12, 54.61, YV + 0.06, 0.0, 2.26, "Marinho", bevel=0.01, pai=fa)\n'
                      'caixa("Portal_Topo", 39.15, 40.4, 54.61, YV + 0.06, 2.14, 2.26, "Marinho", bevel=0.01, pai=fa)\n')):
    s = io.open(f, encoding="utf-8").read(); assert s.count(ant) == 1, (f, ant[:40]); s = s.replace(ant, novo); io.open(f, "w", encoding="utf-8").write(s)
print("ok")
