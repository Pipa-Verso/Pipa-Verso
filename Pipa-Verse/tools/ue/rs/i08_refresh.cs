// ITEM 8: reimporta só o Triplanar.shader (sem Refresh geral)
using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
  if (Application.isPlaying) return "ERRO: em Play";
  const string p = "Assets/PipaVerse/Shaders/Triplanar.shader";
  AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
  var sh = AssetDatabase.LoadAssetAtPath<Shader>(p);
  var msgs = ShaderUtil.GetShaderMessages(sh); string m = "";
  foreach (var x in msgs) m += x.severity + ": " + x.message + " (linha " + x.line + ") | ";
  return "importado " + p + " suportado=" + (sh != null && sh.isSupported) + " mensagens=" + msgs.Length + " " + m;
} }
