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
foreach (var n in new[]{"Escada_1461","Escada_1467","Escada_1480","Escada_1543"}) {
  var g = UnityEngine.GameObject.Find(n); if (g == null) { sb.AppendLine(n+" null"); continue; }
  var b = g.GetComponent<UnityEngine.Renderer>().bounds; sb.AppendLine(n + " " + b.center + " " + b.size);
  var d = new UnityEngine.Vector3(b.size.x + 3f, 2.2f, b.size.z + 3f);
  sb.AppendLine(Foto(n + "_a", b.center + d, b.center));
  sb.AppendLine(Foto(n + "_b", b.center + new UnityEngine.Vector3(-d.x, 1.2f, d.z * 0.3f), b.center));
}
return sb.ToString();
