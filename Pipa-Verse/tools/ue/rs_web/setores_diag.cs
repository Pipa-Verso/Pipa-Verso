// agente C 04/11: por que o muro/viaduto/casas somem da versão distante?
using System.Linq; using System.Text; using UnityEditor; using UnityEngine; using PipaVerse.Mundo;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder();
    var go = new GameObject("_camDiag") { hideFlags = HideFlags.DontSave }; var cam = go.AddComponent<Camera>(); cam.fieldOfView = 60; cam.enabled = false;
    cam.pixelRect = new Rect(0, 0, 1280, 720);
    float y = Physics.Raycast(new Vector3(4, 400, 62), Vector3.down, out var hc, 800) ? hc.point.y + 1.7f : 2f;
    go.transform.position = new Vector3(4, Mathf.Max(2f, y), 62); go.transform.LookAt(new Vector3(371, 25, 371.5f));
    var cel = Object.FindObjectsByType<SetorCidade>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    var deCel = new System.Collections.Generic.Dictionary<Renderer, SetorCidade>(); foreach (var c in cel) foreach (var r in c.detalhe) if (r != null) deCel[r] = c;
    foreach (var px in new[] { new Vector2(1100, 720 - 380), new Vector2(1180, 720 - 375), new Vector2(1000, 720 - 360) }) {
      var ray = new Ray(go.transform.position, (cam.ScreenToWorldPoint(new Vector3(px.x, px.y, 10)) - go.transform.position).normalized);
      // renderers cujo bounds o raio cruza, mais perto primeiro
      var hits = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r => r.bounds.IntersectRay(ray, out _) && r.GetComponent<SetorCidade>() == null)
        .Select(r => { r.bounds.IntersectRay(ray, out float d); return (r, d); }).OrderBy(x => x.d).Take(6).ToList();
      foreach (var (r, d) in hits) {
        deCel.TryGetValue(r, out var c); var g = r.GetComponentInParent<LODGroup>(true); string lod = "sem LOD";
        if (g != null) { var l = g.GetLODs(); lod = $"LODGroup {g.name} níveis {l.Length} último [{string.Join(",", l[l.Length - 1].renderers.Select(x => x == null ? "null" : x.name + (x.enabled ? "" : "(off)")))}] está em nível {System.Array.FindIndex(l, z => z.renderers.Contains(r))}"; }
        var mf = r.GetComponent<MeshFilter>(); long t = mf && mf.sharedMesh ? mf.sharedMesh.triangles.Length / 3 : 0;
        sb.AppendLine($"px{px}: {d:F0} m {r.name} tam {r.bounds.size.magnitude:F1} tri {t} estático {r.gameObject.isStatic} célula {(c ? c.name : "-")} {lod} mats [{string.Join(",", r.sharedMaterials.Select(m => m ? m.name + "/" + m.shader.name + "/q" + m.renderQueue : "null"))}]");
      }
    }
    Object.DestroyImmediate(go);
    return sb.ToString();
  }
}
