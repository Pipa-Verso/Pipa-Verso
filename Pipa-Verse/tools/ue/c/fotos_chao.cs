using System.IO;
using UnityEngine;

// Modo de edição: fotos do campinho e da grama do mundo depois da regeneração do relevo.
public static class Script
{
    public static string Run()
    {
        var dir = Path.GetFullPath("../production/qa/evidence/cena-2026-09-30");
        Foto(Path.Combine(dir, "campo2_cima.png"), new Vector3(37f, 40f, 8.1f), new Vector3(37f, 3.3f, 8f));
        Foto(Path.Combine(dir, "campo2_faixa.png"), new Vector3(35f, 3.7f, 2f), new Vector3(37f, 3.0f, 6f));
        Foto(Path.Combine(dir, "campo2_mancha.png"), new Vector3(30f, 3.9f, 4f), new Vector3(33f, 3.0f, 6f));
        Foto(Path.Combine(dir, "grama2_rasante.png"), new Vector3(-100f, 1.2f, 40f), new Vector3(-120f, 0.3f, 60f));
        Foto(Path.Combine(dir, "grama2_morro.png"), new Vector3(0f, 12f, 70f), new Vector3(0f, 6f, -120f));
        Foto(Path.Combine(dir, "grama2_beira.png"), new Vector3(-88f, 1.6f, 20f), new Vector3(-95f, 0.2f, 12f));
        return "ok";
    }

    static void Foto(string arq, Vector3 pos, Vector3 alvo)
    {
        var go = new GameObject("CamTeste"); var cam = go.AddComponent<Camera>();
        cam.transform.position = pos; cam.transform.LookAt(alvo); cam.fieldOfView = 55; cam.nearClipPlane = 0.05f; cam.farClipPlane = 400;
        go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().SetRenderer(0);
        var rt = new RenderTexture(1280, 800, 24); cam.targetTexture = rt; var prev = RenderTexture.active;
        try
        {
            cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(1280, 800, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0); tex.Apply();
            File.WriteAllBytes(arq, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
        }
        finally { RenderTexture.active = prev; cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(go); }
    }
}
