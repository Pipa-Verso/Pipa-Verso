using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  Physics.SyncTransforms(); var sb = new StringBuilder();
  foreach (var mc in Resources.FindObjectsOfTypeAll<MeshCollider>().Where(m => m.gameObject.scene.IsValid() && m.name.StartsWith("SM_Facade_"))) sb.AppendLine($"{mc.name} convex={mc.convex} ativo={mc.gameObject.activeInHierarchy} malha={(mc.sharedMesh?mc.sharedMesh.name:"-")}");
  foreach (var (n, x) in new[] { ("pipas", 26f), ("roupas", 15f), ("barbearia", 39.775f) })
    foreach (var y in new[] { 0.3f, 0.75f, 1.2f, 1.8f }) {
      var hs = Physics.RaycastAll(new Vector3(x, y, 57f), Vector3.back, 3.5f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
      sb.AppendLine($"{n} y{y}: " + string.Join(", ", hs.Select(h => $"{h.collider.name}@{h.point.z:F3}")));
    }
  // malha da fachada: triângulos que cruzam o vão (x ±0,25 do meio, y 0,2..1,9, z 54,9..55,3)
  foreach (var mf in Resources.FindObjectsOfTypeAll<MeshFilter>().Where(m => m.gameObject.scene.IsValid() && m.name.StartsWith("SM_Facade_") && m.sharedMesh && m.sharedMesh.name.EndsWith("_sem_folhas"))) {
    float xm = mf.name.Contains("Pipas") ? 26f : mf.name.Contains("Wear") ? 15f : 39.775f;
    var v = mf.sharedMesh.vertices; var t = mf.sharedMesh.triangles; var tr = mf.transform; int n = 0; var mn = Vector3.positiveInfinity; var mx = Vector3.negativeInfinity;
    for (int i = 0; i < t.Length; i += 3) { var a = tr.TransformPoint(v[t[i]]); var b = tr.TransformPoint(v[t[i+1]]); var c = tr.TransformPoint(v[t[i+2]]); var cen = (a + b + c) / 3f;
      if (Mathf.Abs(cen.x - xm) < 0.3f && cen.y > 0.2f && cen.y < 1.9f && cen.z > 54.9f && cen.z < 55.3f) { n++; mn = Vector3.Min(mn, Vector3.Min(a, Vector3.Min(b, c))); mx = Vector3.Max(mx, Vector3.Max(a, Vector3.Max(b, c))); } }
    sb.AppendLine($"{mf.name}: {n} tri no vão, caixa {mn:F3}..{mx:F3}");
  }
  return sb.ToString(); } }
