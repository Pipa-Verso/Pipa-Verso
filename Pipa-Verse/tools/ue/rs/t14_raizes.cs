using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  var sb = new StringBuilder(); sb.AppendLine(sc.path);
  foreach (var r in sc.GetRootGameObjects()) {
    var mc = r.GetComponentsInChildren<MeshCollider>(true); var bc = r.GetComponentsInChildren<BoxCollider>(true);
    int conv = mc.Count(m => m.convex);
    sb.AppendLine($"{r.name} filhos={r.transform.childCount} mesh={mc.Length}(convex {conv}) box={bc.Length} caps={r.GetComponentsInChildren<CapsuleCollider>(true).Length}");
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/raizes.txt", sb.ToString());
  return "ok";
}}
