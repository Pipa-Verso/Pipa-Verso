# P01c: entrada e saída da remada (v2). A entrada emenda no q0 do laço v2 (gere o laço antes: rodar_remar.py).
for _o, _n, _m, _z, _r, _a, _em, _rc, _ge in (
        ("xl_remar_entra_APROVADA", "xl_remar_entra_v2", "abrir", [0, 1], (8, 13, 0.095), None, ("xl_remar_v2", 0), ([0, 1], [2, 3, 4, 5]), (2, 6)),
        ("xl_remar_sai_APROVADA", "xl_remar_sai_v2", "giro", [], None, {'Left': [16, 17, 18, 19, 20], 'Right': list(range(0, 21))}, None, None, None)):
    ACAO_ORIG = _o; ACAO_NOVA = _n; EH_LACO = False; CAMINHO = None; MODO = _m; ZERO = _z; RAMPA = _r; ASSENTAR = _a; EMENDA = _em; RECUO = _rc; GIRO_E = _ge
    exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/gerar_v2.py", encoding="utf-8").read())
