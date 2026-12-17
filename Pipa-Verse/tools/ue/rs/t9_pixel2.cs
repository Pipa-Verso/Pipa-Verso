// T9: só lê — malha exata (IntersectRayMesh) nos pixels pretos do print t9_ed_v4_ponta (câmera P(-12,6;1;60,2) → A(-10,7;0,12;58,1), fov 60, 1600x900)
using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Reflection;
public static class Script {
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  public static string Run(){
    var sb = new StringBuilder(); var mi = typeof(HandleUtility).GetMethod("IntersectRayMesh", BindingFlags.Static | BindingFlags.NonPublic);
    var go = new GameObject("t9_tmp") { hideFlags = HideFlags.HideAndDontSave }; var cam = go.AddComponent<Camera>(); cam.enabled = false;
    try {
      cam.fieldOfView = 60; cam.aspect = 1600f / 900f;
      var pos = new Vector3(-12.6f, 1.0f, 60.2f); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(new Vector3(-10.7f, 0.12f, 58.1f) - pos));
      foreach (var px in new[]{ new Vector2(880, 440), new Vector2(885, 437), new Vector2(1165, 500), new Vector2(1170, 510), new Vector2(1000, 470) }) {
        var ray = cam.ViewportPointToRay(new Vector3(px.x / 1600f, 1f - px.y / 900f, 0)); sb.AppendLine($"px {px}:");
        var lst = new System.Collections.Generic.List<(float d, string s)>();
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) { var r = mf.GetComponent<Renderer>(); if (!r || !r.enabled || !mf.sharedMesh || !r.bounds.IntersectRay(ray)) continue;
          var args = new object[]{ ray, mf.sharedMesh, mf.transform.localToWorldMatrix, null }; if ((bool)mi.Invoke(null, args)) { var h = (RaycastHit)args[3]; lst.Add((h.distance, $"{P(mf.transform)} tri {h.triangleIndex} p={h.point.ToString("F3")} n={h.normal.ToString("F2")} mats={string.Join(",", r.sharedMaterials.Select(q => q ? q.name : "null"))}")); } }
        foreach (var x in lst.OrderBy(q => q.d).Take(4)) sb.AppendLine($"   d={x.d:F3} {x.s}");
      }
    } finally { Object.DestroyImmediate(go); }
    return sb.ToString();
  }
}
