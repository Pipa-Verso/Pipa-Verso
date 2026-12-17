CLIPE = "R_Com_Manual_Backward_Low"; ACAO = "mn_casper_base"; LACO = True; CONTATO_CHAO = False; OFF_Q0 = False; Q_MAX = 90; BONE_ABS = True
# 17/10/2026 — converte um clipe do Skater XL (amostrado no Genies) numa ação do Blender, com as conferências do retarget.
# A fila recebe um arquivo que define CLIPE/ACAO/LACO/OFF_Q0 (e opcional Q_MAX) e depois executa este.
import json, os
_Q_MAX = globals().get("Q_MAX")
if _Q_MAX:
    _src = rf"C:\re_skate\amostras\{CLIPE}.json"; _d = json.load(open(_src)); _d['q'] = _d['q'][:_Q_MAX]
    CLIPE = f"{CLIPE}__{_Q_MAX}"; json.dump(_d, open(rf"C:\re_skate\amostras\{CLIPE}.json", "w"))
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/retarget_skaterxl.py", encoding="utf-8").read())
