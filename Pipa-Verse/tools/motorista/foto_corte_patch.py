p = r"D:\Pipa Verse\Pipa-Verse\tools\motorista\foto_corte.py"
s = open(p, encoding="utf-8").read()
s = s.replace('CORTE_X = bpy.app.driver_namespace.get("corte_x", 0.47)', 'import json\nC_X = json.load(open(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\carros_medidas.json", encoding="utf-8"))[CARRO]["quadril"][0]\nCORTE_X = C_X + 0.2')
s = s.replace('CORTE_Z = bpy.app.driver_namespace.get("corte_z", 1.10)', 'CORTE_Z = bpy.app.driver_namespace.get("corte_z_" + CARRO, 1.10)')
for a in ('foto("corte_lado", (0.27,', 'foto("corte_lado_mao", (0.27,', 'foto("corte_pes", (0.27,', 'foto("corte_cima", (0.27,', 'foto("corte_motorista_ve", (0.27,'):
    s = s.replace(a, a.replace("(0.27,", "(C_X,"))
open(p, "w", encoding="utf-8").write(s); print("ok", s.count("C_X"))
