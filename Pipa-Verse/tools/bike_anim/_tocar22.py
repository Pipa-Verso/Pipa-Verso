LOTE_G = ["manual", "nose_manual", "endo", "track_stand", "hop_180", "hop_360", "one_hander", "one_footer",
          "wheelie_andando", "fakie", "half_cab", "no_footer", "tabletop",
          "hop_barspin", "double_barspin", "truckdriver", "backflip", "hang_five", "hitchhiker", "peg_wheelie", "seat_grab", "superman_seat_grab"]
TITULO_G = "MANOBRAS BMX APROVADAS"
g = dict(globals())
exec(compile(open("D:/Pipa Verse/Pipa-Verse/tools/bike_anim/tocar_manobras.py", encoding="utf-8").read(), "tocar_manobras.py", "exec"), g)
