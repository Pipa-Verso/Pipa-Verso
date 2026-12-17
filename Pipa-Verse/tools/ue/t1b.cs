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
foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
  if (r.name.StartsWith("Escadas")) { sb.AppendLine(r.name + " ativo=" + r.activeSelf + " filhos=" + r.transform.childCount + " primeiro=" + r.transform.GetChild(0).name + " @" + r.transform.GetChild(0).GetComponent<UnityEngine.Renderer>()?.bounds.center); }
var ep = UnityEngine.GameObject.Find("EscadaPredio_000");
if (ep != null) { var b = ep.GetComponent<UnityEngine.Renderer>().bounds; sb.AppendLine("EP000 " + b.center + " " + b.size);
  sb.AppendLine(Foto("escada_predio_000_a", b.center + new UnityEngine.Vector3(6, 2, 6), b.center));
  sb.AppendLine(Foto("escada_predio_000_b", b.center + new UnityEngine.Vector3(-7, 1, -3), b.center)); }
return sb.ToString();
