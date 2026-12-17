// [09/12/2026] confere cada fio da rede 0812 contra TODAS as colisões da cena (sem a própria rede): raio nos dois sentidos entre pontos
// seguidos do fio (~1 m) + esfera de 3 cm; e o pé/corpo de cada poste (cápsula) e a superfície debaixo dele.
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  static bool Rede(Collider c) => c.name.StartsWith("RE0812") || c.isTrigger;
  public static string Run() {
    Physics.SyncTransforms();
    var rede = GameObject.Find("ReeloCityBairros/RedeEletrica"); var gf = rede.transform.Find("RE_Fiacao"); var gp = rede.transform.Find("RE_Postes");
    var sb = new StringBuilder(); int ruins = 0; var porObj = new Dictionary<string,int>();
    foreach (Transform f in gf) {
      var v = f.GetComponent<MeshFilter>().sharedMesh.vertices; var pts = new List<Vector3>();
      for (int k = 0; k + 3 < v.Length; k += 6) pts.Add(f.TransformPoint((v[k] + v[k + 3]) * 0.5f));
      string bate = null;
      for (int k = 1; k + 2 < pts.Count && bate == null; k++) {   // sem o primeiro e o último trecho (no poste)
        var a = pts[k]; var b = pts[k + 1]; var d = b - a; float L = d.magnitude;
        var h1 = Physics.RaycastAll(a, d / L, L).Where(h => !Rede(h.collider)).ToArray(); var h2 = Physics.RaycastAll(b, -d / L, L).Where(h => !Rede(h.collider)).ToArray();
        var cs = Physics.OverlapSphere(a, 0.03f).Where(c => !Rede(c)).ToArray();
        var c0 = h1.Length > 0 ? h1[0].collider : h2.Length > 0 ? h2[0].collider : cs.Length > 0 ? cs[0] : null;
        if (c0 != null) bate = $"{c0.name} em {a}";
      }
      if (bate != null) { ruins++; sb.Append($"\n {f.name}: {bate}"); }
    }
    int pr = 0;
    foreach (Transform p in gp) {
      float alto = p.GetComponent<MeshFilter>().sharedMesh.bounds.max.y;
      var cs = Physics.OverlapCapsule(p.position + Vector3.up * 0.45f, p.position + Vector3.up * alto, 0.15f).Where(c => !Rede(c)).ToArray();
      float sup = float.NegativeInfinity; foreach (var h in Physics.RaycastAll(p.position + Vector3.up * 60f, Vector3.down, 80f).Where(h => !Rede(h.collider)).OrderBy(h => h.distance)) { sup = h.point.y; break; }
      if (cs.Length > 0 || sup - p.position.y > 0.3f || p.position.y - sup > 0.25f) { pr++; sb.Append($"\n {p.name}: toca {(cs.Length > 0 ? cs[0].name : "-")} sup-pé {sup - p.position.y:0.00}"); }
    }
    return $"fios {gf.childCount}: batendo em algo {ruins}; postes {gp.childCount}: com problema {pr}{sb}";
  }
}
