// o12k (15/11/2026): FORA do Play, só lê a cena ReeloCity aberta. Lista as raízes LP_* (prédios low poly do O12G) com posição,
// giro, caixa do BoxCollider e caixa da malha LOD0 (no espaço da raiz) -> tools/agentes_2026-11-12/o12k/lp.json. Não grava a cena.
using UnityEngine; using System.Text; using System.Globalization;
public static class Script {
  static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
  static string V(Vector3 v) => "[" + F(v.x) + "," + F(v.y) + "," + F(v.z) + "]";
  public static string Run() {
    if (Application.isPlaying) return "ERRO: em Play";
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    var sb = new StringBuilder("[\n"); int n = 0; var resumo = new StringBuilder();
    foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var t = lg.transform; if (!t.name.StartsWith("LP_") || t.gameObject.scene != cena) continue;
      var lods = lg.GetLODs(); Bounds vis = default; bool tem = false;
      if (lods.Length > 0) foreach (var r in lods[0].renderers) {
        if (r == null) continue; var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
        var mb = mf.sharedMesh.bounds;
        for (int i = 0; i < 8; i++) {
          var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
          var l = t.InverseTransformPoint(r.transform.TransformPoint(c));
          if (!tem) { vis = new Bounds(l, Vector3.zero); tem = true; } else vis.Encapsulate(l);
        }
      }
      var bx = t.GetComponentInChildren<BoxCollider>(true); Bounds col = default; string colNome = "";
      if (bx != null) {
        colNome = bx.name; bool t2 = false;
        for (int i = 0; i < 8; i++) {
          var c = bx.center + Vector3.Scale(bx.size * 0.5f, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
          var l = t.InverseTransformPoint(bx.transform.TransformPoint(c));
          if (!t2) { col = new Bounds(l, Vector3.zero); t2 = true; } else col.Encapsulate(l);
        }
      }
      sb.Append(n++ == 0 ? "" : ",\n").Append("{\"nome\":\"").Append(t.name).Append("\",\"pai\":\"").Append(t.parent ? t.parent.name : "")
        .Append("\",\"p\":").Append(V(t.position)).Append(",\"yaw\":").Append(F(t.eulerAngles.y)).Append(",\"escala\":").Append(V(t.lossyScale))
        .Append(",\"vis_min\":").Append(V(vis.min)).Append(",\"vis_max\":").Append(V(vis.max))
        .Append(",\"col\":\"").Append(colNome).Append("\",\"col_min\":").Append(V(col.min)).Append(",\"col_max\":").Append(V(col.max)).Append("}");
      if (t.name.Contains("117_kelowna") || t.name.Contains("93_mega"))
        resumo.Append($" | {t.name} p={t.position} yaw={t.eulerAngles.y:F1} vis {vis.min}..{vis.max} col({colNome}) {col.min}..{col.max}");
    }
    sb.Append("\n]\n");
    var dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12k"; System.IO.Directory.CreateDirectory(dir);
    System.IO.File.WriteAllText(dir + "/lp.json", sb.ToString());
    return $"LP {n}{resumo} | cena suja={cena.isDirty}";
  }
}
