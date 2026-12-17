import io, os
os.chdir(os.path.dirname(os.path.abspath(__file__)))
t = io.open('gerar_hall.py', encoding='utf-8').read()
R = [
# rabiolas longas
("        for i in range(7):\n            bml", "        for i in range(int(alt * 14)):\n            bml"),
("            l.parent = o; l.scale = (0.06, 0.004, 0.025)\n            l.location = (math.sin(i * 0.9) * 0.05 * i / 6, -0.006, -alt * 0.38 - 0.08 - i * 0.075)",
 "            l.parent = o; l.scale = (0.07, 0.004, 0.03)\n            l.location = (math.sin(i * 0.55) * 0.06 * min(1, i / 5), -0.006, -alt * 0.38 - 0.08 - i * 0.085)"),
# vidro de verdade
('m_vidro = mat("Vidro_Vitrine", (0.85, 0.92, 0.95), 0.05, 0.0)',
 'm_vidro = mat("Vidro_Vitrine", (0.9, 0.95, 0.97), 0.03, 0.0)\nbv = m_vidro.node_tree.nodes["Principled BSDF"]; bv.inputs["Transmission Weight"].default_value = 1.0; bv.inputs["Alpha"].default_value = 0.18\nm_vidro.blend_method = "BLEND" if hasattr(m_vidro, "blend_method") else None\nm_vidro.surface_render_method = "BLENDED" if hasattr(m_vidro, "surface_render_method") else None'),
('m_pedestal = mat("Pedestal_Branco", (0.93, 0.92, 0.9), 0.4)',
 'm_pedestal = mat("Pedestal_Branco", (0.93, 0.92, 0.9), 0.4)\nm_pedestal_mad = mat("Pedestal_Madeira", (0.4, 0.26, 0.14), 0.45, normal_ph="dark_wood", escala=2.0)\nm_tapete = mat("Tapete_Vermelho", (0.55, 0.06, 0.06), 0.95, normal_ph="velour_velvet" if False else None)\nm_spot = mat("Spot_Metal", (0.08, 0.08, 0.09), 0.35, 1.0)\nm_luz = mat("Spot_Luz", (1.0, 0.92, 0.75), 0.2, 0.0, emis=4.0)'),
# pipas maiores e mais numerosas
("    for k, y in enumerate([66.5, 69.5, 72.5, 75.5, 78.5, 81.0]):", "    for k, y in enumerate([65.4, 67.2, 69.0, 70.8, 72.6, 74.4, 76.2, 78.0, 79.8, 81.6]):"),
("        if lado == \"Leste\" and 67.0 < y < 80.0 and abs(y - 68) < 1.3 or (lado == \"Leste\" and abs(y - 73.5) < 1.3) or (lado == \"Leste\" and abs(y - 79) < 1.3):",
 "        if lado == \"Leste\" and min(abs(y - 68), abs(y - 73.5), abs(y - 79)) < 1.15:"),
("        pipa(f\"Pipa_{lado}_{k}\", (xw, y, ZF + 2.6 + 0.3 * math.sin(k * 1.7)), nrm, 0.75, 1.0, cores_pipas[(k + (lado == \"Leste\") * 3) % 6], True, random.uniform(-12, 12))",
 "        pipa(f\"Pipa_{lado}_{k}\", (xw, y, ZF + 2.75 + 0.35 * math.sin(k * 1.7)), nrm, 0.95, 1.3, cores_pipas[(k + (lado == \"Leste\") * 3) % 6], True, random.uniform(-14, 14))"),
# pedestais de madeira com base e moldura
("    caixa(f\"Pedestal_{i}\", (x - 0.4, y - 0.4, ZF), (x + 0.4, y + 0.4, ZF + 1.05), m_pedestal, 0.02)",
 "    caixa(f\"Pedestal_Base_{i}\", (x - 0.48, y - 0.48, ZF), (x + 0.48, y + 0.48, ZF + 0.12), m_pedestal_mad, 0.015)\n    caixa(f\"Pedestal_{i}\", (x - 0.4, y - 0.4, ZF + 0.12), (x + 0.4, y + 0.4, ZF + 0.97), m_pedestal, 0.01)\n    caixa(f\"Pedestal_Topo_{i}\", (x - 0.46, y - 0.46, ZF + 0.97), (x + 0.46, y + 0.46, ZF + 1.05), m_pedestal_mad, 0.015)\n    pl = caixa(f\"Pedestal_Placa_{i}\", (x - 0.22, y - 0.405, ZF + 0.62), (x + 0.22, y - 0.4, ZF + 0.78), m_ouro)"),
# bandeirolas das equipes, tapete e spots
("# luz só para ver no Blender",
 """# bandeirolas das equipes campeãs penduradas no teto (cores das bandeiras)
for i, (nome, ano, cor) in enumerate(campeoes):
    x = -11.0 + i * 3.4
    o = caixa(f"Bandeirola_{i}", (x - 0.45, 70.0 - 0.01, ZF + 2.6), (x + 0.45, 70.0 + 0.01, ZF + 3.9), mat(f"Bandeirola_{i}", cor, 0.85))
    caixa(f"Bandeirola_Vara_{i}", (x - 0.55, 69.98, ZF + 3.9), (x + 0.55, 70.02, ZF + 3.95), m_moldura)
    caixa(f"Bandeirola_Fio_{i}", (x - 0.005, 69.995, ZF + 3.95), (x + 0.005, 70.005, ZF + H1), m_spot)
# tapete vermelho do vestíbulo até a parede dos campeões
caixa("Tapete", (-2.6, Y0 + 0.3, ZF), (0.6, IY1 - 1.2, ZF + 0.012), m_tapete)
# spots sobre cada fotografia (o do espaço reservado fica dourado)
for i, x in enumerate(xs):
    caixa(f"Spot_Braco_{i}", (x - 0.03, yF - 0.45, ZF + 3.0), (x + 0.03, yF, ZF + 3.04), m_spot)
    caixa(f"Spot_Corpo_{i}", (x - 0.08, yF - 0.55, ZF + 2.92), (x + 0.08, yF - 0.4, ZF + 3.06), m_spot, 0.01)
    caixa(f"Spot_Lente_{i}", (x - 0.06, yF - 0.56, ZF + 2.9), (x + 0.06, yF - 0.55, ZF + 2.96), m_luz)

# luz só para ver no Blender"""),
]
for a, b in R:
    assert a in t, a[:60]
    t = t.replace(a, b, 1)
io.open('gerar_hall.py', 'w', encoding='utf-8').write(t)
print('ok')
