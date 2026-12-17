import bpy
OBJ_D = "Capivara"
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\distorcao.py", encoding="utf-8").read().replace('if __name__ == "__fila__"', 'if False'))
arm = bpy.data.objects["Capivara_rig"]; arm.animation_data.action = bpy.data.actions[globals().get("ACAO", "cap_parado")]; sc = bpy.context.scene
pior = (0, 0, None); pf = (0, 0, None)
for f in range(0, int(arm.animation_data.action.frame_end) + 1, 2):
    sc.frame_set(f); bpy.context.view_layer.update()
    d = distorcao(("coxa", "perna", "canela", "dedost")); c = d["esmagadas<0.6"] + d["esticadas>1.5"]
    if c > pior[0]: pior = (c, f, d)
    d2 = distorcao(("braco", "antebraco", "mao", "dedosf")); c2 = d2["esmagadas<0.6"] + d2["esticadas>1.5"]
    if c2 > pf[0]: pf = (c2, f, d2)
print("traseiras pior q", pior[1], pior[2]); print("dianteiras pior q", pf[1], pf[2])
