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
sb.AppendLine(Foto("chao_rua_a", new UnityEngine.Vector3(8, 1.2f, 62), new UnityEngine.Vector3(-6, 0, 66)));
sb.AppendLine(Foto("chao_rua_b", new UnityEngine.Vector3(-20, 0.7f, 58.2f), new UnityEngine.Vector3(-30, 0.0f, 57.5f)));
sb.AppendLine(Foto("chao_grama_a", new UnityEngine.Vector3(0, 1.5f, 95), new UnityEngine.Vector3(0, 0, 105)));
sb.AppendLine(Foto("chao_carro", new UnityEngine.Vector3(-34, 1.0f, 63), new UnityEngine.Vector3(-38, 0.3f, 59.7f)));
sb.AppendLine(Foto("chao_patamar", new UnityEngine.Vector3(-20, 7.4f, -20), new UnityEngine.Vector3(-26, 6, -28)));
return sb.ToString();
