using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
// 29/10/2026 (cenário T14): SÓ LEITURA — mesma varredura de cápsula do t14v3 (957 prédios/casas, 24 direções, a pé e de bike) na cena ATUAL.
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/";
  static int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() { var t0=System.DateTime.Now; var r = Varrer("@ARG@"); return $"t={(System.DateTime.Now-t0).TotalSeconds:F0}s " + r.Substring(0, Mathf.Min(3000, r.Length)); }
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
  public static string Varrer(string modo) {
    var go = new GameObject("t14_cc_tmp"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 9;
    var cc = go.AddComponent<CharacterController>(); cc.radius = 0.32f; cc.height = 1.84f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.2f; cc.slopeLimit = 50; cc.skinWidth = 0.02f; cc.minMoveDistance = 0;
    Physics.SyncTransforms();
    var sb = new StringBuilder(); int nU = 0, nP = 0, nPres = 0;
    float[] passos = { 0.12f, 0.22f };
    for (int gi = 0; gi < Grupos.Length; gi++) foreach (var u in Unidades(Grupos[gi]).ToList()) {
      var cols = u.GetComponentsInChildren<Collider>(false).Where(c => c.enabled && !c.isTrigger).ToArray(); if (cols.Length == 0) continue;
      var b = cols[0].bounds; foreach (var c in cols) b.Encapsulate(c.bounds);
      if (b.size.y < 2.2f) continue; nU++;
      for (int k = 0; k < 24; k++) foreach (var passo in passos) {
        float a = k * 15f * Mathf.Deg2Rad; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
        float ext = Mathf.Abs(d.x) * b.extents.x + Mathf.Abs(d.z) * b.extents.z;
        var lado0 = Vector3.Cross(Vector3.up, d);
        var alvo = new Vector3(b.center.x, 0, b.center.z) + (k % 2 == 1 ? lado0 * (Mathf.Abs(lado0.x) * b.extents.x + Mathf.Abs(lado0.z) * b.extents.z) * 0.7f : Vector3.zero);
        var ini = alvo + d * (ext + 2.0f);
        if (!Physics.Raycast(new Vector3(ini.x, b.min.y + 2.5f, ini.z), Vector3.down, out var hc, 8f, MASK, QueryTriggerInteraction.Ignore)) continue;
        ini.y = hc.point.y + 0.03f;
        if (Physics.CheckCapsule(ini + Vector3.up * 0.34f, ini + Vector3.up * 1.5f, 0.3f, MASK, QueryTriggerInteraction.Ignore)) continue;
        if (Coberto(ini)) continue;
        nP++;
        go.transform.position = ini; Physics.SyncTransforms();
        int enc = 0; float maxD = ext + 4.0f;
        for (int s = 0; s < 400; s++) {
          var antes = go.transform.position; cc.Move(-d * passo + Vector3.down * 0.35f);
          var mv = go.transform.position - antes; mv.y = 0;
          if (mv.magnitude < 0.03f) { if (++enc >= 6) break; } else enc = 0;
          if (Vector3.Dot(go.transform.position - ini, -d) > maxD) break;
        }
        var bate = go.transform.position; float melhor = 0f; var lado = Vector3.Cross(Vector3.up, d);
        foreach (var e in new[] { d, lado, -lado, (d + lado).normalized, (d - lado).normalized }) {
          go.transform.position = bate; Physics.SyncTransforms();
          for (int s = 0; s < 25; s++) cc.Move(e * 0.12f + Vector3.down * 0.35f);
          var dd = go.transform.position - bate; dd.y = 0; melhor = Mathf.Max(melhor, dd.magnitude); if (melhor > 1.0f) break;
        }
        if (melhor < 0.25f) {
          nPres++;
          var viz = Physics.OverlapCapsule(bate + Vector3.up * 0.30f, bate + Vector3.up * 1.54f, 0.36f, MASK, QueryTriggerInteraction.Ignore).Where(c => c != cc).Select(c => c.name + ((c is MeshCollider m && m.convex) ? "(CVX)" : "")).Distinct().Take(6);
          sb.AppendLine($"PRESO {Caminho(u)} dir{k*15} v{passo/0.02f:F0} sai={melhor:F2} pos=({bate.x:F2};{bate.y:F2};{bate.z:F2}) viz={string.Join(",", viz)}");
        }
      }
    }
    Object.DestroyImmediate(go);
    var cab = $"unidades={nU} sondas={nP} PRESOS={nPres}";
    System.IO.File.WriteAllText(PASTA + "v3/v3_varredura_" + modo + ".txt", cab + "\n" + sb.ToString());
    return cab + " " + sb.ToString().Replace("\n", " | ");
  }
  static bool Coberto(Vector3 p) { bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true; bool r = Physics.Raycast(p + Vector3.up * 1.0f, Vector3.up, 40f, MASK, QueryTriggerInteraction.Ignore); Physics.queriesHitBackfaces = hb; return r; }
}
