using UnityEngine; using UnityEditor;
public static class Script {
  public static string Run() {
    AssetDatabase.Refresh();
    var t = System.Type.GetType("PipaVerse.Skate, Assembly-CSharp");
    var f = t?.GetField("REMADA_PE", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
    int n = 0; foreach (var nome in new[] { "andar", "remar", "remar_entra", "remar_sai", "curva_esq", "curva_dir", "frear", "ollie_pop", "ollie_ar" })
      if (Resources.Load<TextAsset>("pose_skate_" + nome) != null && Resources.Load<TextAsset>("skate_" + nome) != null) n++;
    return $"compilando={EditorApplication.isCompiling} play={EditorApplication.isPlaying} skate_novo={(f != null)} clipes={n}/9";
  }
}
