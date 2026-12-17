using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  var ex = GameObject.Find("Hall_Exposicao"); if (ex == null) return "sem exposicao";
  var s = new System.Text.StringBuilder();
  foreach (var t in ex.GetComponentsInChildren<Transform>(true)) {
    if (!(t.name.StartsWith("Foto") || t.name.StartsWith("Reserv") || t.name.StartsWith("Placa"))) continue;
    var r = t.GetComponent<Renderer>();
    s.AppendLine(t.name + " act=" + t.gameObject.activeSelf + (r ? " mat=" + (r.sharedMaterial ? r.sharedMaterial.name + " sh=" + r.sharedMaterial.shader.name + " tex=" + (r.sharedMaterial.mainTexture ? AssetDatabase.GetAssetPath(r.sharedMaterial.mainTexture)+":"+r.sharedMaterial.mainTexture.name : "null") + " matpath=" + AssetDatabase.GetAssetPath(r.sharedMaterial) : "null") + " c=" + r.bounds.center.ToString("F2") + " ext=" + r.bounds.extents.ToString("F3") : ""));
  }
  return s.ToString();
}}
