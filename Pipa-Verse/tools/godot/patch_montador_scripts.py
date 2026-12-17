"""Patch único do montar_unity.gd: camadas de colisão do Unity, componentes nativos (Rigidbody, Camera,
ReflectionProbe) e aplicação dos scripts portados (passo de componentes)."""
p = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot\ferramentas\montar_unity.gd"
s = open(p, encoding="utf-8").read()


def rep(a, b):
    global s
    assert a in s, a[:80]
    s = s.replace(a, b, 1)


rep('var export_dir := ""', '''## Matriz de colisão do Unity (DynamicsManager): máscara de cada camada. Bits iguais no Godot.
const MATRIZ := [4294963199, 4294963199, 4294963199, 4294963199, 4294963199, 4294963199, 4294963199, 4294963199,
	4294962943, 4294963199, 4294963199, 4294963199, 0, 4294963199, 4294963199, 4294963199, 4294963199, 4294963199,
	4294963199, 4294963199, 4294963199, 4294963199, 4294963199, 4294963199, 4294963199, 4294963199, 4294963199,
	4294963199, 4294963199, 4294963199, 4294963199, 4294963199]

var export_dir := ""
var scripts_por_tipo := {}   # "PipaVerse.Jogo" -> "res://scripts/jogo_raiz/jogo.gd"
var sem_script := {}         # tipo -> quantas vezes faltou''')

rep('\t_ler_indice_texturas()', '\t_ler_indice_texturas()\n\t_ler_registro()')

rep('''# ---------------------------------------------------------------- cena
func _montar_cena(caminho: String) -> bool:''', '''func _ler_registro() -> void:
	var p := ProjectSettings.globalize_path("res://").path_join("../tools/godot/registro_tipos.tsv").simplify_path()
	var txt := FileAccess.get_file_as_string(p)
	for l in txt.split("\\n", false):
		var c := l.split("\\t")
		if c.size() < 5 or c[0] == "cs_arquivo":
			continue
		var gd := c[4]
		if c.size() > 5 and c[5].begins_with("parcial->"):
			gd = c[5].trim_prefix("parcial->")
		scripts_por_tipo[c[2]] = "res://" + gd


# ---------------------------------------------------------------- cena
func _montar_cena(caminho: String) -> bool:''')

rep('''	_simplificar_colisores(raiz)
	_dono(raiz, raiz)
''', '''	_simplificar_colisores(raiz)
	_aplicar_scripts(raiz, caminho)
	_dono(raiz, raiz)
''')

rep('''	elif o.has("luz"):
		no = _luz(o["luz"])
	else:
		no = Node3D.new()
	no.name = String(o["nome"]).validate_node_name()''', '''	elif o.has("luz"):
		no = _luz(o["luz"])
	else:
		no = Node3D.new()
	var nativos := {}
	for c in o.get("componentes", []):
		nativos[String(c["tipo"])] = c.get("dados", {})
	var corpo_rigido: RigidBody3D = null
	if nativos.has("UnityEngine.Rigidbody"):
		var rd: Dictionary = nativos["UnityEngine.Rigidbody"].get("Rigidbody", {})
		corpo_rigido = RigidBody3D.new()
		corpo_rigido.mass = float(rd.get("m_Mass", 1.0))
		corpo_rigido.linear_damp = float(rd.get("m_LinearDamping", rd.get("m_Drag", 0.0)))
		corpo_rigido.angular_damp = float(rd.get("m_AngularDamping", rd.get("m_AngularDrag", 0.05)))
		corpo_rigido.gravity_scale = 1.0 if rd.get("m_UseGravity", true) else 0.0
		if rd.get("m_IsKinematic", false):
			corpo_rigido.freeze = true
			corpo_rigido.freeze_mode = RigidBody3D.FREEZE_MODE_KINEMATIC
		corpo_rigido.collision_layer = 1 << int(o["camada"])
		corpo_rigido.collision_mask = MATRIZ[int(o["camada"])]
		if no.get_class() != "Node3D":
			no.name = "Malha"
			corpo_rigido.add_child(no)
		else:
			no.free()
		no = corpo_rigido
	if nativos.has("UnityEngine.Camera"):
		var cd: Dictionary = nativos["UnityEngine.Camera"].get("Camera", {})
		var cam3 := Camera3D.new()
		cam3.name = "Camera"
		cam3.fov = float(cd.get("field of view", 60.0))
		cam3.near = float(cd.get("near clip plane", 0.05))
		cam3.far = float(cd.get("far clip plane", 1000.0))
		cam3.rotation = Vector3(0, PI, 0)   # a câmera do Godot olha para -Z; a do Unity para +Z
		no.add_child(cam3, true)
	if nativos.has("UnityEngine.ReflectionProbe"):
		var pd: Dictionary = nativos["UnityEngine.ReflectionProbe"].get("ReflectionProbe", {})
		var rp := ReflectionProbe.new()
		rp.name = "ReflectionProbe"
		var bs = pd.get("m_BoxSize", {"x": 10, "y": 10, "z": 10})
		rp.size = Vector3(absf(bs["x"]), absf(bs["y"]), absf(bs["z"]))
		no.add_child(rp, true)
	no.name = String(o["nome"]).validate_node_name()''')

rep('''	if o.has("colisores"):
		_colisores(no, o["colisores"])''', '''	if o.has("colisores"):
		_colisores(no, o["colisores"], int(o["camada"]), corpo_rigido)''')

rep('''func _colisores(no: Node3D, cols: Array) -> void:
	var corpo: CollisionObject3D = null''', '''func _colisores(no: Node3D, cols: Array, camada: int, corpo_rigido: RigidBody3D) -> void:
	var corpo: CollisionObject3D = corpo_rigido''')
rep('''				gatilho = Area3D.new()
				gatilho.name = "Gatilho"''', '''				gatilho = Area3D.new()
				gatilho.name = "Gatilho"
				gatilho.collision_layer = 1 << camada
				gatilho.collision_mask = MATRIZ[camada]''')
rep('''				corpo = StaticBody3D.new()
				corpo.name = "Colisor"''', '''				corpo = StaticBody3D.new()
				corpo.name = "Colisor"
				corpo.collision_layer = 1 << camada
				corpo.collision_mask = MATRIZ[camada]''')

rep('\tprint("[montar] FIM %d cenas', '''	var fs := FileAccess.open("res://ferramentas/montar_sem_script.txt", FileAccess.WRITE)
	for t in sem_script.keys():
		fs.store_line("%s\\t%d" % [t, sem_script[t]])
	print("[montar] FIM %d cenas''')

s += open(r"D:\Pipa Verse\Pipa-Verse\tools\godot\montador_scripts.gdpart.txt", encoding="utf-8").read()
open(p, "w", encoding="utf-8").write(s)
print("ok")
