"""NavMesh (30/11): NavMeshSurface do Unity → NavigationRegion3D com a malha JÁ ASSADA no Unity (tools/godot/converter_navmesh.py
lê os .asset). A região fica sob o GameObject da superfície (o Unity soma a posição/rotação da superfície aos dados)."""
p = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot\ferramentas\montar_unity.gd"
s = open(p, encoding="utf-8").read()
if "func _navmesh(" not in s:
    a = "\t_aplicar_scripts(raiz, caminho)\n\tif not com_pele.is_empty():"
    assert a in s
    s = s.replace(a, "\t_aplicar_scripts(raiz, caminho)\n\t_navmesh(raiz)\n\tif not com_pele.is_empty():", 1)
    s += r'''


# ---------------------------------------------------------------- NavMesh (NavMeshSurface → NavigationRegion3D)
const NAV_DIR := "res://navmesh/"

func _navmesh(raiz: Node3D) -> void:
	for marca in raiz.find_children("NavMeshSurface*", "", true, false):
		if String(marca.get_meta("unity_tipo", "")) != "Unity.AI.Navigation.NavMeshSurface":
			continue
		var dados = JSON.parse_string(String(marca.get_meta("unity_dados", "{}")))
		if dados is Dictionary and dados.has("MonoBehaviour"):
			dados = dados["MonoBehaviour"]
		if not (dados is Dictionary) or not (dados.get("m_NavMeshData") is Dictionary):
			continue
		var guid := String(dados["m_NavMeshData"].get("guid", ""))
		var nm := _navmesh_recurso(guid)
		if nm == null:
			avisos.append("navmesh sem export: " + guid)
			continue
		var reg := NavigationRegion3D.new()
		reg.name = "NavMesh_" + guid.substr(0, 8)
		reg.navigation_mesh = nm
		reg.enabled = bool(dados.get("m_Enabled", true))
		marca.get_parent().add_child(reg, true)


func _navmesh_recurso(guid: String) -> NavigationMesh:
	var destino := NAV_DIR + guid + ".res"
	if not refazer and ResourceLoader.exists(destino):
		return load(destino)
	var d = JSON.parse_string(FileAccess.get_file_as_string(export_dir.path_join("navmesh").path_join(guid + ".json")))
	if not (d is Dictionary):
		return null
	var nm := NavigationMesh.new()
	nm.cell_size = 0.05
	nm.cell_height = 0.05
	nm.agent_radius = 0.35
	nm.agent_height = 1.8
	nm.agent_max_climb = 0.45
	var v: Array = d["v"]
	var pts := PackedVector3Array()
	pts.resize(v.size() / 3)
	for i in pts.size():
		pts[i] = Vector3(v[i * 3], v[i * 3 + 1], v[i * 3 + 2])
	nm.vertices = pts
	for poli in d["p"]:
		nm.add_polygon(PackedInt32Array(poli))
	DirAccess.make_dir_recursive_absolute(NAV_DIR)
	ResourceSaver.save(nm, destino)
	return load(destino)
'''
    open(p, "w", encoding="utf-8").write(s)
# projeto: célula do mapa de navegação igual à das malhas (0,05 m)
pp = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot\project.godot"
t = open(pp, encoding="utf-8").read()
if "3d/default_cell_size" not in t:
    if "[navigation]" in t:
        t = t.replace("[navigation]\n", "[navigation]\n\n3d/default_cell_size=0.05\n3d/default_cell_height=0.05\n", 1)
    else:
        t = t.rstrip("\n") + "\n\n[navigation]\n\n3d/default_cell_size=0.05\n3d/default_cell_height=0.05\n"
    open(pp, "w", encoding="utf-8").write(t)
print("ok")
