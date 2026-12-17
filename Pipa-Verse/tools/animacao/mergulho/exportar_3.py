P = r"D:/Pipa Verse/Pipa-Verse/tools/animacao/mergulho/exportar_pose.py"
for ACAO, SAIDA, AGUA_REL, EXTRA in (("mergulho_cabeca_APROVADA", "pose_mergulho_cabeca", -0.12, {"quina": 0.172, "saida": 22, "entrada": 31}),
                                    ("nadar_submerso_APROVADA", "pose_nadar_submerso", 0.845, {}),
                                    ("subir_APROVADA", "pose_subir", 0.845, {})):
    exec(compile(open(P, encoding="utf-8").read(), "exportar_pose.py", "exec"))
