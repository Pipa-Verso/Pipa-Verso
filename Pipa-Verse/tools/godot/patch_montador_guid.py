"""Patch: o _converter do montar_unity.gd resolve {fileID, guid, type}."""
p = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot\ferramentas\montar_unity.gd"
s = open(p, encoding="utf-8").read()
if "_resolver_guid" not in s:
    a = '''		if v.has("asset"):
			return Recursos.de_asset(v)'''
    assert a in s
    s = s.replace(a, '''		if v.has("guid") and v.has("fileID"):
			return _resolver_guid(v, atual)
''' + a, 1)
    s += open(r"D:\Pipa Verse\Pipa-Verse\tools\godot\montador_guid.gdpart.txt", encoding="utf-8").read()
    open(p, "w", encoding="utf-8").write(s)
print("ok")
