// T9: só lê — o que está no pixel (371,317) do print t9_ed_final_ponta (câmera P(-12,6;1;60,2) → A(-10,7;0,12;58,1), fov 60, 1600x900)
using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script {
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  public static string Run(){
    var sb = new StringBuilder(); var go = new GameObject("t9_tmp") { hideFlags = HideFlags.HideAndDontSave }; var cam = go.AddComponent<Camera>(); cam.enabled = false;
    try {
      cam.fieldOfView = 60; cam.aspect = 1600f / 900f; cam.pixelRect = new Rect(0, 0, 1600, 900);
      var pos = new Vector3(-12.6f, 1.0f, 60.2f); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(new Vector3(-10.7f, 0.12f, 58.1f) - pos));
      foreach (var px in new[]{ new Vector2(371, 317), new Vector2(360, 318), new Vector2(380, 316) }) {
        var ray = cam.ViewportPointToRay(new Vector3(px.x / 1600f, 1f - px.y / 900f, 0));
        var hits = Physics.RaycastAll(ray, 50).OrderBy(h => h.distance).Take(3).Select(h => $"{h.collider.name}@{h.distance:F2} {h.point.ToString("F2")}");
        sb.AppendLine($"px {px}: colisores: {string.Join(" | ", hits)}");
        var rs = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.bounds.IntersectRay(ray, out var d) && d < 40).Select(r => { r.bounds.IntersectRay(ray, out var d); return (r, d); }).OrderBy(x => x.d).Take(8);
        foreach (var (r, d) in rs) sb.AppendLine($"   renderer {P(r.transform)} d={d:F2} b={r.bounds.min.ToString("F2")}..{r.bounds.max.ToString("F2")} mats={string.Join(",", r.sharedMaterials.Select(q => q ? q.name : "null"))}");
      }
    } finally { Object.DestroyImmediate(go); }
    var pt = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras"); var m = pt.GetComponent<MeshFilter>().sharedMesh; var mat = pt.GetComponent<MeshRenderer>().sharedMaterial;
    sb.AppendLine($"pedras: tangentes={m.tangents.Length} v={m.vertexCount} mat={mat.name} shader={mat.shader.name} normalmap={mat.GetTexture("_BumpMap")} base={mat.GetTexture("_BaseMap")}");
    var tg = m.tangents; var nn = m.normals; int ruins = 0; for (int i = 0; i < tg.Length; i++) { var t3 = new Vector3(tg[i].x, tg[i].y, tg[i].z); if (t3.sqrMagnitude < 0.5f || Mathf.Abs(Vector3.Dot(t3, nn[i])) > 0.1f) ruins++; } sb.AppendLine("tangentes ruins " + ruins);
    return sb.ToString();
  }
}
