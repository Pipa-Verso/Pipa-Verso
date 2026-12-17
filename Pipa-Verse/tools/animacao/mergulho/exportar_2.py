P = r"D:/Pipa Verse/Pipa-Verse/tools/animacao/mergulho/exportar_pose.py"
for ACAO, SAIDA, AGUA_REL, EXTRA in (("mergulho_na_agua_APROVADA", "pose_mergulho_na_agua", 0.65, {"quina": 0.0, "saida": 19, "entrada": 28}),
                                    ("parado_submerso_APROVADA", "pose_parado_submerso", 0.845, {})):
    exec(compile(open(P, encoding="utf-8").read(), "exportar_pose.py", "exec"))
