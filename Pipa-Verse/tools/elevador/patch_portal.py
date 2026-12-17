import io
# ------------------------------------------------------------------ gerador geral (todas as torres menos a T3)
p = "gerar_elevador_torres.py"; s = io.open(p, encoding="utf-8").read()
def t(a, b):
    global s
    assert s.count(a) == 1, a[:100]; s = s.replace(a, b)

# 09/10 (Eduardo: "olha o buraco que você deixou na parede da porta do elevador"): a parede fecha até a passagem da cabine
# (1,37 × 2,375, a mesma do modelo dele) e as portas correm POR TRÁS dela, como num elevador de verdade
t('''FRENTE_PORTA, MEIA_FRENTE, ALT_FRENTE = 1.056, 1.6, 2.6''', '''FRENTE_PORTA = 1.056
VAO, H_VAO = 1.37, 2.375                     # passagem da cabine do elevador do Eduardo (as folhas fechadas cobrem ±0,89)''')
t('''    YCAB = YF - FRENTE_PORTA''', '''    YCAB = YF - 0.2 - 0.01 - FRENTE_PORTA      # frente das portas logo atrás da parede (elas correm por trás dela)''')
t('''    d0, d1 = -MEIA_FRENTE, MEIA_FRENTE; HP = CHAO + ALT_FRENTE''', '''    d0, d1 = -VAO / 2, VAO / 2; HP = CHAO + H_VAO''')
t('''    cx("CM_Frente_Esq", U0, -MEIA_FRENTE, -e, 0, 0, H, m_cinza, pai=rcm)
    cx("CM_Frente_Dir", MEIA_FRENTE, U1, -e, 0, 0, H, m_cinza, pai=rcm)
    cx("CM_Frente_Cima", -MEIA_FRENTE, MEIA_FRENTE, -e, 0, ALT_FRENTE, H, m_cinza, pai=rcm)
    elevador("Elevador_Topo", rcm, (0, -FRENTE_PORTA, 0))
    cx("CM_Parede_Interna", U0, U1, -FRENTE_PORTA - 1.35, -FRENTE_PORTA - 1.15, 0, H, m_cinza, pai=rcm)''',
'''    cx("CM_Frente_Esq", U0, -VAO / 2, -e, 0, 0, H, m_cinza, pai=rcm)
    cx("CM_Frente_Dir", VAO / 2, U1, -e, 0, 0, H, m_cinza, pai=rcm)
    cx("CM_Frente_Cima", -VAO / 2, VAO / 2, -e, 0, H_VAO, H, m_cinza, pai=rcm)
    YCT = -e - 0.01 - FRENTE_PORTA
    elevador("Elevador_Topo", rcm, (0, YCT, 0))
    cx("CM_Parede_Interna", U0, U1, YCT - 1.17, YCT - 0.97, 0, H, m_cinza, pai=rcm)''')
t('''marco("Cabine_Topo_Centro", (0, -FRENTE_PORTA, 0), rcm)''', '''marco("Cabine_Topo_Centro", (0, YCT, 0), rcm)''')
io.open(p, "w", encoding="utf-8").write(s)

# ------------------------------------------------------------------ gerador da T3
p = "gerar_elevador_t3.py"; s = io.open(p, encoding="utf-8").read()
t('''MEIA_FRENTE, ALT_FRENTE = 1.6, 2.6        # frente inteira do modelo do Eduardo (portas abertas até ±1,583; altura 2,571)
d0, d1 = XC - MEIA_FRENTE, XC + MEIA_FRENTE; HP = CHAO + ALT_FRENTE''', '''# 09/10: a parede fecha até a passagem da cabine (1,37 × 2,375) e as portas correm por trás dela
MEIA_FRENTE, ALT_FRENTE = VAO / 2, H_VAO
d0, d1 = XC - MEIA_FRENTE, XC + MEIA_FRENTE; HP = CHAO + ALT_FRENTE''')
t('''YCAB = YF - FRENTE_PORTA                    # frente das portas rente à face da parede da recepção''',
  '''YCAB = YF - 0.2 - 0.01 - FRENTE_PORTA       # frente das portas logo atrás da parede (correm por trás dela)''')
t('''XCAB = CM_X0 + FRENTE_PORTA                 # frente das portas rente à face de fora da casa de máquinas''',
  '''XCAB = CM_X0 + e + 0.01 + FRENTE_PORTA      # frente das portas logo atrás da parede da casa de máquinas''')
io.open(p, "w", encoding="utf-8").write(s)
print("ok")
