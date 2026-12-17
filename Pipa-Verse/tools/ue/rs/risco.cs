using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var g = Object.FindObjectsByType<PipaVerse.GestosNpc>(FindObjectsSortMode.None).Where(x => x.GetComponent<PipaVerse.Avatares.AvatarJogador>() is var a && a != null && a.Pronto && a.alturaAlvo > 1.5f).OrderBy(x => x.name).First();
  var sb = new StringBuilder(); var c = g.transform.position + Vector3.up * 1.35f;
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
    if (!r.enabled || !r.gameObject.activeInHierarchy) continue; var b = r.bounds;
    if (b.SqrDistance(c) > 0.04f || b.size.magnitude > 1.2f) continue;
    var t = r.transform; var cam = r.name; while (t.parent != null) { t = t.parent; cam = t.name + "/" + cam; } sb.Append(cam + " | ");
  }
  return sb.ToString(); } }
