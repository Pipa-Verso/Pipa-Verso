using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Reflection;
public static class Script { static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
 public static string Run(){
  var mi = typeof(HandleUtility).GetMethod("IntersectRayMesh", BindingFlags.Static | BindingFlags.NonPublic); var sb = new StringBuilder();
  foreach (var xz in new[]{ new Vector2(-10.7f, 57.9f), new Vector2(-11.5f, 57.9f), new Vector2(-1.3f, 57.9f), new Vector2(-10.7f, 58.1f) }) {
    var ray = new Ray(new Vector3(xz.x, 2f, xz.y), Vector3.down); sb.Append($"({xz.x},{xz.y}): ");
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) { var r = mf.GetComponent<Renderer>(); if (!r || !r.enabled || !mf.sharedMesh || !r.bounds.IntersectRay(ray)) continue;
      var a = new object[]{ ray, mf.sharedMesh, mf.transform.localToWorldMatrix, null }; if ((bool)mi.Invoke(null, a)) { var h = (RaycastHit)a[3]; sb.Append($"[{P(mf.transform)} y={h.point.y:F3} act={mf.gameObject.activeInHierarchy}] "); } }
    sb.AppendLine(); }
  return sb.ToString(); } }
