import io
p = "gerar_elevador_t3.py"; s = io.open(p, encoding="utf-8").read()
a = '''furar(mont, (X0, YN - 0.2, CHAO - 0.1), (X1, YN + 0.3, CHAO + H_LOBBY + 0.1))'''
assert s.count(a) == 1
s = s.replace(a, '''# a peça Montantes tem frisos que são caixas na planta INTEIRA da torre (face de cima a 0,27 e a 100,17): cobriam o piso
# da recepção e o piso da cabine do elevador. Abre na recepção + poço (térreo) e dentro da casa de máquinas (topo).
furar(mont, (X0, Y_FUNDO - 0.2 - 0.01 - FRENTE_PORTA - 1.45, CHAO - 0.1), (X1, YN + 0.3, CHAO + H_LOBBY + 0.1))
furar(mont, (CM_X0 + 0.2, CM_Y0 + 0.2, CM_Z0 - 0.1), (CM_X1 - 0.2, CM_Y1 - 0.2, CM_Z0 + 0.35))''')
io.open(p, "w", encoding="utf-8").write(s); print("ok")
