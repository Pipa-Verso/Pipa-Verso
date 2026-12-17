import bpy
ACOES = [a.name for a in bpy.data.actions if a.name.startswith("skeleton #1") and a.name.endswith(".007")]
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\jg_chk.py", encoding="utf-8").read())
