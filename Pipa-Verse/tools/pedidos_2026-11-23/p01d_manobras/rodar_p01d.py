# P01d — PREPARADO, NÃO EXECUTADO. Gera a _v2 de cada ação _APROVADA de skate que vai ao jogo (38), no avatar calçado.
# Rodar no Blender do arquivo de aprovação SÓ depois do aviso do coordenador:  python mcp_send.py rodar_p01d.py 6000
# Depois: medir_38.py com SUF="_v2" e conferir_38.py. Em laços (andar/curvas/grinds/manuais) confirmar EH_LACO antes (ver PREPARADO.md).
import json
RES = json.load(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01d_manobras/resumo_38.json"))
LACOS = ("xl_curva_dir", "xl_curva_esq")          # confirmar pelo 1º × último quadro antes de rodar
for _b in sorted(RES):
    if globals().get("SO") and _b not in SO: continue
    ACAO_ORIG = _b + "_APROVADA"; ACAO_NOVA = _b + "_v2"; EH_LACO = _b in LACOS; LACO_SIMPLES = True; CAMINHO = None; MODO = "abrir"; ZERO = []
    RAMPA = None; EMENDA = None; RECUO = None; GIRO_E = None; ACAO_FONTE = None; SKATE_FONTE = None; BEIRA = False
    ASSENTAR = "auto"; SOLA_QUADRIL = True; BRACO_SO_DENTRO = True
    exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01d_manobras/gerar_p01d.py", encoding="utf-8").read())
