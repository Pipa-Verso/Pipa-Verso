using UnityEngine;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  foreach (Transform v in GameObject.Find("Vasos").transform) { if (!v.gameObject.activeInHierarchy || (v.position - new Vector3(-18.6f, 6.0f, -41.4f)).magnitude > 0.3f) continue;
    sb.AppendLine(v.name + " " + v.position.ToString("F2"));
    foreach (var mf in v.GetComponentsInChildren<MeshFilter>()) { var M = mf.transform.localToWorldMatrix; var vs = mf.sharedMesh.vertices; float pior = 0; string qual = "";
      for (int i = 0; i < vs.Length; i++) { var w = M.MultiplyPoint3x4(vs[i]);
        foreach (Transform t in GameObject.Find("Colisao").transform) { var b = t.GetComponent<BoxCollider>(); if (b == null || b.bounds.size.y >= 30 || !b.bounds.Contains(w)) continue;
          var l = b.transform.InverseTransformPoint(w) - b.center; var h = b.size * 0.5f; float d = Mathf.Min(h.x - Mathf.Abs(l.x), h.y - Mathf.Abs(l.y), h.z - Mathf.Abs(l.z));
          if (d > pior) { pior = d; qual = t.name + " l=" + l.ToString("F2") + " h=" + h.ToString("F2"); } } }
      sb.AppendLine("  " + mf.name + " pior=" + pior.ToString("F3") + " " + qual); } }
  return sb.ToString(); } }
