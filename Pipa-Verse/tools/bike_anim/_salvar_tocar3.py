import bpy
bpy.ops.wm.save_mainfile(); print("salvo:", bpy.data.filepath)
LOTE_G = ["hop_barspin", "double_barspin", "truckdriver", "backflip", "hang_five", "hitchhiker", "peg_wheelie", "seat_grab", "superman_seat_grab"]
TITULO_G = "MANOBRAS BMX — LOTE 3"
g = dict(globals())
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/bike_anim/tocar_manobras.py", encoding="utf-8").read(), "tocar_manobras.py", "exec"), g)
