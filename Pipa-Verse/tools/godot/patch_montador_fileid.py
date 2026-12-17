"""Patch: fileID de 64 bits vira string antes do JSON.parse_string (o Godot lê número como float e perde precisão)."""
p = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot\ferramentas\montar_unity.gd"
s = open(p, encoding="utf-8").read()
if "_fileid_texto" not in s:
    a = '''	var lista = JSON.parse_string(txt)
	if not (lista is Array):
		return'''
    assert a in s
    s = s.replace(a, '''	var lista = JSON.parse_string(_fileid_texto(txt))
	if not (lista is Array):
		return''', 1)
    a2 = '''		var d = JSON.parse_string(FileAccess.get_file_as_string(base.path_join(rel)))'''
    assert a2 in s
    s = s.replace(a2, '''		var d = JSON.parse_string(_fileid_texto(FileAccess.get_file_as_string(base.path_join(rel))))''', 1)
    a3 = '''	var id := guid + "_" + str(int(v.get("fileID", 0))).replace("-", "n")'''
    assert a3 in s
    s = s.replace(a3, '''	var id := guid + "_" + String(str(v.get("fileID", "0"))).replace("-", "n")''', 1)
    s += '''

## 29/11: "fileID":<int64> → "fileID":"<texto>" (o JSON do Godot transforma número em float e o id de 64 bits perde precisão).
var _re_fileid: RegEx


func _fileid_texto(txt: String) -> String:
	if _re_fileid == null:
		_re_fileid = RegEx.create_from_string('"fileID":(-?[0-9]+)')
	return _re_fileid.sub(txt, '"fileID":"$1"', true)
'''
    open(p, "w", encoding="utf-8").write(s)
print("ok")
