using UnityEngine; using UnityEditor;
public static class Script {
  public static string Run() {
    AssetDatabase.Refresh();
    var a = System.Type.GetType("PipaVerse.BikeEmpurrar, Assembly-CSharp");
    var b = System.Type.GetType("PipaVerse.SkateCarregar, Assembly-CSharp");
    int n = 0; foreach (var nome in new[] { "pose_bmx_pegar_guidao", "pose_bmx_empurrar", "bmx_empurrar_bike", "pose_skate_pegar", "pose_skate_carregar", "pose_skate_largar", "skate_pegar", "skate_carregar", "skate_largar" })
      if (Resources.Load<TextAsset>(nome) != null) n++;
    return $"compilando={EditorApplication.isCompiling} play={EditorApplication.isPlaying} bike={(a != null)} skate={(b != null)} json={n}/9";
  }
}
