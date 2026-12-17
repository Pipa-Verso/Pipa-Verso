# P01c: entrada e saída da remada (v2), a partir das poses de partida misturadas nas emendas e das trilhas do shape ancoradas no pé de
# apoio (rodar antes: e1_fontes_trilhas.py e rodar_remar.py; depois: e2_exato.py).
for _o, _n, _m, _z, _a, _ge, _af, _sf in (
        ("xl_remar_entra_APROVADA", "xl_remar_entra_v2", "abrir", [0], {'Left': list(range(15)), 'Right': [0, 1]}, (2, 6), "P01c_fonte_entra", "P01c_trilha_entra"),
        ("xl_remar_sai_APROVADA", "xl_remar_sai_v2", "giro", [], {'Left': [0, 1, 16, 17, 18, 19, 20], 'Right': list(range(21))}, None, "P01c_fonte_sai", "P01c_trilha_sai")):
    ACAO_ORIG = _o; ACAO_NOVA = _n; EH_LACO = False; CAMINHO = None; MODO = _m; ZERO = _z; RAMPA = None; ASSENTAR = _a; EMENDA = None; RECUO = None; GIRO_E = _ge
    ACAO_FONTE = _af; SKATE_FONTE = _sf; BEIRA = False
    exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/gerar_v2.py", encoding="utf-8").read())
