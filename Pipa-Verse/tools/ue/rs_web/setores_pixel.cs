// agente C2 04/11: qual renderizador está em cada pixel da foto alto_sobre_vila (raio contra a MALHA, mais perto) e o material dele.
using System.Collections.Generic; using System.Linq; using System.Text; using UnityEditor; using UnityEngine; using PipaVerse.Mundo;
public static class Script {
  static readonly (string n, int x, int y)[] Pontos = { ("telhado_praca", 1080, 555), ("piso_praca", 1130, 530), ("cerca_praca", 1170, 575), ("parede_laranja", 50, 620), ("parede_laranja2", 60, 600), ("poste_praca", 1100, 520) };
  public static string Run() {
    var sb = new StringBuilder();
    var go = new GameObject("_camPx") { hideFlags = HideFlags.DontSave }; var cam = go.AddComponent<Camera>(); cam.fieldOfView = 60; cam.enabled = false;
    var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt;
    go.transform.position = new Vector3(60, 70, -120); go.transform.LookAt(new Vector3(371, 0, 371.5f));
    var rends = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r => r.GetComponent<SetorCidade>() == null).ToArray();
    var celDe = new Dictionary<Renderer, string>();
    foreach (var c in Object.FindObjectsByType<SetorCidade>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) foreach (var r in c.detalhe) if (r != null) celDe[r] = c.name;
    var vb = new List<Vector3>(); var ib = new List<int>();
    foreach (var (n, x, y) in Pontos) {
      var ray = cam.ScreenPointToRay(new Vector3(x, 720 - y, 0));
      var achados = new List<(float d, MeshRenderer r, int sub)>();
      foreach (var r in rends) {
        if (!r.bounds.IntersectRay(ray, out float db) || db > 1500) continue;
        var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
        var g = r.GetComponentInParent<LODGroup>(); if (g != null) { var l = g.GetLODs(); if (!l[0].renderers.Contains(r)) continue; }   // só o LOD0
        var m = mf.sharedMesh; m.GetVertices(vb); var mt = r.transform.localToWorldMatrix;
        for (int s = 0; s < m.subMeshCount; s++) { ib.Clear(); m.GetTriangles(ib, s);
          for (int k = 0; k + 2 < ib.Count; k += 3) {
            Vector3 a = mt.MultiplyPoint3x4(vb[ib[k]]), b = mt.MultiplyPoint3x4(vb[ib[k + 1]]), c = mt.MultiplyPoint3x4(vb[ib[k + 2]]);
            if (Tri(ray, a, b, c, out float t)) achados.Add((t, r, s)); } }
      }
      foreach (var (d, r, s) in achados.OrderBy(a => a.d).Take(2)) {
        var mats = r.sharedMaterials; var mat = mats.Length == 0 ? null : mats[Mathf.Min(s, mats.Length - 1)];
        string props = "";
        if (mat != null) foreach (var p in new[] { "baseColorTexture", "_BaseMap", "_MainTex", "_MapaCor", "baseColorFactor", "_BaseColor", "_Color", "_Cor", "metallicFactor", "_Metallic" })
          if (mat.HasProperty(p)) { if (p.Contains("Tex") || p.Contains("Map") || p == "_MapaCor") { var tx = mat.GetTexture(p); props += $" {p}={(tx ? tx.name : "-")}"; } else if (p.Contains("etallic")) props += $" {p}={mat.GetFloat(p):F2}"; else props += $" {p}={mat.GetColor(p)}"; }
        var lg = r.GetComponentInParent<LODGroup>(); string pesado = "";
        if (lg != null) { var l = lg.GetLODs(); long t = 0; foreach (var lr in l[l.Length - 1].renderers) if (lr && lr.GetComponent<MeshFilter>()?.sharedMesh) t += lr.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3; pesado = $" LODGroup {lg.name} ({l.Length} níveis, último {t} tri)"; }
        sb.AppendLine($"{n} ({x},{y}): {d:F0} m {r.name} pai {r.transform.parent?.name} célula {(celDe.TryGetValue(r, out var cn) ? cn : "NENHUMA")} camada {r.gameObject.layer} tam {r.bounds.size.magnitude:F1}{pesado} | sub {s} mat {(mat ? mat.name : "null")} / {(mat ? mat.shader.name : "")}{props} | nor {(r.GetComponent<MeshFilter>().sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal))}");
      }
      if (achados.Count == 0) sb.AppendLine($"{n}: nada");
    }
    cam.targetTexture = null; Object.DestroyImmediate(go); rt.Release();
    return sb.ToString();
  }
  static bool Tri(Ray r, Vector3 a, Vector3 b, Vector3 c, out float t) {
    t = 0; var e1 = b - a; var e2 = c - a; var p = Vector3.Cross(r.direction, e2); float det = Vector3.Dot(e1, p);
    if (Mathf.Abs(det) < 1e-8f) return false; float inv = 1f / det; var s = r.origin - a; float u = Vector3.Dot(s, p) * inv; if (u < 0 || u > 1) return false;
    var q = Vector3.Cross(s, e1); float v = Vector3.Dot(r.direction, q) * inv; if (v < 0 || u + v > 1) return false; t = Vector3.Dot(e2, q) * inv; return t > 0;
  }
}
