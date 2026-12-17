import io
p = "gerar_elevador_t3.py"; s = io.open(p, encoding="utf-8").read()
def t(a, b):
    global s
    assert s.count(a) == 1, a[:90]; s = s.replace(a, b)
def tirar_linhas(*inicios):
    global s
    linhas = s.split("\n"); fica = []
    for ln in linhas:
        if any(ln.startswith(i) for i in inicios): continue
        fica.append(ln)
    s = "\n".join(fica)

# 09/10 (Eduardo: "cadê as texturas? as portas? os botões? quero que use a porra do modelo completo"): o elevador dele fica
# INTEIRO à vista — vão do tamanho da frente do modelo (cabine + as duas portas abertas ao lado: ±1,58 m, 2,57 m de altura),
# sem batente, mostrador, botão ou painel meus em volta.
t('''d0, d1 = XC - VAO / 2, XC + VAO / 2; HP = CHAO + H_VAO''', '''MEIA_FRENTE, ALT_FRENTE = 1.6, 2.6        # frente inteira do modelo do Eduardo (portas abertas até ±1,583; altura 2,571)
d0, d1 = XC - MEIA_FRENTE, XC + MEIA_FRENTE; HP = CHAO + ALT_FRENTE''')
t('''cx("Fundo_Esq", X0, d0 - 0.1, YF - 0.2, YF, CHAO, CHAO + H_LOBBY, m_parede)
cx("Fundo_Dir", d1 + 0.1, X1, YF - 0.2, YF, CHAO, CHAO + H_LOBBY, m_parede)
cx("Fundo_Cima", d0 - 0.1, d1 + 0.1, YF - 0.2, YF, HP + 0.1, CHAO + H_LOBBY, m_parede)''',
'''cx("Fundo_Esq", X0, d0, YF - 0.2, YF, CHAO, CHAO + H_LOBBY, m_parede)
cx("Fundo_Dir", d1, X1, YF - 0.2, YF, CHAO, CHAO + H_LOBBY, m_parede)
cx("Fundo_Cima", d0, d1, YF - 0.2, YF, HP, CHAO + H_LOBBY, m_parede)''')
tirar_linhas('cx("Painel_Madeira_', 'cx("Batente_', 'cx("Mostrador"', 'L.texto(f"{T}_Mostrador_Digito"', 'cx("Botoeira"', 'L.cilindro(f"{T}_Botao_Chamar"', '# batente de inox do vão', '# mostrador do andar em cima da porta')
t('''cx("Placa_Fundo", XC - 2.3, XC - 1.0, YF + 0.04, YF + 0.06, CHAO + 1.6, CHAO + 2.1, m_tinta)''', '''cx("Placa_Fundo", XC - 3.9, XC - 2.6, YF + 0.0, YF + 0.02, CHAO + 1.6, CHAO + 2.1, m_tinta)''')
t('''(XC - 1.65, YF + 0.065, CHAO + 1.85), m_parede''', '''(XC - 3.25, YF + 0.025, CHAO + 1.85), m_parede''')
t('''YCAB = YF - 0.2 - 0.01 - FRENTE_PORTA''', '''YCAB = YF - FRENTE_PORTA                    # frente das portas rente à face da parede da recepção''')
# topo
t('''q0, q1 = yc_top - VAO / 2, yc_top + VAO / 2; HT = CM_Z0 + H_VAO''', '''q0, q1 = yc_top - MEIA_FRENTE, yc_top + MEIA_FRENTE; HT = CM_Z0 + ALT_FRENTE''')
t('''cx("CM_Oeste_Sul", CM_X0, CM_X0 + e, CM_Y0, q0 - 0.1, CM_Z0, CM_Z1, m_cinza)
cx("CM_Oeste_Norte", CM_X0, CM_X0 + e, q1 + 0.1, CM_Y1, CM_Z0, CM_Z1, m_cinza)
cx("CM_Oeste_Cima", CM_X0, CM_X0 + e, q0 - 0.1, q1 + 0.1, HT + 0.1, CM_Z1, m_cinza)''',
'''cx("CM_Oeste_Sul", CM_X0, CM_X0 + e, CM_Y0, q0, CM_Z0, CM_Z1, m_cinza)
cx("CM_Oeste_Norte", CM_X0, CM_X0 + e, q1, CM_Y1, CM_Z0, CM_Z1, m_cinza)
cx("CM_Oeste_Cima", CM_X0, CM_X0 + e, q0, q1, HT, CM_Z1, m_cinza)''')
tirar_linhas('cx("CM_Batente_', 'cx("CM_Mostrador"', 'tx = L.texto(f"{T}_CM_Mostrador_Digito"', 'tx.rotation_euler', 'cx("CM_Botoeira"', 'L.cilindro(f"{T}_CM_Botao_Chamar"', 'cx("CM_Luz_Porta"')
t('''XCAB = CM_X0 + e + 0.01 + FRENTE_PORTA''', '''XCAB = CM_X0 + FRENTE_PORTA                 # frente das portas rente à face de fora da casa de máquinas''')
io.open(p, "w", encoding="utf-8").write(s); print("ok")
