using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var s = "";
  foreach (var p in new[] { "Assets/PipaVerse/Resources/Agua/AguaTela.shader", "Assets/PipaVerse/Resources/Agua/AguaParticula.shader", "Assets/PipaVerse/Agua/Shaders/AguaLago.shader" }) {
    var sh = AssetDatabase.LoadAssetAtPath<Shader>(p);
    var msgs = ShaderUtil.GetShaderMessages(sh);
    s += System.IO.Path.GetFileName(p) + ": passes=" + sh.passCount + " erro=" + ShaderUtil.ShaderHasError(sh) + " " + string.Join(" / ", msgs.Select(m => m.severity + ":" + m.message + " l" + m.line)) + " || ";
  }
  return s;
} }
