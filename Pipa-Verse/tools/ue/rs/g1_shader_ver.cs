// G1: leitura pura — confere se os shaders novos compilaram (erros/avisos) e se o .cs compilou.
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  var s = $"compilando={EditorApplication.isCompiling} tipo={(System.Type.GetType("PipaVerse.VegetacaoChao, Assembly-CSharp") != null)} | ";
  foreach (var nome in new[] { "PipaVerse/ChaoTerraGrama", "PipaVerse/CapimVento", "PipaVerse/CapimCartao" }) {
    var sh = Shader.Find(nome); if (!sh) { s += nome + "=null; "; continue; }
    s += $"{nome}: suportado={sh.isSupported} erro={ShaderUtil.ShaderHasError(sh)} passes={sh.passCount} ";
    foreach (var m in ShaderUtil.GetShaderMessages(sh)) s += $"[{m.severity} {m.message.Replace('"','\'')} L{m.line}] ";
    s += "; ";
  }
  return s;
} }
