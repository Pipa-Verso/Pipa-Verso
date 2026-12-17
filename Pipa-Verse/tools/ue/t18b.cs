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
var pos = new UnityEngine.Vector3(0, 1.5f, 95); var alvo = new UnityEngine.Vector3(0, 0, 105);
var ch = UnityEngine.GameObject.Find("ChaoIrregular/grama_obj2_85fddd/grama_obj2_85fddd_200_600").GetComponent<UnityEngine.MeshRenderer>();
var pan = UnityEngine.GameObject.Find("ReeloCity/Panorama");
ch.receiveShadows = false; Foto("Z_semsombra", pos, alvo, 640, 400); ch.receiveShadows = true;
pan.SetActive(false); Foto("Z_sempanorama", pos, alvo, 640, 400); pan.SetActive(true);
var sol = UnityEngine.GameObject.Find("Sol").GetComponent<UnityEngine.Light>(); var sh = sol.shadows; sol.shadows = UnityEngine.LightShadows.None; Foto("Z_solsemsombra", pos, alvo, 640, 400); sol.shadows = sh;
return "ok " + sol.transform.forward;
