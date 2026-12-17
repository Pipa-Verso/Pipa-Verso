# Pose aprovada: só corrige a canela (pele a 1 mm do chão) e grava os parâmetros finais.
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\deitar_pose.py", encoding="utf-8").read().split("BARRIGA = ")[0])
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\gato\distorcao.py", encoding="utf-8").read().replace('if __name__ == "__fila__"', 'if False'))
AP, AL, AT, APESC, HY, HZ, INC, SOB = g["deitado"]; ft, fo, jf = g["deitado_traseira"]
globals().update(A_PELVE=AP, A_LOMBAR=AL, A_TORAX=AT, A_PESC=APESC, FRENTE_T=ft, FORA_T=fo, JOELHO_FORA=jf); INCL_D[0] = INC; SOBE_F[0] = SOB
CAN = [v.index for v in g.data.vertices if _dom(v).startswith("canela")]
for it in range(14):
    corpo_v3(HZ, HY); frente_deitada(); tras_dobrada(); zc = malha_min(CAN)
    if abs(zc - 0.001) < 0.0004: break
    INCL_D[0] = max(0.0, INCL_D[0] + (0.001 - zc) * 12)
pescoco_cabeca(); cabeca_e_rabo(1.0)
print("canela incl", round(INCL_D[0], 3), "| canela mais baixa", round(malha_min(CAN) * 1000, 1), "mm | malha toda", round(malha_min(range(len(g.data.vertices))) * 1000, 1), "mm | traseiras", distorcao())
g["deitado"] = [AP, AL, AT, APESC, HY, HZ, INCL_D[0], SOB]
bpy.ops.wm.save_mainfile(); import shutil; f = bpy.data.filepath; shutil.copy(f, f.replace(".blend", "_pose_deitado_aprovada_2026-10-08.blend"))
