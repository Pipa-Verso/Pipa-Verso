import bpy
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/animacao/futebol/pes_referencia/exportar_pose_json_pes.py", encoding="utf-8").read())
d = exportar("xl_remar_APROVADA", bpy.data.objects["Genies"], r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/pose_skate_remar.json")
print("exportado", d["quadros"], "quadros", len(d["ossos"]), "ossos")
