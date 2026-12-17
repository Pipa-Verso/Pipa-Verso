// P08: reimporta só os 4 shaders de chão e confere se compilaram (erro/suportado/mensagens). Fora do Play.
using UnityEngine; using UnityEditor; using System.Text;
public static class Script {
  public static string Run() {
    if (Application.isPlaying) return "em Play";
    var sb = new StringBuilder();
    foreach (var p in new[] { "Assets/PipaVerse/Shaders/ChaoTerraGrama.shader", "Assets/PipaVerse/Shaders/ChaoNatural.shader", "Assets/PipaVerse/Shaders/PisoPraca.shader", "Assets/PipaVerse/Agua/Shaders/TerrenoMistura.shader" }) {
      AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
      var s = AssetDatabase.LoadAssetAtPath<Shader>(p);
      sb.Append($"{System.IO.Path.GetFileName(p)}: erro={ShaderUtil.ShaderHasError(s)} suportado={s.isSupported}");
      foreach (var m in ShaderUtil.GetShaderMessages(s)) sb.Append($" [{m.severity}] {m.message} l{m.line}");
      sb.Append(" | ");
    }
    return sb.ToString();
  }
}
