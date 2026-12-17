using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  var sb = new StringBuilder();
  var raiz = sc.GetRootGameObjects().First(g => g.name == "ReeloCityBairros").transform;
  foreach (Transform b in raiz) {
    var mc = b.GetComponentsInChildren<MeshCollider>(true);
    sb.AppendLine($"{b.name} filhos={b.childCount} mesh={mc.Length} box={b.GetComponentsInChildren<BoxCollider>(true).Length}");
    foreach (Transform c in b) { var m2 = c.GetComponentsInChildren<MeshCollider>(true).Length; if (m2>0 || c.childCount>20) sb.AppendLine($"   {c.name} filhos={c.childCount} mesh={m2} box={c.GetComponentsInChildren<BoxCollider>(true).Length}"); }
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/bairros.txt", sb.ToString());
  return "ok";
}}
