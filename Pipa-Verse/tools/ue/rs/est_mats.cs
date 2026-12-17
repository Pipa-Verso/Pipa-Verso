using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var est = GameObject.Find("ReeloCityBairros").GetComponentsInChildren<Renderer>(true).Where(r => r.sharedMaterials.Any(m => m && m.GetTexturePropertyNames().Any(p => m.GetTexture(p) && m.GetTexture(p).name.StartsWith("est_")))).ToList();
  var s = ""; const string F = "Assets/PipaVerse/Cenario/ReeloCity/Estatuas/";
  foreach (var r in est) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) { var p = AssetDatabase.GetAssetPath(ms[i]);
      if (p.EndsWith(".glb")) { var c = new Material(ms[i]) { name = ms[i].name + "_2k" }; var arq = F + c.name.Replace("/", "_") + ".mat"; AssetDatabase.CreateAsset(c, arq); ms[i] = c; s += $"{r.name}: {p} -> {arq}; "; } }
    r.sharedMaterials = ms; }
  AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  return s == "" ? "nenhum renderer com a textura nova (" + est.Count + ")" : s;
} }
