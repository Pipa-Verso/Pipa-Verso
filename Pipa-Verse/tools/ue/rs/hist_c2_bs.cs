using UnityEngine; using System.Linq; using System.Text;
// 16/10/2026: lista as blend shapes das malhas de um avatar montado (só leitura)
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var am = Object.FindObjectsByType<PipaVerse.AvatarProprio.AvatarMontado>(FindObjectsSortMode.None);
  if (am.Length == 0) return "sem avatar";
  var raiz = am[0].transform; sb.Append(raiz.name + " n=" + am.Length + " | ");
  foreach (var r in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
    var m = r.sharedMesh; if (!m) continue;
    sb.Append(r.name).Append(" [").Append(m.blendShapeCount).Append("]: ");
    for (int i = 0; i < m.blendShapeCount; i++) sb.Append(m.GetBlendShapeName(i)).Append(' ');
    sb.Append(" || ");
  }
  return sb.ToString(); } }
