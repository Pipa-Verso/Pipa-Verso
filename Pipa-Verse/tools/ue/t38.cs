var sb = new System.Text.StringBuilder();
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) {
  var p = UnityEditor.AnimationUtility.CalculateTransformPath(r.transform, null);
  if (p.ToLower().Contains("escada") && !p.StartsWith("EscadasLaje") && !p.Contains("Corrimao_") ) sb.AppendLine(p + " ativo=" + (r.enabled && r.gameObject.activeInHierarchy) + " " + r.bounds.center.ToString("F1") + " " + r.bounds.size.ToString("F1"));
}
var e = UnityEngine.GameObject.Find("EscadasBlender/Escada_1461"); var b = e.GetComponent<UnityEngine.Renderer>().bounds;
Foto("escada1461_lado", b.center + new UnityEngine.Vector3(6, 1, 0), b.center);
Foto("escada1461_frente", b.center + new UnityEngine.Vector3(0, 2, 7), b.center);
return sb.ToString();
