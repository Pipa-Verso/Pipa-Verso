"""Fase 5: PipaVerse/Triplanar → StandardMaterial3D com triplanar de mundo (uv1_world_triplanar), mesmas texturas/escala."""
import os, json, glob
p = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot\ferramentas\montar_unity.gd"
s = open(p, encoding="utf-8").read()
if "PipaVerse/Triplanar" not in s:
    a = '''	if not (shader.begins_with("Universal Render Pipeline/")'''
    assert a in s
    bloco = '''	if shader == "PipaVerse/Triplanar":
		# Shaders/Triplanar.shader: projeção triplanar em espaço de mundo, _Metros por repetição (Fase 5, 29/11)
		var tc := _tex(_prop(props, ["_MapaCor"]))
		if tc:
			m.albedo_texture = tc
		var cc = _prop(props, ["_Cor"])
		if cc is Array:
			m.albedo_color = Color(cc[0], cc[1], cc[2], cc[3])
		var tn := _tex(_prop(props, ["_MapaNormal"]))
		if tn:
			m.normal_enabled = true
			m.normal_texture = tn
			m.normal_scale = float(_prop(props, ["_EscalaNormal"], 1.0))
		var tr := _tex(_prop(props, ["_MapaRugosidade"]))
		if tr:
			m.roughness_texture = tr
			m.roughness_texture_channel = BaseMaterial3D.TEXTURE_CHANNEL_RED
		m.roughness = maxf(float(_prop(props, ["_Rugosidade"], 1.0)), 1.0 - float(_prop(props, ["_SuavidadeMax"], 1.0)))
		m.metallic = 0.0
		var metros := maxf(float(_prop(props, ["_Metros"], 3.0)), 0.01)
		m.uv1_triplanar = true
		m.uv1_world_triplanar = true
		m.uv1_scale = Vector3.ONE / metros
		m.uv1_offset = Vector3.ZERO
		m.uv1_triplanar_sharpness = clampf(float(_prop(props, ["_Potencia"], 6.0)) / 6.0, 0.1, 150.0)
		m.set_meta("unity_shader_proprio", false)
		return m
'''
    s = s.replace(a, bloco + a, 1)
    open(p, "w", encoding="utf-8").write(s)
# apaga os .tres triplanares já gerados (serão refeitos)
n = 0
for f in glob.glob(r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot-Export\materiais\*.json"):
    d = json.load(open(f, encoding="utf-8"))
    if d.get("shader") == "PipaVerse/Triplanar":
        t = os.path.join(r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Godot\materiais\unity", os.path.basename(f)[:-5] + ".tres")
        if os.path.exists(t):
            os.remove(t); n += 1
print("ok; .tres triplanares apagados:", n)
