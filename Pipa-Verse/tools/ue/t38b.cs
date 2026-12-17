static string Foto(string nome, UnityEngine.Vector3 pos, UnityEngine.Vector3 alvo, int w = 1280, int h = 800, float fov = 55f)
{
    var go = new UnityEngine.GameObject("CamFoto"); var cam = go.AddComponent<UnityEngine.Camera>();
    cam.transform.position = pos; cam.transform.LookAt(alvo); cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.farClipPlane = 400f;
    var ad = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); ad.renderPostProcessing = true;
    var rt = new UnityEngine.RenderTexture(w, h, 24); cam.targetTexture = rt; var prev = UnityEngine.RenderTexture.active;
    string caminho = "C:/Users/BREDA/Documents/Pipa Verse/production/qa/" + nome + ".png";
    try { cam.Render(); UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(w, h, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, w, h), 0, 0); tex.Apply(); System.IO.File.WriteAllBytes(caminho, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex); }
    finally { UnityEngine.RenderTexture.active = prev; cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(go); }
    return caminho;
}
var sb = new System.Text.StringBuilder();
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) {
  var p = UnityEditor.AnimationUtility.CalculateTransformPath(r.transform, null);
  if (p.ToLower().Contains("escada") && !p.StartsWith("EscadasLaje") && !p.Contains("Corrimao_") ) sb.AppendLine(p + " ativo=" + (r.enabled && r.gameObject.activeInHierarchy) + " " + r.bounds.center.ToString("F1") + " " + r.bounds.size.ToString("F1"));
}
var e = UnityEngine.GameObject.Find("EscadasBlender/Escada_1461"); var b = e.GetComponent<UnityEngine.Renderer>().bounds;
Foto("escada1461_lado", b.center + new UnityEngine.Vector3(6, 1, 0), b.center);
Foto("escada1461_frente", b.center + new UnityEngine.Vector3(0, 2, 7), b.center);
return sb.ToString();
