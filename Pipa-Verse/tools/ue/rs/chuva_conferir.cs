// 18/10/2026 chuva etapa 1: confere (fora do Play) se os tipos compilaram e o shader do céu nublado está sem erro.
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  var t1 = System.Type.GetType("PipaVerse.GTA4.ChuvaClima, Assembly-CSharp"); var t2 = System.Type.GetType("PipaVerse.GTA4.ConfigChuva, Assembly-CSharp");
  var bl = typeof(PipaVerse.Jogo).GetProperty("BloqueiaChuva");
  var m = Resources.Load<Material>("Clima/CeuNublado"); var cfg = Resources.Load<ScriptableObject>("Clima/ConfigChuva");
  string sh = m == null ? "sem mat" : $"{m.shader.name} suportado={m.shader.isSupported} erros={ShaderUtil.GetShaderMessageCount(m.shader)}";
  if (m != null) foreach (var msg in ShaderUtil.GetShaderMessages(m.shader)) sh += " | " + msg.severity + ": " + msg.message;
  return $"ChuvaClima={t1 != null} ConfigChuva={t2 != null} BloqueiaChuva={bl != null} config={(cfg != null ? cfg.GetType().Name : "null")} shader={sh}"; } }
