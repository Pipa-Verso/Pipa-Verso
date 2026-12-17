using System.IO;
using System.Text;
using UnityEngine;
using PipaVerse;

// Fotos de diagnóstico da cena em Play: vasos junto de paredes, escadas de laje, campo e grama.
public static class Script
{
    public static string Run()
    {
        var dir = Path.GetFullPath("../production/qa/evidence/cena-2026-09-30");
        Directory.CreateDirectory(dir);
        var sb = new StringBuilder();
        // vasos: os 4 mais próximos de uma parede de prédio
        var vasos = GameObject.Find("Vasos");
        int fotos = 0;
        if (vasos != null)
        {
            foreach (Transform v in vasos.transform)
            {
                if (fotos >= 4) break;
                var rs = v.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                // parede perto? raio horizontal a partir do centro da planta
                bool perto = false; Vector3 n = Vector3.forward;
                foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                    if (Physics.Raycast(b.center, d, out var h, 0.5f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && h.collider.transform != v && !h.collider.transform.IsChildOf(v)) { perto = true; n = -d; break; }
                if (!perto) continue;
                var alvo = b.center;
                var lado = Vector3.Cross(Vector3.up, n);
                Foto(Path.Combine(dir, $"vaso_{fotos}.png"), alvo + n * 1.6f + lado * 0.9f + Vector3.up * 0.6f, alvo, 0f);
                sb.AppendLine($"vaso {v.name} centro={b.center} tam={b.size}");
                fotos++;
            }
        }
        // escadas de laje: 3 lances
        var raizEsc = GameObject.Find("EscadasLaje");
        int e = 0;
        if (raizEsc != null)
            foreach (Transform c in raizEsc.transform)
            {
                if (e >= 3) break;
                var rs = c.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                bool longoX = b.size.x >= b.size.z;
                var eixoFino = longoX ? Vector3.forward : Vector3.right;
                var origem = b.center + Vector3.up * 0.3f;
                bool mais = Physics.Raycast(origem, eixoFino, 3f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                var aberto = mais ? -eixoFino : eixoFino;
                Foto(Path.Combine(dir, $"escada_{e}.png"), b.center + aberto * (Mathf.Max(b.size.x, b.size.z) * 1.1f + 2f) + Vector3.up * 1.5f, b.center, 0f);
                sb.AppendLine($"escada {c.name} centro={b.center} tam={b.size}");
                e++;
            }
        else sb.AppendLine("sem EscadasLaje");
        Foto(Path.Combine(dir, "campo.png"), new Vector3(37f, 6f, 20f), new Vector3(37f, 3.3f, 8f), 0f);
        Foto(Path.Combine(dir, "campo_perto.png"), new Vector3(30f, 4.4f, 12f), new Vector3(34f, 3.4f, 8f), 0f);
        var j = Object.FindFirstObjectByType<Jogador>();
        var p = j.Posicao;
        Foto(Path.Combine(dir, "grama_rua.png"), p + new Vector3(0f, 1.6f, -4f), p + new Vector3(0f, 0.2f, 4f), 0f);
        Foto(Path.Combine(dir, "escadaria_rua.png"), new Vector3(4f, 2.6f, 51f), new Vector3(4f, 1.7f, 45f), 0f);
        File.WriteAllText(Path.Combine(dir, "info.txt"), sb.ToString());
        return sb.ToString();
    }

    static void Foto(string arq, Vector3 pos, Vector3 alvo, float orto)
    {
        var go = new GameObject("CamTeste"); var cam = go.AddComponent<Camera>();
        cam.transform.position = pos; cam.transform.LookAt(alvo); cam.fieldOfView = 50; cam.nearClipPlane = 0.05f; cam.farClipPlane = 300;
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
