# P01c 24/11: tornozelo ESQUERDO da saída estava em −20,02° no q6 (limite 20°): 0,10° de calcanhar no q6 e 0,05° nos q5 e q7.
PED = {5: 0.05, 6: 0.10, 7: 0.05}
_t = open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/pitch_fino_sai.py", encoding="utf-8").read()
_t = _t.replace("l = 'Right'", "l = 'Left'").replace('if a.get("p01c_pitch_fino"): raise', 'if a.get("p01c_pitch_fino_e"): raise').replace('a["p01c_pitch_fino"] =', 'a["p01c_pitch_fino_e"] =')
exec(_t)
