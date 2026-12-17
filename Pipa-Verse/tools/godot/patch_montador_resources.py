"""Patch: modo --resources no montar_unity.gd (Resources carregados direto pelo código → .tres/.res + índice)."""
p = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot\ferramentas\montar_unity.gd"
s = open(p, encoding="utf-8").read()
a = '\tvar lista := FileAccess.get_file_as_string(args[1]).split("\\n", false)'
assert a in s
if "_montar_resources" not in s:
    s = s.replace(a, '\tif args[1] == "--resources":\n\t\t_montar_resources()\n\t\tquit(0)\n\t\treturn\n' + a, 1)
    s += open(r"D:\Pipa Verse\Pipa-Verse\tools\godot\montador_resources.gdpart.txt", encoding="utf-8").read()
    open(p, "w", encoding="utf-8").write(s)
print("ok")
