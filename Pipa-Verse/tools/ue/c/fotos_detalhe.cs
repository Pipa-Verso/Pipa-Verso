using System.IO;
using UnityEngine;
using PipaVerse;

// Fotos rasantes: escadas de laje vistas do chão pelo lado aberto, escadaria de rua de perto, manchas do campo.
public static class Script
{
    public static string Run()
    {
        var dir = Path.GetFullPath("../production/qa/evidence/cena-2026-09-30");
        string r = "";
        foreach (var nome in new[] { "EscadaLaje_2001", "EscadaLaje_2007", "EscadaLaje_2011", "EscadaLaje_2013" })
        {
            var c = GameObject.Find("EscadasLaje/" + nome); if (c == null) { r += nome + " ausente; "; continue; }
            var rs = c.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
            bool longoX = b.size.x >= b.size.z;
            var eixoFino = longoX ? Vector3.forward : Vector3.right;
            var origem = b.center + Vector3.up * 0.3f;
            bool mais = Physics.Raycast(origem, eixoFino, 3f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
            var aberto = mais ? -eixoFino : eixoFino;
            var eixoLongo = longoX ? Vector3.right : Vector3.forward;
            var pe = new Vector3(b.center.x, b.min.y + 1.6f, b.center.z) + aberto * 5.5f - eixoLongo * (b.size.x + b.size.z) * 0.35f;
            Foto(Path.Combine(dir, nome + "_chao.png"), pe, new Vector3(b.center.x, b.min.y + 1.2f, b.center.z));
            var pe2 = new Vector3(b.center.x, b.min.y + 1.6f, b.center.z) + aberto * 4f + eixoLongo * (b.size.x + b.size.z) * 0.6f;
            Foto(Path.Combine(dir, nome + "_chao2.png"), pe2, new Vector3(b.center.x, b.center.y, b.center.z));
            r += $"{nome} min={b.min:F1} max={b.max:F1}; ";
        }
        Foto(Path.Combine(dir, "escadaria_rua_perto.png"), new Vector3(4.5f, 1.4f, 49.5f), new Vector3(4f, 1.2f, 47f));
        Foto(Path.Combine(dir, "campo_mancha.png"), new Vector3(30f, 3.9f, 4f), new Vector3(33f, 3.0f, 6f));
        Foto(Path.Combine(dir, "campo_faixa.png"), new Vector3(35f, 3.7f, 2f), new Vector3(37f, 3.0f, 6f));
        return r;
    }

    static void Foto(string arq, Vector3 pos, Vector3 alvo)
    {
        var go = new GameObject("CamTeste"); var cam = go.AddComponent<Camera>();
        cam.transform.position = pos; cam.transform.LookAt(alvo); cam.fieldOfView = 55; cam.nearClipPlane = 0.05f; cam.farClipPlane = 300;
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
