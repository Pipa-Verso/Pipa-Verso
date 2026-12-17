p = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot\ferramentas\montar_unity.gd"
s = open(p, encoding="utf-8").read()
if "func _ambiente(" not in s:
    a = "\t_simplificar_colisores(raiz)\n\t_aplicar_scripts(raiz, caminho)\n"
    assert a in s
    s = s.replace(a, "\t_simplificar_colisores(raiz)\n\t_ambiente(raiz, rel)\n\t_aplicar_scripts(raiz, caminho)\n", 1)
    s += open(r"D:\Pipa Verse\Pipa-Verse\tools\godot\montador_ambiente.gdpart.txt", encoding="utf-8").read()
    open(p, "w", encoding="utf-8").write(s)
print("ok")
