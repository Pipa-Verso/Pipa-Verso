// [09/10/2026] Diagnóstico (só leitura): malhas dos carros de ModelosCenario legíveis? bikes: colisores/camada; largura da rua ali.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var sb = new StringBuilder();
    var mc = GameObject.Find("ModelosCenario");
    foreach (Transform c in mc.transform) { if (!c.name.StartsWith("carro_")) continue;
      var mfs = c.GetComponentsInChildren<MeshFilter>(); int leg = mfs.Count(m => m.sharedMesh != null && m.sharedMesh.isReadable); int tri = mfs.Sum(m => m.sharedMesh != null ? (int)(m.sharedMesh.GetIndexCount(0) / 3) : 0);
      var smr = c.GetComponentsInChildren<SkinnedMeshRenderer>().Length;
      sb.AppendLine($"{c.name}: {mfs.Length} malhas, legíveis {leg}, ~{tri} tri, skinned {smr}, escala {c.lossyScale}, rot {c.eulerAngles}");
      // chão em volta: largura de asfalto pela altura (passo 0,5 m para os lados)
      var p = c.position; var lado = c.right; string perfil = "";
      for (float x = -8; x <= 8; x += 1f) { var o = p + lado * x + Vector3.up * 3; perfil += Physics.Raycast(o, Vector3.down, out var h, 6, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? $"{h.point.y:F2}({h.collider.name.Substring(0, Mathf.Min(8, h.collider.name.Length))}) " : "-- "; }
      sb.AppendLine("   perfil lateral -8..8: " + perfil);
    }
    foreach (var b in Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None).Take(3)) sb.AppendLine($"bike {b.name} L{b.gameObject.layer} cols: " + string.Join(",", b.GetComponentsInChildren<Collider>().Select(k => k.GetType().Name + (k.isTrigger ? "T" : "") + " L" + k.gameObject.layer)));
    return sb.ToString();
  }
}
