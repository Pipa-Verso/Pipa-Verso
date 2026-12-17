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
var raiz = UnityEngine.GameObject.Find("ChaoIrregular");
var orig = new System.Collections.Generic.List<UnityEngine.MeshRenderer>();
foreach (UnityEngine.Transform t in UnityEngine.GameObject.Find("ReeloCity").transform) { var r = t.GetComponent<UnityEngine.MeshRenderer>(); if (r != null && !r.enabled) orig.Add(r); }
raiz.SetActive(false); foreach (var r in orig) r.enabled = true;
Foto("antes_grama", new UnityEngine.Vector3(0, 1.5f, 95), new UnityEngine.Vector3(0, 0, 105));
Foto("antes_patamar", new UnityEngine.Vector3(-20, 7.4f, -20), new UnityEngine.Vector3(-26, 6, -28));
raiz.SetActive(true); foreach (var r in orig) r.enabled = false;
return "ok " + orig.Count;
