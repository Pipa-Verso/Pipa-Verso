using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() { var s = Resources.Load<Shader>("Multidao/MultidaoVAT"); if (!s) return "sem shader";
  ShaderUtil.CompilePass(new Material(s), 0, true);
  var m = ShaderUtil.GetShaderMessages(s); return $"suportado={s.isSupported} msgs {m.Length}: " + string.Join(" | ", m.Take(8).Select(x => $"{x.severity} {x.message} L{x.line}")); } }
