// t24 (12/11): SÓ LEITURA. Prédios do Centro vindos do Sketchfab (instâncias de .glb de PrediosCentro): base, chão da cidade em volta
// (raio para baixo ignorando o próprio prédio) e peças candidatas a "chão do modelo" (placa/rua/calçada/embasamento).
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  static string P(Transform t){ var s=t.name; while(t.parent!=null){t=t.parent;s=t.name+"/"+s;} return s; }
  public static string Run() {
    var sb = new StringBuilder(); var I = System.Globalization.CultureInfo.InvariantCulture;
    var cen = GameObject.Find("ReeloCityBairros")?.transform.Find("Bairro_Centro"); if (!cen) return "sem Bairro_Centro (cena: " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path + ")";
    var raizes = new List<GameObject>();
    foreach (var r in cen.GetComponentsInChildren<MeshRenderer>(true)) {
      var raiz = PrefabUtility.GetOutermostPrefabInstanceRoot(r.gameObject); if (raiz == null || raizes.Contains(raiz)) continue;
      var src = AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(raiz));
      if (src.Contains("/PrediosCentro/") && !src.Contains("/Reais/")) raizes.Add(raiz); }
    sb.AppendLine("raizes=" + raizes.Count);
    foreach (var raiz in raizes) {
      var src = AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(raiz));
      var rs = raiz.GetComponentsInChildren<MeshRenderer>(true).Where(r => !r.transform.GetComponentsInParent<Transform>(true).Any(p => p.name == "LOD1") && !r.name.StartsWith("Z_Rodape") && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh).ToArray();
      if (rs.Length == 0) continue;
      var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      float fp = b.size.x * b.size.z;
      // chão da cidade: anel 1,5 m fora + centro
      var amostras = new List<float>(); var mats = new List<string>();
      var pts = new List<Vector2>(); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; pts.Add(new Vector2(b.center.x + Mathf.Cos(a) * (b.extents.x + 1.5f), b.center.z + Mathf.Sin(a) * (b.extents.z + 1.5f))); }
      foreach (var p in pts) {
        var hits = Physics.RaycastAll(new Vector3(p.x, b.min.y + 30, p.y), Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
        foreach (var h in hits) { if (h.collider.transform.IsChildOf(raiz.transform)) continue; amostras.Add(h.point.y); mats.Add(h.collider.name); break; } }
      amostras.Sort();
      sb.AppendLine($"== {raiz.name} [{System.IO.Path.GetFileName(src)}] caminho={P(raiz.transform)} pos={raiz.transform.position.ToString("F2")} rotY={raiz.transform.eulerAngles.y:F0} esc={raiz.transform.lossyScale.x:F3} base={b.min.y:F3} topo={b.max.y:F1} lote={b.size.x:F1}x{b.size.z:F1} n={rs.Length} lod={(raiz.GetComponent<LODGroup>()?1:0)}");
      sb.AppendLine($"   chão em volta (anel 1,5 m, {amostras.Count}/16 acertos): min={(amostras.Count>0?amostras[0]:float.NaN):F3} med={(amostras.Count>0?amostras[amostras.Count/2]:float.NaN):F3} max={(amostras.Count>0?amostras[amostras.Count-1]:float.NaN):F3} col={string.Join(",", mats.Distinct().Take(5))}");
      foreach (var r in rs) {
        var rb = r.bounds; var mf = r.GetComponent<MeshFilter>(); int tri = mf.sharedMesh.triangles.Length / 3;
        bool chata = rb.size.y < 1.3f && rb.max.y < b.min.y + 1.3f && rb.size.x * rb.size.z >= 0.10f * fp;
        bool embas = tri <= 24 && rb.size.x * rb.size.z >= 0.8f * fp && rb.max.y < b.min.y + 4f;
        if (chata || embas) sb.AppendLine($"   CAND {(embas?"EMBAS":"CHATA")} {r.name} y={rb.min.y:F2}..{rb.max.y:F2} {rb.size.x:F1}x{rb.size.z:F1} tri={tri} mat={string.Join(",", r.sharedMaterials.Select(m=>m?m.name:"-"))}");
      }
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t24_chao_predio/scan_unity.txt", sb.ToString());
    return "ok raizes=" + raizes.Count;
  }
}
