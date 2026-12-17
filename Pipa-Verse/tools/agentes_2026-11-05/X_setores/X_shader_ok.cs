var s = UnityEngine.Shader.Find("PipaVerse/SetorDistante"); if (s == null) return "sem shader";
var m = UnityEditor.ShaderUtil.GetShaderMessages(s); string r = "msgs " + m.Length; foreach (var x in m) r += " | " + x.severity + " " + x.message + " l" + x.line; return r + " erro=" + UnityEditor.ShaderUtil.ShaderHasError(s);
