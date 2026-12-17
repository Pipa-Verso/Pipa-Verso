"""Patch: _resolver_guid resolve AnimationClip pelo índice (res://animacoes/<id>.res)."""
p = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot\ferramentas\montar_unity.gd"
s = open(p, encoding="utf-8").read()
if "_clipe_do_id" not in s:
    a = '''	var id := guid + "_" + str(int(v.get("fileID", 0))).replace("-", "n")
'''
    assert a in s
    s = s.replace(a, a + '''	var clipe := _clipe_do_id(id)
	if clipe != null:
		return clipe
''', 1)
    s += open(r"D:\Pipa Verse\Pipa-Verse\tools\godot\montador_clipes.gdpart.txt", encoding="utf-8").read()
    open(p, "w", encoding="utf-8").write(s)
print("ok")
