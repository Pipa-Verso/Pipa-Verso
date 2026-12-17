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
var plano = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText("C:/Users/BREDA/Documents/Pipa Verse/tools/escadas_laje_plano.json"));
foreach (Newtonsoft.Json.Linq.JObject e in plano["escadas"]) {
  int id = (int)e["id"]; var go = UnityEngine.GameObject.Find("EscadasLaje/EscadaLaje_" + id); var b = go.transform.Find("alvenaria").GetComponent<UnityEngine.Renderer>().bounds;
  var s0 = (Newtonsoft.Json.Linq.JObject)e["segmentos"][0]; var f = new UnityEngine.Vector3((float)s0["fx"], 0, (float)s0["fz"]); var d = new UnityEngine.Vector3((float)s0["dx"], 0, (float)s0["dz"]);
  var alvo = b.center; string ok = "sem vista";
  foreach (var dist in new[]{ 7f, 5f, 3.5f }) foreach (var lado in new[]{ -0.6f, 0.6f, 0f, -1.2f, 1.2f }) {
    var pos = alvo + (f + d * lado).normalized * dist + UnityEngine.Vector3.up * 1.2f;
    if (UnityEngine.Physics.Linecast(pos, alvo, out var h) && !h.collider.transform.IsChildOf(go.transform) && (h.point - alvo).magnitude > 0.8f) continue;
    if (UnityEngine.Physics.CheckSphere(pos, 0.3f)) continue;
    Foto("escada_laje_" + id, pos, alvo, 800, 600, 60f); ok = "ok"; goto proxima; }
  proxima: sb.AppendLine(id + " " + ok);
}
return sb.ToString();
