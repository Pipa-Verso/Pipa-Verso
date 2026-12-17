using UnityEngine;
public static class Script {
public static string Foto(string nome, UnityEngine.Vector3 pos, UnityEngine.Vector3 alvo, int w = 1280, int h = 800, float fov = 55f)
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

public static string Run() {
var sb = new System.Text.StringBuilder();
foreach (UnityEngine.Transform t in UnityEngine.GameObject.Find("EscadasLaje").transform) {
  var b = t.Find("alvenaria").GetComponent<UnityEngine.Renderer>().bounds; var alvo = b.center; int k = 0;
  foreach (var ang in new[]{ 0f, 60f, 120f, 180f, 240f, 300f }) {
    var dir = UnityEngine.Quaternion.Euler(0, ang, 0) * UnityEngine.Vector3.forward;
    var pos = alvo + dir * (b.extents.magnitude + 3.5f); pos.y = b.min.y + 0.8f;
    if (UnityEngine.Physics.CheckSphere(pos, 0.25f)) continue;
    if (UnityEngine.Physics.Linecast(pos, alvo, out var h) && !h.collider.transform.IsChildOf(t) && (h.point - alvo).magnitude > 1.2f) continue;
    Foto("v_" + t.name + "_" + k, pos, new UnityEngine.Vector3(alvo.x, b.min.y + 1.2f, alvo.z), 640, 480, 65f); k++; if (k >= 2) break;
  }
  sb.Append(t.name + ":" + k + " ");
}
return sb.ToString();

}
}
