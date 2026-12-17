// agente EE 05/11: confere em Play (1) FormaCorpoOssos: cada osso na posição guardada (maior diferença em mm) e quantos estão no
// lote; (2) NVBoids: quantos pássaros andaram em 1 s, perto (<150 m) e longe. Só lê; não muda nada.
using System.Linq; using System.Reflection; using UnityEngine;
public static class Script {
  static System.Collections.Generic.Dictionary<Transform, Vector3> antes;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var fs = Object.FindObjectsByType<PipaVerse.AvatarProprio.FormaCorpoOssos>(FindObjectsSortMode.None);
    int ativos = 0, ossos = 0; float pior = 0f; string piorNome = "";
    var fO = typeof(PipaVerse.AvatarProprio.FormaCorpoOssos).GetField("ossos", BindingFlags.NonPublic | BindingFlags.Instance);
    var fP = typeof(PipaVerse.AvatarProprio.FormaCorpoOssos).GetField("posicoes", BindingFlags.NonPublic | BindingFlags.Instance);
    foreach (var f in fs) { if (!f.isActiveAndEnabled) continue; ativos++;
      var o = (System.Collections.Generic.List<Transform>)fO.GetValue(f); var p = (System.Collections.Generic.List<Vector3>)fP.GetValue(f);
      for (int i = 0; i < o.Count; i++) { if (!o[i]) continue; ossos++; float d = (o[i].localPosition - p[i]).magnitude; if (d > pior) { pior = d; piorNome = f.name + "/" + o[i].name; } } }
    var tLote = System.Type.GetType("PipaVerse.AvatarProprio.FormaCorpoOssosLote, Assembly-CSharp");
    string lote = "sem lote (código antigo)";
    if (tLote != null) { var todos = (System.Collections.IList)tLote.GetField("todos", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null); lote = "no lote " + todos.Count; }
    var cam = Camera.main.transform.position;
    var bs = Object.FindObjectsByType<NVBoids>(FindObjectsSortMode.None);
    var fb = typeof(NVBoids).GetField("birdsTransform", BindingFlags.NonPublic | BindingFlags.Instance);
    string aves = "";
    if (antes != null) { int pertoN = 0, pertoAndou = 0, longeN = 0, longeAndou = 0;
      foreach (var b in bs) { var ts = (Transform[])fb.GetValue(b); if (ts == null) continue; bool perto = (b.transform.position - cam).sqrMagnitude < 150f * 150f;
        foreach (var t in ts) { if (t == null || !antes.TryGetValue(t, out var a0)) continue; bool andou = (t.position - a0).sqrMagnitude > 0.01f; if (perto) { pertoN++; if (andou) pertoAndou++; } else { longeN++; if (andou) longeAndou++; } } }
      aves = $"; aves perto {pertoAndou}/{pertoN} andaram, longe {longeAndou}/{longeN}"; }
    antes = new System.Collections.Generic.Dictionary<Transform, Vector3>();
    foreach (var b in bs) { var ts = (Transform[])fb.GetValue(b); if (ts == null) continue; foreach (var t in ts) if (t != null) antes[t] = t.position; }
    return $"FormaCorpoOssos ativos {ativos}, ossos {ossos}, maior diferença {pior * 1000f:F3} mm ({piorNome}); {lote}; bandos {bs.Length}{aves}";
  }
}
