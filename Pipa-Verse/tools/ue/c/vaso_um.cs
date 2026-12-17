using UnityEngine; using PipaVerse; using System.Text;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder();
    foreach (var alvo in new[] { new Vector3(-0.4f, 6.0f, -32.1f), new Vector3(70.2f, 3.0f, 30.4f), new Vector3(-47.5f, 6.0f, -20.6f) }) {
      Transform v = null; float md = 9f;
      foreach (Transform t in GameObject.Find("Vasos").transform) { if (!t.gameObject.activeInHierarchy) continue; float d = Vector3.Distance(t.position, alvo); if (d < md) { md = d; v = t; } }
      sb.AppendLine($"== {v.name} pos={v.position:F2} esc={v.lossyScale.x:F2} ativo={v.gameObject.activeInHierarchy}");
      var planta = v.GetComponentInChildren<MeshFilter>(); foreach (var mf in v.GetComponentsInChildren<MeshFilter>()) if (mf.name == "planta") planta = mf;
      var M = planta.transform.localToWorldMatrix; var vs = planta.sharedMesh.vertices; var b = planta.GetComponent<Renderer>().bounds;
      sb.AppendLine($"planta bounds min={b.min:F2} max={b.max:F2}");
      int n = 0;
      for (int i = 0; i < vs.Length && n < 6; i += 2) {
        var w = M.MultiplyPoint3x4(vs[i]); var o = new Vector3(v.position.x, w.y, v.position.z);
        if (Physics.Linecast(o, w, out var h, Tri.MascaraCamera, QueryTriggerInteraction.Ignore)) {
          if (h.collider.transform.root.name == "Vasos") continue;
          if (h.normal.y > 0.7f && h.point.y < v.position.y + 0.12f) continue;
          if (h.collider.transform.root.name == "ChaoIrregular" || h.collider.name == "Cuboid_0") continue;
          float d = Vector3.Distance(h.point, w); if (d < 0.05f) continue;
          sb.AppendLine($"  v={w:F2} hit={h.collider.name} pai={h.collider.transform.parent?.name} camada={h.collider.gameObject.layer} ponto={h.point:F2} n={h.normal:F2} prof={d*100:F0}cm"); n++;
        }
      }
    }
    return sb.ToString();
  }
}
