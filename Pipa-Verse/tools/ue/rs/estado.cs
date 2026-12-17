using UnityEditor; using UnityEngine.SceneManagement;
public static class Script { public static string Run() { AssetDatabase.Refresh(); var c = SceneManager.GetActiveScene();
  var gs = new[] { "Fusca", "Chevette", "Kia", "Onibus" }; var s = "";
  foreach (var g in gs) { var a = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>($"Assets/PipaVerse/Veiculos/{g}/{g}.glb"); s += g + "=" + (a != null ? a.transform.childCount + " filhos" : "nao importado") + "; "; }
  return $"play={EditorApplication.isPlaying} compilando={EditorApplication.isCompiling} cena={c.path} suja={c.isDirty} | {s}"; } }
