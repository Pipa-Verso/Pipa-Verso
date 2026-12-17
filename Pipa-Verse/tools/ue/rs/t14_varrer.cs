using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
// T14 21/10: cápsula do jogador (CharacterController igual ao Jogador.Configurar) bate em cada prédio/casa vindo de 12 direções
// e depois tenta sair (para trás, esquerda, direita). PRESO = não sai 0,25 m em nenhuma. Só lê; não grava a cena.
public static class Script {
  static readonly string[] Grupos = {
    "ReeloCityBairros/CasasNovas/Quadras/*","ReeloCityBairros/CasasNovas/Praca/*","ReeloCityBairros/CasasNovas/LajeNova_Favela/*","ReeloCityBairros/CasasNovas/LajeNova/*",
    "ReeloCityBairros/Bairro_Centro/PrediosNovos/*","ReeloCityBairros/Bairro_Centro/PrediosReais/*","ReeloCityBairros/Bairro_Centro/Elevadores_Torres/*",
    "ReeloCityBairros/Bairro_Centro/Predio_*","ReeloCityBairros/Bairro_Centro/Torre_*","ReeloCityBairros/Bairro_Centro/Terraco_*",
    "ReeloCityBairros/Bairro_LajeNova/Predio_*","ReeloCityBairros/Bairro_Parque/Predio*","ReeloCityBairros/Bairro_Parque/Barraca*","ReeloCityBairros/Bairro_Praca/Quarteirao*",
    "ReeloCityBairros/Bairro_Praca/Zeladoria*","ReeloCityBairros/Bairro_Vila/Oficina_Quintal_G125","Lojas_Rodas/*","ReeloCityBairros/Bairro_Arena/*" };
  static IEnumerable<Transform> Unidades(string g) {
    int i = g.LastIndexOf('/'); var pai = GameObject.Find(g.Substring(0, i)); if (pai == null) yield break;
    string pad = g.Substring(i + 1);
    if (pad.EndsWith("*")) { string pre = pad.TrimEnd('*'); foreach (Transform c in pai.transform) if (c.name.StartsWith(pre)) yield return c; }
    else { var t = pai.transform.Find(pad); if (t) yield return t; }
  }
  public static string Run() {
    string arg = "@ARG@"; int g0 = 0, g1 = Grupos.Length; if (!arg.StartsWith("@")) { var p = arg.Split('-'); g0 = int.Parse(p[0]); g1 = int.Parse(p[1]); }
    var go = new GameObject("t14_cc_tmp"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 9;
    var cc = go.AddComponent<CharacterController>(); cc.radius = 0.32f; cc.height = 1.84f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.2f; cc.slopeLimit = 50; cc.skinWidth = 0.02f; cc.minMoveDistance = 0;
    Physics.SyncTransforms();
    int mask = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
    var sb = new StringBuilder(); int nU = 0, nP = 0, nPres = 0, nDentro = 0, nEntrou = 0;
    var t0 = System.DateTime.Now;
    for (int gi = g0; gi < g1 && gi < Grupos.Length; gi++) foreach (var u in Unidades(Grupos[gi]).ToList()) {
      var cols = u.GetComponentsInChildren<Collider>(false).Where(c => c.enabled && !c.isTrigger).ToArray(); if (cols.Length == 0) continue;
      var b = cols[0].bounds; foreach (var c in cols) b.Encapsulate(c.bounds);
      if (b.size.y < 2.2f) continue; nU++;
      var presos = new List<string>();
      for (int k = 0; k < 12; k++) {
        float a = k * 30f * Mathf.Deg2Rad; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
        float ext = Mathf.Abs(d.x) * b.extents.x + Mathf.Abs(d.z) * b.extents.z;
        var ini = new Vector3(b.center.x, 0, b.center.z) + d * (ext + 2.0f);
        if (!Physics.Raycast(new Vector3(ini.x, b.min.y + 2.5f, ini.z), Vector3.down, out var hc, 8f, mask, QueryTriggerInteraction.Ignore)) continue;
        ini.y = hc.point.y + 0.03f;
        if (Physics.CheckCapsule(ini + Vector3.up * 0.34f, ini + Vector3.up * 1.5f, 0.3f, mask, QueryTriggerInteraction.Ignore)) continue;
        if (Coberto(ini, mask)) continue;   // começa só ao ar livre (fora de qualquer casa)
        nP++;
        go.transform.position = ini; Physics.SyncTransforms();
        // aproxima a 6 m/s (50 Hz) até 2 m além do centro, para quando encostar 6 passos
        int enc = 0; float maxD = ext + 2.0f + 2.0f;
        for (int s = 0; s < 400; s++) {
          var antes = go.transform.position;
          var f = cc.Move(-d * 0.12f + Vector3.down * 0.35f);
          var mv = go.transform.position - antes; mv.y = 0;
          if (mv.magnitude < 0.03f) { if (++enc >= 6) break; } else enc = 0;
          if (Vector3.Dot(go.transform.position - ini, -d) > maxD) break;
        }
        var bate = go.transform.position;
        // tenta sair: trás, esquerda, direita (3 m cada, voltando ao ponto da batida)
        float melhor = 0f; var lado = Vector3.Cross(Vector3.up, d);
        foreach (var e in new[] { d, lado, -lado, (d + lado).normalized, (d - lado).normalized }) {
          go.transform.position = bate; Physics.SyncTransforms();
          for (int s = 0; s < 25; s++) cc.Move(e * 0.12f + Vector3.down * 0.35f);
          var dd = go.transform.position - bate; dd.y = 0; melhor = Mathf.Max(melhor, dd.magnitude);
          if (melhor > 1.0f) break;
        }
        // está dentro de algum colisor?
        go.transform.position = bate; Physics.SyncTransforms();
        var dentro = Physics.OverlapCapsule(bate + Vector3.up * 0.4f, bate + Vector3.up * 1.4f, 0.24f, mask, QueryTriggerInteraction.Ignore).Where(c => c != cc).Select(c => c.name).Distinct().ToArray();
        bool entrou = Coberto(bate, mask);
        if (entrou) nEntrou++;
        if (melhor < 0.25f || dentro.Length > 0 || entrou) {
          if (melhor < 0.25f) nPres++; if (dentro.Length > 0) nDentro++;
          // quem segura: colisores em volta
          var viz = Physics.OverlapCapsule(bate + Vector3.up * 0.30f, bate + Vector3.up * 1.54f, 0.36f, mask, QueryTriggerInteraction.Ignore).Where(c => c != cc).Select(Desc).Distinct().Take(6);
          presos.Add($"  dir{k*30} {(entrou?"ENTROU ":"")}{(melhor<0.25f?"PRESO ":"")}sai={melhor:F2} dentro={string.Join("/", dentro)} pos=({bate.x:F2};{bate.y:F2};{bate.z:F2}) viz={string.Join(",", viz)}");
        }
      }
      if (presos.Count > 0) { sb.AppendLine($"{GetPath(u)} b=({b.center.x:F1};{b.center.z:F1}) tam=({b.size.x:F1}x{b.size.y:F1}x{b.size.z:F1}) cols={cols.Length}"); foreach (var s in presos) sb.AppendLine(s); }
    }
    Object.DestroyImmediate(go);
    var cab = $"grupos {g0}-{g1} unidades={nU} sondas={nP} presos={nPres} dentro={nDentro} entrou={nEntrou} tempo={(System.DateTime.Now - t0).TotalSeconds:F0}s\n";
    System.IO.File.WriteAllText($"D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/varredura_{arg.Replace("@","")}.txt", cab + sb.ToString());
    return cab;
  }
  static Dictionary<Mesh, string> cache = new Dictionary<Mesh, string>();
  public static string Desc(Collider c) {
    var m = c as MeshCollider; if (!m) return c.name + "[" + c.GetType().Name + "]";
    var me = m.sharedMesh; if (!me) return c.name + "[M null]";
    if (!cache.TryGetValue(me, out var info)) {
      var lb = me.bounds.size; var sc = c.transform.lossyScale; var ext = new Vector3(Mathf.Abs(lb.x*sc.x), Mathf.Abs(lb.y*sc.y), Mathf.Abs(lb.z*sc.z));
      float fino = Mathf.Min(ext.x, Mathf.Min(ext.y, ext.z));
      int bordas = -1;
      if (me.isReadable && me.vertexCount < 60000) {
        var v = me.vertices; var t = me.triangles; var id = new int[v.Length]; var mapa = new Dictionary<Vector3Int,int>();
        for (int i = 0; i < v.Length; i++) { var k = new Vector3Int(Mathf.RoundToInt(v[i].x*1000), Mathf.RoundToInt(v[i].y*1000), Mathf.RoundToInt(v[i].z*1000)); if (!mapa.TryGetValue(k, out var q)) { q = mapa.Count; mapa[k] = q; } id[i] = q; }
        var ar = new Dictionary<long,int>();
        for (int i = 0; i < t.Length; i += 3) for (int e = 0; e < 3; e++) { int a = id[t[i+e]], b = id[t[i+(e+1)%3]]; if (a == b) continue; long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; ar.TryGetValue(key, out var n); ar[key] = n + 1; }
        bordas = ar.Values.Count(n => n == 1);
      }
      info = $"v{me.vertexCount} fino{fino:F2} bordas{bordas}"; cache[me] = info;
    }
    return c.name + "[" + (m.convex ? "CVX " : "") + info + "]";
  }
  static bool Coberto(Vector3 p, int mask) { bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true; bool r = Physics.Raycast(p + Vector3.up * 1.0f, Vector3.up, 40f, mask, QueryTriggerInteraction.Ignore); Physics.queriesHitBackfaces = hb; return r; }
  static string GetPath(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
