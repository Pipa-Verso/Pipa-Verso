// [09/12/2026] rede 0812: importa obstaculos_pipa.bytes e mede o pé de cada poste contra o chão (raio para baixo a partir de 3 m acima do pé,
// ignorando o próprio poste) e se algum fio passa dentro de colisor de construção (CheckCapsule ao longo do fio, sem chão/postes).
using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script {
  public static string Run() {
    AssetDatabase.ImportAsset("Assets/PipaVerse/Resources/obstaculos_pipa.bytes");
    var rede = GameObject.Find("ReeloCityBairros/RedeEletrica"); var gp = rede.transform.Find("RE_Postes"); var gf = rede.transform.Find("RE_Fiacao");
    Physics.SyncTransforms();
    var sb = new StringBuilder(); int semChao = 0, enterrado = 0, flutua = 0; float maxGap = 0;
    foreach (Transform p in gp) {
      var o = p.position + Vector3.up * 3f;
      var hits = Physics.RaycastAll(o, Vector3.down, 20f).Where(h => h.collider.transform != p && !h.collider.name.StartsWith("RE0812")).OrderBy(h => h.distance).ToArray();
      if (hits.Length == 0) { semChao++; sb.Append($"\n sem chão {p.name} {p.position}"); continue; }
      float gap = p.position.y - hits[0].point.y;  // >0 pé acima do chão
      if (gap > 0.05f) { flutua++; sb.Append($"\n FLUTUA {p.name} {p.position} {gap:0.00} sobre {hits[0].collider.name}"); }
      if (gap < -0.25f) { enterrado++; sb.Append($"\n ENTERRADO {p.name} {gap:0.00} em {hits[0].collider.name}"); }
      maxGap = Mathf.Max(maxGap, Mathf.Abs(gap));
    }
    int fiosDentro = 0;
    foreach (Transform f in gf) {
      var m = f.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices; int L = 6;
      for (int k = L * 2; k + L * 2 < v.Length; k += L * 2) {   // anel a cada ~2 m, sem as pontas (no poste)
        var c = f.TransformPoint((v[k] + v[k + 3]) * 0.5f);
        var cs = Physics.OverlapSphere(c, 0.05f).Where(x => !x.name.StartsWith("RE0812") && !x.isTrigger).ToArray();
        if (cs.Length > 0) { fiosDentro++; sb.Append($"\n FIO {f.name} em {c} toca {cs[0].name}"); break; }
      }
    }
    return $"postes {gp.childCount}: sem chão {semChao}, flutuando>5cm {flutua}, enterrado>25cm {enterrado}, maior |vão| {maxGap:0.00} m; fios {gf.childCount}: dentro de colisor {fiosDentro}{sb}";
  }
}
