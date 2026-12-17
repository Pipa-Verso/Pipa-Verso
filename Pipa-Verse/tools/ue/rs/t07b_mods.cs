using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic; using System.Text.RegularExpressions;
public static class Script {
  public static string Run() { var sb = new StringBuilder(); var cn = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas");
    var todas = cn.Find("Quadras").Cast<Transform>().Concat(cn.Find("Praca").Cast<Transform>()).Concat(cn.Find("LajeNova_Favela").Cast<Transform>()).ToList();
    string Var(Transform t) => Regex.Replace(t.name, @"^CasaNova_[A-Za-z]+_\d+_", "");
    foreach (var g in todas.GroupBy(Var).OrderBy(g=>g.Key)) { var t = g.First();
      var lod = t.GetComponent<LODGroup>(); var rs0 = lod ? lod.GetLODs()[0].renderers.Where(r => r).ToList() : t.GetComponentsInChildren<Renderer>().ToList();
      var mn = Vector3.positiveInfinity; var mx = Vector3.negativeInfinity; long tri=0;
      foreach (var r in rs0) { var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh) continue; var b = f.sharedMesh.bounds; for (int s=0;s<f.sharedMesh.subMeshCount;s++) tri+=f.sharedMesh.GetIndexCount(s)/3;
        for (int i = 0; i < 8; i++) { var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z); var w_ = t.InverseTransformPoint(f.transform.TransformPoint(c)); mn = Vector3.Min(mn, w_); mx = Vector3.Max(mx, w_); } }
      sb.AppendLine($"{g.Key} n={g.Count()} grupo={t.parent.name} min={mn} max={mx} tris={tri} rend={rs0.Count} lod={(lod? string.Join("/", lod.GetLODs().Select(l=>l.screenRelativeTransitionHeight.ToString("F3"))):"-")} cols={t.GetComponentsInChildren<Collider>().Length} static={t.gameObject.isStatic} rotY={t.eulerAngles.y:F0} scale={t.localScale.x:F2}");
    }
    // vizinhança na Praça: distância entre centros vizinhos
    var pr = cn.Find("Praca").Cast<Transform>().Where(t=>t.name.Contains("Praca_Casa1")).ToList();
    foreach (var t in pr.Take(8)) { var o = pr.Where(u=>u!=t).OrderBy(u=>(u.position-t.position).sqrMagnitude).First(); sb.AppendLine($"viz {t.name} pos={t.position} rot={t.eulerAngles.y:F0} -> {(o.position-t.position).magnitude:F2}"); }
    return sb.ToString(); } }
