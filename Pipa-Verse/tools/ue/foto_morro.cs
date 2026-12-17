string Foto(string nome, UnityEngine.Vector3 pos, UnityEngine.Vector3 alvo, float fov)
{
    var go = new UnityEngine.GameObject("CamFoto"); var cam = go.AddComponent<UnityEngine.Camera>();
    cam.transform.position = pos; cam.transform.LookAt(alvo); cam.fieldOfView = fov; cam.nearClipPlane = 0.3f; cam.farClipPlane = 2000f;
    var rt = new UnityEngine.RenderTexture(1600, 900, 24); cam.targetTexture = rt; var prev = UnityEngine.RenderTexture.active;
    string p = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/morro/" + nome + ".png";
    cam.Render(); UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1600, 900, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
    System.IO.File.WriteAllBytes(p, tex.EncodeToPNG()); UnityEngine.RenderTexture.active = prev; cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(go);
    return p;
}
Foto("cima", new UnityEngine.Vector3(0, 420, -60), new UnityEngine.Vector3(0, 0, -59), 60f);
Foto("lado", new UnityEngine.Vector3(0, 30, 40), new UnityEngine.Vector3(0, 30, -200), 60f);
return "ok";
