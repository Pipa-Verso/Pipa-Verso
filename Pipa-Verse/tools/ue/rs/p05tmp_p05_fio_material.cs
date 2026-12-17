// P05 POSTES_FIOS_PICOTADOS (26/11): põe o shader PipaVerse/FioEspessuraMinima nos materiais Cabo_*.mat de Assets/PipaVerse,
// mantendo a cor de cada um (_BaseColor do Lit; baseColorFactor dos "compr" do glTFast; _Color como reserva).
// Materiais Cabo_* (11) e CF_Fio* (4, fios de fachada das casas da LN) = 15 em 26/11; nada de cena. Desfazer = devolver as cópias de antes (p05_picotado.sh guarda em antes/picotado_<hora>/).
// ARG "conferir": só diz se o shader compilou e quantos materiais seriam trocados (não grava nada).
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
  const string ARG0 = "aplicar";
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var sh = Shader.Find("PipaVerse/FioEspessuraMinima");
    if (sh == null) return "ERRO: shader PipaVerse/FioEspessuraMinima não achado (importou?)";
    if (ShaderUtil.ShaderHasError(sh)) return "ERRO: shader com erro: " + string.Join(" ; ", ShaderUtil.GetShaderMessages(sh).Select(m => m.message + " l." + m.line)).Replace("\"", "'");
    var caminhos = AssetDatabase.FindAssets("t:Material", new[] { "Assets/PipaVerse" }).Select(AssetDatabase.GUIDToAssetPath)
      .Where(p => (System.IO.Path.GetFileName(p).StartsWith("Cabo_") || System.IO.Path.GetFileName(p).StartsWith("CF_Fio")) && p.EndsWith(".mat")).OrderBy(p => p).ToList();
    var sb = new StringBuilder(); int n = 0;
    foreach (var p in caminhos) {
      var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) continue;
      Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("baseColorFactor") ? m.GetColor("baseColorFactor") : m.HasProperty("_Color") ? m.GetColor("_Color") : new Color(0.15f, 0.15f, 0.16f, 1f);
      sb.Append($"{System.IO.Path.GetFileNameWithoutExtension(p)} ({m.shader.name}, cor {c.r:F2}) ");
      if (ARG0 == "conferir") { n++; continue; }
      if (m.shader != sh) { m.shader = sh; }
      m.SetColor("_BaseColor", c); m.SetFloat("_Raio", 0.007f); m.SetFloat("_PxMin", 1.0f); m.SetFloat("_Brilho", 0.25f);
      m.enableInstancing = true; EditorUtility.SetDirty(m); n++;
    }
    if (ARG0 != "conferir") AssetDatabase.SaveAssets();
    Shader.SetGlobalFloat("_FioDesligado", 0f); Shader.SetGlobalFloat("_FioDebug", 0f);
    return $"{(ARG0 == "conferir" ? "conferir" : "aplicado")}: shader ok, materiais {n} de {caminhos.Count}: {sb}".Replace("\"", "'");
  }
}
