PRM_L = dict(ROLL=92, CURVA=14, CAB_YAW=0, FE=(50, 0, 0), FD=(35, 0, 0), COT=-45, PUN=30, TE=(-30, 0, 0), TD=(-15, 0, 0), JOE=25, JAR=-15, YAW_M=-25, PESC_EL=30, CAB_EL=-15)
CALIBRA = True
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\deitar_lado_onca.py", encoding="utf-8").read())
FOTOS = [("lz_cima_D", (20, 0, -90), (0, 0, 0.1), 2.6), ("lz_lado_D", (75, 0, -60), (0, 0.0, 0.2), 2.4)]
arm.animation_data.action = None
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\foto_pose_atual.py", encoding="utf-8").read())
