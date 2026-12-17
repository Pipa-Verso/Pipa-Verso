using System.IO;
using UnityEngine;
// Modo de edição: fotos das fachadas das três lojas (oficina, pipas, roupas) e do spawn, rasantes, para ver o solo.
public static class Script
{
    public static string Run()
    {
        var dir = Path.GetFullPath("../production/qa/evidence/cena-2026-09-30");
        // manifesto (x espelhado no Unity): oficina (7,56.5) -> (-7,56.5); pipas (-25,56.5) -> (25,56.5); roupas (-14,56.5) -> (14,56.5); spawn (-4,66) -> (4,66)
        Foto(Path.Combine(dir, "loja_oficina.png"), new Vector3(-3f, 1.5f, 63f), new Vector3(-7f, 0.6f, 56.5f));
        Foto(Path.Combine(dir, "loja_pipas.png"), new Vector3(29f, 1.5f, 63f), new Vector3(25f, 0.6f, 56.5f));
        Foto(Path.Combine(dir, "loja_roupas.png"), new Vector3(18f, 1.5f, 63f), new Vector3(14f, 0.6f, 56.5f));
        Foto(Path.Combine(dir, "loja_rua.png"), new Vector3(30f, 2.2f, 70f), new Vector3(0f, 0.5f, 56f));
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
