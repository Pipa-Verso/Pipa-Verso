# P01c: mede só o xl_andar_v2 (o corpo não muda; a trilha do shape sim).
exec(open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medir_lib.py", encoding="utf-8").read())
import json
med = medir_acao("xl_andar_v2", "xl_andar_v2_skate"); json.dump(med, open("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p01c_remada/medidas/depois_xl_andar.json", "w"), default=str)
print("xl_andar_v2", len(med), "q"); print("TREMOR", tremor(med)[:6])
