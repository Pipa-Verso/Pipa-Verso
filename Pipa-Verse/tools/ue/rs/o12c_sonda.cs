// o12c: o que há em volta de um estacionado (raios horizontais a 1 m): colisor, pai, raiz, materiais — só leitura
using UnityEngine; using System.Text;
public static class Script { public static string Run() { var c = GameObject.Find("PovoamentoCidade/carro_Vila_7"); if (c == null) return "sem";
  var sb = new StringBuilder(); var o = c.transform.position + Vector3.up * 1f;
  foreach (var d in new[] { c.transform.forward, -c.transform.forward, c.transform.right, -c.transform.right }) {
    RaycastHit h = default; bool achou = false; float best = 99f;
    foreach (var x in Physics.RaycastAll(o, d, 8f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Collide)) if (!x.collider.transform.IsChildOf(c.transform) && x.distance < best) { best = x.distance; h = x; achou = true; }
    if (achou) {
      var r = h.collider.GetComponent<Renderer>(); string mats = ""; if (r != null) foreach (var m in r.sharedMaterials) if (m) mats += m.name + ";";
      sb.AppendLine($"dir {d:F1}: {h.distance:F1} m {h.collider.name} pai={h.collider.transform.parent?.name} raiz={h.collider.transform.root.name} cena={h.collider.gameObject.scene.name} mats={mats}"); }
    else sb.AppendLine($"dir {d:F1}: nada"); }
  return sb.ToString(); } }
