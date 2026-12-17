// 29/10/2026 (cenário T04): SÓ LEITURA — conferência da T04 na cena de hoje, item por item da REPROVACAO
using UnityEngine; using UnityEngine.AI; using System.Text; using System.Linq;
public static class Script {
  static string C(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    var sb = new StringBuilder();
    var raiz = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Muros_T04");
    sb.AppendLine("[peças] " + string.Join(", ", raiz.transform.Cast<Transform>().Select(t => t.name + "(col " + t.GetComponentsInChildren<Collider>().Length + ", tris " + (t.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh ? mf.sharedMesh.triangles.Length / 3 : 0) + ")")));
    // espessura por raio na malha visível (MeshCollider temporário não: usa os BoxCollider) + NavMesh através
    var cortes = new (string n, Vector3 a, Vector3 b)[] { ("campinho sul (print 37)", new Vector3(31, 3.6f, -6.5f), new Vector3(31, 3.6f, -9.5f)), ("campinho norte", new Vector3(37, 3.6f, 22.5f), new Vector3(37, 3.6f, 25.5f)),
      ("campinho oeste", new Vector3(23.5f, 3.6f, 0), new Vector3(20.5f, 3.6f, 0)), ("campinho leste", new Vector3(50.5f, 3.6f, 16), new Vector3(53.5f, 3.6f, 16)),
      ("canteiro (fundo)", new Vector3(37, 3.6f, -9.6f), new Vector3(37, 3.6f, -14f)), ("mureta P6", new Vector3(-38.2f, 6.5f, -25f), new Vector3(-38.2f, 6.5f, -28f)), ("mureta P13", new Vector3(0, 13.5f, -87f), new Vector3(0, 13.5f, -90f)) };
    foreach (var c in cortes) {
      var d = (c.b - c.a).normalized; float L = (c.b - c.a).magnitude;
      bool ida = Physics.Raycast(c.a, d, out var h1, L, ~0, QueryTriggerInteraction.Ignore); bool volta = Physics.Raycast(c.b, -d, out var h2, L, ~0, QueryTriggerInteraction.Ignore);
      string esp = ida && volta ? ((c.b - d * h2.distance) - (c.a + d * h1.distance)).magnitude.ToString("F3") : "?";
      var na = c.a; na.y -= 0.6f; var nb = c.b; nb.y -= 0.6f; string nav = "sem NavMesh";
      if (NavMesh.SamplePosition(na, out var sa, 1.5f, NavMesh.AllAreas) && NavMesh.SamplePosition(nb, out var sbb, 1.5f, NavMesh.AllAreas)) nav = NavMesh.Raycast(sa.position, sbb.position, out var nh, NavMesh.AllAreas) ? "NavMesh.Raycast BLOQUEADO em " + nh.position.ToString("F2") : "NavMesh ATRAVESSA";
      var meio = (c.a + d * (ida ? h1.distance + 0.05f : L / 2)); meio.y -= 0.6f; bool navDentro = NavMesh.SamplePosition(meio, out var sm, 0.10f, NavMesh.AllAreas);
      sb.AppendLine($"[{c.n}] bate em {(ida ? h1.collider.name : "nada")}; espessura {esp} m; {nav}; NavMesh dentro do muro: {(navDentro ? "SIM " + sm.position.ToString("F2") : "não")}");
    }
    // caminho de dentro para fora do campinho pelas passagens
    if (NavMesh.SamplePosition(new Vector3(37, 3.05f, 8), out var c0, 2, NavMesh.AllAreas))
      foreach (var alvo in new[] { new Vector3(16, 3.05f, 7.9f), new Vector3(58, 3.05f, 7.9f) }) { var p = new NavMeshPath(); if (NavMesh.SamplePosition(alvo, out var s1, 3, NavMesh.AllAreas)) { NavMesh.CalculatePath(c0.position, s1.position, NavMesh.AllAreas, p); sb.AppendLine($"[caminho centro do campinho -> {alvo}] {p.status}"); } }
    // elementos planos da reprovação 2: ainda têm colisor?
    int fer = 0, ferC = 0, cf = 0, cfC = 0, cp = 0, cpC = 0;
    foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { var n = mr.name; bool col = mr.GetComponent<Collider>() != null;
      if (n.Contains("Fer_forg")) { fer++; if (col) ferC++; } else if (n.Contains("CF_Ferro_grade")) { cf++; if (col) cfC++; } else if (n.StartsWith("Canteiro_palma")) { cp++; if (col || mr.GetComponentInChildren<Collider>()) cpC++; } }
    sb.AppendLine($"[grades/canteiros] Fer_forgé {ferC}/{fer} com colisor; CF_Ferro_grade {cfC}/{cf}; Canteiro_palma {cpC}/{cp}");
    foreach (var n in new[] { "SM_Facade_ReeloPipas", "SM_Interior_Estrutura_ReeloPipas", "SM_Facade_ReeloWear", "SM_Interior_Estrutura_ReeloWear", "SM_Facade_BarbeariaDaQuebrada", "SM_Interior_Estrutura_BarbeariaDaQuebrada" }) {
      var g = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).FirstOrDefault(m => m.name == n); sb.Append($"{n}:{(g == null ? "não achei" : (g.GetComponent<Collider>() ? "colisor ok" : "SEM colisor"))}; "); }
    sb.AppendLine();
    // vaso do E12 x platibanda G107
    var pl = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Muros_T04/Platibanda_G107_Oeste");
    if (pl) { var pc = pl.GetComponentInChildren<Collider>(); if (pc == null) return sb + "sem colisor na platibanda"; var b = pc.bounds; sb.AppendLine($"[E12] platibanda G107 oeste x {b.min.x:F2}..{b.max.x:F2} z {b.min.z:F2}..{b.max.z:F2}; colisores tocando a caixa (folga 2 cm): " + string.Join(", ", Physics.OverlapBox(b.center, b.extents + Vector3.one * 0.02f).Where(c => !c.transform.IsChildOf(pl.transform)).Select(c => c.name).Distinct())); }
    return sb.ToString();
  }
}
