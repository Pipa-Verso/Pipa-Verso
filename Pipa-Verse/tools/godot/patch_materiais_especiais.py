"""Fase 5 (30/11): materiais com shader próprio do Unity → .gdshader portado (ShaderMaterial) ou StandardMaterial3D equivalente.
ChaoTerraGrama/AguaLago/MegaHair/MegaFlair → ShaderMaterial; MegaSkin/MegaEyes/TerrenoMistura/PlantaAquatica/GotaChuva → Standard."""
import os, json, glob
p = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot\ferramentas\montar_unity.gd"
s = open(p, encoding="utf-8").read()
ESPECIAIS = ["PipaVerse/ChaoTerraGrama", "PipaVerse/AguaLago", "Shader Graphs/MegaHair_P", "Shader Graphs/MegaFlair",
             "Shader Graphs/MegaSkin_P", "Shader Graphs/MegaEyes_P", "PipaVerse/TerrenoMistura", "PipaVerse/PlantaAquatica",
             "PipaVerse/GotaChuva"]
if "func _material_especial(" not in s:
    a = "func _converter_material(d: Dictionary) -> StandardMaterial3D:\n"
    assert a in s
    s = s.replace(a, "func _converter_material(d: Dictionary) -> Material:\n\tvar esp := _material_especial(d)\n\tif esp:\n\t\treturn esp\n", 1)
    s += r'''


# ---------------------------------------------------------------- materiais com shader próprio (Fase 5, 30/11)
func _sm(arquivo: String, nome: String, shader_unity: String) -> ShaderMaterial:
	var sm := ShaderMaterial.new()
	sm.shader = load("res://shaders/" + arquivo)
	sm.resource_name = nome
	sm.set_meta("unity_shader", shader_unity)
	return sm


func _cor(v, padrao := Color.WHITE) -> Color:
	return Color(v[0], v[1], v[2], v[3]) if v is Array else padrao


func _v4(v, padrao := Vector4.ZERO) -> Vector4:
	return Vector4(v[0], v[1], v[2], v[3]) if v is Array else padrao


func _material_especial(d: Dictionary) -> Material:
	var props: Dictionary = d["props"]
	var shader := String(d["shader"])
	var nome := String(d["nome"])
	match shader:
		"PipaVerse/ChaoTerraGrama":
			var sm := _sm("chao_terra_grama.gdshader", nome, shader)
			sm.set_shader_parameter("cor_base", _cor(props.get("_BaseColor")))
			sm.set_shader_parameter("suavidade", float(props.get("_Smoothness", 0.0)))
			for par in [["terra_cor", "_TerraCor"], ["terra_n", "_TerraN"], ["terra_r", "_TerraR"], ["grama_cor", "_GramaCor"],
					["grama_n", "_GramaN"], ["grama_r", "_GramaR"], ["mascara", "_Mascara"]]:
				sm.set_shader_parameter(par[0], _tex(props.get(par[1])))
			sm.set_shader_parameter("mascara_ret", _v4(props.get("_MascaraRet"), Vector4(-185, 205, 350, 240)))
			sm.set_shader_parameter("escalas", _v4(props.get("_Escalas"), Vector4(2.7, 9.1, 2.3, 7.9)))
			sm.set_shader_parameter("forca_normal", float(props.get("_ForcaNormal", 1.0)))
			sm.set_shader_parameter("contraste", float(props.get("_Contraste", 0.5)))
			sm.set_shader_parameter("grama_base", float(props.get("_GramaBase", 0.42)))
			return sm
		"PipaVerse/AguaLago":
			var sm := _sm("agua_lago.gdshader", nome, shader)
			sm.set_shader_parameter("cor_rasa", _cor(props.get("_CorRasa")))
			sm.set_shader_parameter("cor_funda", _cor(props.get("_CorFunda")))
			sm.set_shader_parameter("prof_cor", float(props.get("_ProfCor", 0.5)))
			sm.set_shader_parameter("prof_opaca", float(props.get("_ProfOpaca", 0.45)))
			sm.set_shader_parameter("alfa_min", float(props.get("_AlfaMin", 0.35)))
			sm.set_shader_parameter("mapa_normal", _tex(props.get("_MapaNormal")))
			sm.set_shader_parameter("escala_normal1", float(props.get("_EscalaNormal1", 4.0)))
			sm.set_shader_parameter("escala_normal2", float(props.get("_EscalaNormal2", 1.6)))
			var v1 := _v4(props.get("_VelNormal1"), Vector4(0.6, 0.25, 0, 0))
			var v2 := _v4(props.get("_VelNormal2"), Vector4(0.35, 0.5, 0, 0))
			sm.set_shader_parameter("vel_normal1", Vector2(v1.x, v1.y))
			sm.set_shader_parameter("vel_normal2", Vector2(v2.x, v2.y))
			sm.set_shader_parameter("forca_normal", float(props.get("_ForcaNormal", 0.45)))
			sm.set_shader_parameter("suavidade", float(props.get("_Suavidade", 0.96)))
			sm.set_shader_parameter("cor_espuma", _cor(props.get("_CorEspuma")))
			sm.set_shader_parameter("prof_espuma", float(props.get("_ProfEspuma", 0.03)))
			return sm
		"Shader Graphs/MegaHair_P", "Shader Graphs/MegaFlair":
			var sm := _sm("mega_cabelo.gdshader", nome, shader)
			sm.set_shader_parameter("albedo_alfa", _tex(props.get("_AlbedoTransparency")))
			var mk := _tex(props.get("_RGBAMask"))
			sm.set_shader_parameter("mascara", mk)
			sm.set_shader_parameter("tem_mascara", mk != null)
			var ms := _tex(props.get("_MetallicSmoothness"))
			sm.set_shader_parameter("metal_suave", ms)
			sm.set_shader_parameter("tem_metal", ms != null)
			sm.set_shader_parameter("cor_base", _cor(props.get("_ColorBase")))
			sm.set_shader_parameter("cor_r", _cor(_prop(props, ["_ColorR", "_Color_R"])))
			sm.set_shader_parameter("cor_g", _cor(_prop(props, ["_ColorG", "_Color_G"])))
			sm.set_shader_parameter("cor_b", _cor(_prop(props, ["_ColorB", "_Color_B"])))
			return sm
	var m := StandardMaterial3D.new()
	m.resource_name = nome
	m.set_meta("unity_shader", shader)
	match shader:
		"Shader Graphs/MegaSkin_P":
			m.albedo_color = _cor(props.get("_SkinColor"))
			var n := _tex(props.get("_Normal"))
			if n:
				m.normal_enabled = true
				m.normal_texture = n
			m.roughness = 0.55
		"Shader Graphs/MegaEyes_P":
			var t := _tex(_prop(props, ["_AlbedoTransparency", "_SampleTextureLODSwitchv10_7ee81f7669864b98a2b85b0f8fe6d4c7_Texture_4201440171_Texture2D"]))
			if t:
				m.albedo_texture = t
			m.roughness = 0.1
		"PipaVerse/TerrenoMistura":
			var g := _tex(props.get("_Grama"))
			if g:
				m.albedo_texture = g
			var gn := _tex(props.get("_GramaN"))
			if gn:
				m.normal_enabled = true
				m.normal_texture = gn
				m.normal_scale = float(props.get("_ForcaNormal", 0.8))
			var es := _v4(props.get("_Escalas"), Vector4(4, 3, 2.5, 1.5))
			m.uv1_triplanar = true
			m.uv1_world_triplanar = true
			m.uv1_scale = Vector3.ONE / maxf(es.x, 0.01)
			m.roughness = 1.0 - float(props.get("_Suavidade", 0.08))
		"PipaVerse/PlantaAquatica":
			m.albedo_color = _cor(props.get("_CorClara"), Color(0.3, 0.5, 0.12))
			m.cull_mode = BaseMaterial3D.CULL_DISABLED
			m.roughness = 0.8
		"PipaVerse/GotaChuva":
			var t := _tex(props.get("_BaseMap"))
			if t:
				m.albedo_texture = t
			m.albedo_color = _cor(props.get("_BaseColor"))
			m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
			m.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
			m.billboard_mode = BaseMaterial3D.BILLBOARD_DISABLED
		_:
			return null
	return m
'''
    open(p, "w", encoding="utf-8").write(s)
n = 0
for f in glob.glob(r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot-Export\materiais\*.json"):
    d = json.load(open(f, encoding="utf-8"))
    if d.get("shader") in ESPECIAIS:
        t = os.path.join(r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot\materiais\unity", os.path.basename(f)[:-5] + ".tres")
        if os.path.exists(t):
            os.remove(t); n += 1
print("ok; .tres especiais apagados:", n)
