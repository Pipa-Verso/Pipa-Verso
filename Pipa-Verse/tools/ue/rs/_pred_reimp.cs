using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  string P = "Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/";
  var nomes = new[] { "111_residential_complex_modern_apartment_bui", "72_high_rise_office_building", "B58_apartamento_residencial" };
  var r = new System.Text.StringBuilder();
  foreach (var n in nomes) { AssetDatabase.ImportAsset(P + n + ".glb", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport); r.Append(n.Substring(0, 4) + "=" + (AssetDatabase.LoadAssetAtPath<GameObject>(P + n + ".glb") != null) + " "); }
  return r.ToString();
} }
