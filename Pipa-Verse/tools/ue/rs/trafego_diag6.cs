// [09/10/2026] Diagnóstico (só leitura): carros perto do jogador — trânsito (estado do motorista) e qualquer objeto com cara de carro.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Reflection;
public static class Script {
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
  static object F(object o, string n) => o.GetType().GetField(n, BF)?.GetValue(o);
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var sb = new StringBuilder(); var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var pj = j.transform.position; sb.AppendLine("jogador " + pj);
    var tr = PipaVerse.TrafegoCidade.Instancia;
    foreach (var m in tr.Motoristas.Where(x => x != null && (x.pos - pj).sqrMagnitude < 40 * 40).OrderBy(x => (x.pos - pj).sqrMagnitude))
      sb.AppendLine($"TRAF {m.name} d={(m.pos - pj).magnitude:0.0} pos={m.pos} v={m.v:0.0} desvio={m.desvio:0.00} alvo={F(m, "desvioAlvo")} bloq={F(m, "bloqueioAbs")} sAbs={F(m, "sAbs")} parado={F(m, "parado")} re={F(m, "re")}");
    // objetos grandes (3–7 m) com renderers perto, fora do trânsito
    var vistos = new System.Collections.Generic.HashSet<Transform>();
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
      if (r.transform.IsChildOf(tr.transform) || (r.bounds.center - pj).sqrMagnitude > 30 * 30) continue;
      // sobe enquanto o pai ainda for "do tamanho de um carro"
      Transform a = r.transform; while (a.parent != null) { var rs = a.parent.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds); if (b.size.magnitude > 8f) break; a = a.parent; }
      if (!vistos.Add(a)) continue;
      var rr = a.GetComponentsInChildren<Renderer>(); var bb = rr[0].bounds; foreach (var x in rr) bb.Encapsulate(x.bounds);
      float lmax = Mathf.Max(bb.size.x, bb.size.z), lmin = Mathf.Min(bb.size.x, bb.size.z);
      if (lmax < 3.3f || lmax > 7f || lmin < 1.4f || bb.size.y < 1.1f || bb.size.y > 2.5f) continue;
      string cam = a.name; for (var p = a.parent; p != null; p = p.parent) cam = p.name + "/" + cam;
      sb.AppendLine($"OBJ {cam} centro={bb.center} tam={bb.size} cols={a.GetComponentsInChildren<Collider>().Length} camada={a.gameObject.layer}");
    }
    return sb.ToString();
  }
}
