# 2B-reu: (1) gera resolvendo colisões dos braços quadro a quadro (grava desvios suaves), (2) gera de novo com os desvios
# suaves (sem tranco), (3) confere tudo. Tudo por timer, no Blender visível.
import bpy, json, os
B_ = "D:/Pipa Verse/Pipa-Verse/tools/reu/"
def _gerar(depois, resolver):
    ns = {"RESOLVER": resolver}
    exec(open(B_ + "gerar_reu.py", encoding="utf-8").read(), ns)
    ns["gerar_timer"](0, globals().get("Q1", 222), gravar=True, linha_pele=(not resolver) and globals().get("LINHA_PELE", True), depois=depois)
def _conferir(REG=None):
    nc = {}
    exec(open(B_ + "conferir_reu.py", encoding="utf-8").read(), nc)
    nc["conferir_timer"](passo_col=globals().get("PASSO_COL", 1), passo_dist=4)
for a in ("status_conferencia.json", "status_correcao.json"):
    try: os.remove(B_ + a)
    except Exception: pass
if globals().get("RESOLVER", True):
    try:
        if not globals().get("MANTER", False): os.remove(B_ + "desvios_maos.json")
    except Exception: pass
    _gerar(lambda REG: _gerar(_conferir, False), True)
else:
    _gerar(_conferir, False)
