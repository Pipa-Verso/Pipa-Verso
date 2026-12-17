using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
// T14 2ª tentativa (21/10) — SÓ MEDE (não salva). Para cada colisor que a 1ª tentativa deixou CONVEXO, procura espaço onde o
// jogador ficava em pé ANTES (malha) e agora é bloqueado (convexo) = parede/piso invisível. Também anda com a cápsula da
// entrada de cada torre até a frente da cabine do elevador, nos dois estados.
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/";
  static int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    var t0 = System.DateTime.Now;
    var lista = new List<MeshCollider>(); var nomes = new List<string>();
    foreach (var l in System.IO.File.ReadAllLines(PASTA + "antes/colisores_convertidos.txt")) {
      var p = l.Split('\t'); var go = GameObject.Find(p[0]); if (!go) continue;
      var mc = go.GetComponents<MeshCollider>().ElementAtOrDefault(int.Parse(p[1])); if (mc && mc.convex) { lista.Add(mc); nomes.Add(p[0]); }
    }
    var setCvx = new HashSet<Collider>(lista.Cast<Collider>());
    string elevA = Elevadores("convexo");
    // estado ORIGINAL (malha) para achar pontos em pé livres
    foreach (var mc in lista) mc.convex = false; Physics.SyncTransforms();
    string elevB = Elevadores("malha");
    var pts = new List<(int, Vector3)>();
    for (int i = 0; i < lista.Count; i++) {
      var b = lista[i].bounds; b.Expand(new Vector3(0.7f, 0, 0.7f));
      float passo = 0.3f; while ((b.size.x / passo) * (b.size.z / passo) > 6000) passo *= 1.25f;
      for (float x = b.min.x; x <= b.max.x; x += passo) for (float z = b.min.z; z <= b.max.z; z += passo) {
        var o = new Vector3(x, b.max.y + 0.5f, z);
        foreach (var h in Physics.RaycastAll(o, Vector3.down, b.size.y + 2.5f, MASK, QueryTriggerInteraction.Ignore)) {
          if (h.normal.y < 0.7f) continue; var f = h.point;
          if (f.y < b.min.y - 1.0f) continue;
          if (Physics.CheckCapsule(f + Vector3.up * 0.52f, f + Vector3.up * 1.52f, 0.30f, MASK, QueryTriggerInteraction.Ignore)) continue;
          pts.Add((i, f));
        }
      }
    }
    foreach (var mc in lista) mc.convex = true; Physics.SyncTransforms();
    var perdido = new Dictionary<Collider, List<Vector3>>();
    foreach (var (i, f) in pts) {
      foreach (var c in Physics.OverlapCapsule(f + Vector3.up * 0.52f, f + Vector3.up * 1.52f, 0.30f, MASK, QueryTriggerInteraction.Ignore)) {
        if (!setCvx.Contains(c)) continue;
        if (!perdido.TryGetValue(c, out var ls)) perdido[c] = ls = new List<Vector3>();
        if (!ls.Any(q => (q - f).sqrMagnitude < 0.04f)) ls.Add(f);
      }
    }
    var sb = new StringBuilder(); var porGrupo = new Dictionary<string, int>();
    foreach (var kv in perdido.OrderByDescending(k => k.Value.Count)) {
      var cam = Caminho(kv.Key.transform); var pts2 = kv.Value;
      var g = cam.Split('/'); string grp = g.Length > 2 ? g[1] + "/" + g[2] : cam; porGrupo.TryGetValue(grp, out var q); porGrupo[grp] = q + 1;
      float ymin = pts2.Min(p => p.y), ymax = pts2.Max(p => p.y);
      sb.AppendLine($"{cam}\tpontos={pts2.Count}\ty={ymin:F2}..{ymax:F2}\tex=" + string.Join(" ", pts2.Take(4).Select(p => $"({p.x:F2};{p.y:F2};{p.z:F2})")));
    }
    var cab = $"convexos={lista.Count} pontos_livres_antes={pts.Count} colisores_com_espaco_perdido={perdido.Count} pontos_perdidos={perdido.Values.Sum(v => v.Count)} porGrupo=[{string.Join(" ", porGrupo.Select(k => k.Key + ":" + k.Value))}] tempo={(System.DateTime.Now - t0).TotalSeconds:F0}s";
    System.IO.File.WriteAllText(PASTA + "fantasma_convexos.txt", cab + "\n" + sb.ToString());
    System.IO.File.WriteAllText(PASTA + "elevadores_acesso.txt", "ESTADO ATUAL (convexo):\n" + elevA + "\nESTADO ORIGINAL (malha):\n" + elevB);
    return cab + " || " + elevA.Replace("\n", " | ");
  }
  // anda com a cápsula do jogador da entrada (calçada) até 1 m em frente à cabine; folhas de vidro e portas da cabine
  // desligadas durante o teste (no jogo a porta de vidro abre sozinha)
  static string Elevadores(string estado) {
    var sb = new StringBuilder();
    var tipo = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetTypes().FirstOrDefault(t => t.Name == "ElevadorTorre")).FirstOrDefault(t => t != null);
    if (tipo == null) return "sem tipo";
    var go = new GameObject("t14_cc_elev"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 9;
    var cc = go.AddComponent<CharacterController>(); cc.radius = 0.32f; cc.height = 1.84f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.2f; cc.slopeLimit = 50; cc.skinWidth = 0.02f; cc.minMoveDistance = 0;
    foreach (var o in Object.FindObjectsByType(tipo, FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var mb = (MonoBehaviour)o;
      string torre = (string)tipo.GetField("torre").GetValue(mb);
      var entrada = (Vector3)tipo.GetField("entrada").GetValue(mb);
      var ter = tipo.GetField("terreo").GetValue(mb); var tt = ter.GetType();
      var c = (Vector3)tt.GetField("centro").GetValue(ter); var fr = (Vector3)tt.GetField("frente").GetValue(ter); fr.y = 0; fr.Normalize();
      var desl = new List<Collider>();
      foreach (var fv in (System.Array)tipo.GetField("vidro").GetValue(mb)) { var tf = (Transform)fv.GetType().GetField("folha").GetValue(fv); if (tf) desl.AddRange(tf.GetComponentsInChildren<Collider>().Where(x => x.enabled)); }
      foreach (var nm in new[] { "portaEsq", "portaDir" }) { var tf = (Transform)tt.GetField(nm).GetValue(ter); if (tf) desl.AddRange(tf.GetComponentsInChildren<Collider>().Where(x => x.enabled)); }
      foreach (var x in desl) x.enabled = false;
      Physics.SyncTransforms();
      var alvo = c + fr * 1.0f;
      Vector3 ini = entrada;
      if (Physics.Raycast(entrada + Vector3.up * 1.5f, Vector3.down, out var hc, 4f, MASK, QueryTriggerInteraction.Ignore)) ini = hc.point + Vector3.up * 0.03f;
      go.transform.position = ini; Physics.SyncTransforms();
      bool inicioLivre = !Physics.CheckCapsule(ini + Vector3.up * 0.38f, ini + Vector3.up * 1.52f, 0.30f, MASK, QueryTriggerInteraction.Ignore);
      var dentroIni = Physics.OverlapCapsule(ini + Vector3.up * 0.38f, ini + Vector3.up * 1.52f, 0.30f, MASK, QueryTriggerInteraction.Ignore).Select(x => x.name + ((x is MeshCollider m && m.convex) ? "(CVX)" : "")).Distinct();
      float melhor = 99; int s;
      for (s = 0; s < 600; s++) {
        var d = alvo - go.transform.position; d.y = 0; float dist = d.magnitude; melhor = Mathf.Min(melhor, dist);
        if (dist < 0.35f) break;
        cc.Move(d.normalized * Mathf.Min(0.12f, dist) + Vector3.down * 0.35f);
      }
      var fim = go.transform.position;
      sb.AppendLine($"{torre}: chegou={(melhor < 0.35f)} falta={melhor:F2} passos={s} inicio_livre={inicioLivre} sobreposto_inicio=[{string.Join(",", dentroIni)}] fim=({fim.x:F2};{fim.y:F2};{fim.z:F2}) alvo=({alvo.x:F2};{alvo.y:F2};{alvo.z:F2})");
      foreach (var x in desl) x.enabled = true;
    }
    Object.DestroyImmediate(go); Physics.SyncTransforms();
    return sb.ToString();
  }
}
