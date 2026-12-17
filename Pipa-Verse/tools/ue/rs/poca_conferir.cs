// 19/10/2026: SÓ LEITURA — o shader da poça compilou?
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() { var m = Resources.Load<Material>("Clima/PocaChuva"); if (m == null) return "sem mat";
  string s = $"{m.shader.name} suportado={m.shader.isSupported} msgs={ShaderUtil.GetShaderMessageCount(m.shader)}"; foreach (var x in ShaderUtil.GetShaderMessages(m.shader)) s += " | " + x.severity + ": " + x.message + " l" + x.line; return s; } }
