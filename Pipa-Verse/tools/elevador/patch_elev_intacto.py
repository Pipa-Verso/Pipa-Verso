import io
p = "gerar_elevador_t3.py"; s = io.open(p, encoding="utf-8").read()
def t(a, b):
    global s
    assert s.count(a) == 1, a[:80]; s = s.replace(a, b)
# o elevador entra EXATAMENTE como o Eduardo mandou: sem trocar material, sem mexer nas portas, sem esconder números, sem luz extra
t('''        if o.type == 'MESH':
            m = m_por_obj.get(base, m_digito if (base.startswith("n") or base.startswith("arrow")) else m_inox)
            for sl in o.material_slots: sl.material = m
        if base in ("Door_left", "Door_right"):
            lado = 1.0 if base == "Door_left" else -1.0
            o["abre_x"] = lado
            mw = o.matrix_world.copy(); mw.translation.x -= CURSO * lado; o.matrix_world = mw   # fecha: as folhas se encontram no meio
        if base.startswith("n") and base[1:].isdigit():
            o.hide_set(base != digito); o.hide_render = base != digito
''', '''        # 09/10 (Eduardo: "não tá o mesmo elevador que eu te passei"): nada é alterado no modelo — material, portas e números
        # ficam como no arquivo dele; só a posição/giro do conjunto inteiro muda
''')
t('''    # o modelo não tem luz própria: placa de luz no teto da cabine + luz de área (acrescentadas, o modelo fica intacto)
    cx(f"{nome}_Luz_Teto", -0.55, 0.55, -0.6, 0.6, 2.39, 2.405, m_luz, pai=g)   # teto interno do modelo: 2,41
    area(f"{nome}_Luz_Area", (0, 0, 2.37), 1.1, 1.2, 70.0, pai=g)
''', '')
io.open(p, "w", encoding="utf-8").write(s); print("ok")
