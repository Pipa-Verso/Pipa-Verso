ETAPA = "nada"
exec(open("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/BB_braco/pegar_cima.py", encoding="utf-8").read())
p = PRM; K = chaves(p); ESQ_FIX.clear(); ESQ_FIX["x"] = 0   # sem afastamento automático
fo = fora_de("Left")
dirs = {"fora": fo, "tras": -F, "baixo": -U, "cima": U, "frente": F, "fora_tras": (fo - F).normalized(), "fora_baixo": (fo - U).normalized(), "fora_cima": (fo + U).normalized(), "tras_baixo": (-F - U).normalized()}
for f in (23, 24, 26):
    for nm, dv in dirs.items():
        for emp in (0.02, 0.04, 0.06):
            _montar0(f, p, K); sh = P("LeftArm"); polo = sh - U * 0.25 - F * 0.3 + fo * 0.2
            ik2("LeftArm", "LeftForeArm", "LeftHand", P("LeftHand") + dv * emp, polo); dedos("Left", 0.0)
            pts, tris_ = _avaliar(); cc = colisao_corpo(pts, tris_)
            print(f, nm, emp, cc.get("Left_braco_mao"), cc.get("Left_braco"), flush=True)
