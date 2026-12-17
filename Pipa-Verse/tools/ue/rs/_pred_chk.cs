using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var a = System.IO.Directory.GetFiles("Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro", "*.glb").Select(x => x.Replace(System.IO.Path.DirectorySeparatorChar,'/')).ToList();
  var ruins = a.Where(x => AssetDatabase.LoadAssetAtPath<GameObject>(x) == null).Select(System.IO.Path.GetFileName).ToList();
  return $"ok {a.Count - ruins.Count}/{a.Count} ruins: " + string.Join(",", ruins) + $" play={EditorApplication.isPlaying}";
} }
