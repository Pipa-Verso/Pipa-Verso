using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Collections.Generic; using System.Reflection; using System.Linq;
public static class Script { public static string Run() {
  var c = EditorSceneManager.GetActiveScene();
  string copia = "Assets/PipaVerse/Cenas/ReeloCity_suja_" + System.DateTime.Now.ToString("HHmm") + ".unity";
  bool ok = EditorSceneManager.SaveScene(c, copia, true);
  var u = new List<string>(); var r = new List<string>();
  var m = typeof(Undo).GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).FirstOrDefault(x => x.Name == "GetRecords" && x.GetParameters().Length == 2);
  if (m != null) m.Invoke(null, new object[] { u, r });
  return $"copia {copia} ok={ok} | undo({u.Count}): {string.Join(" / ", u.Skip(System.Math.Max(0, u.Count - 25)))}";
} }
