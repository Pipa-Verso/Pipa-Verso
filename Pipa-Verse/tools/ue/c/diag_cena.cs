using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using PipaVerse;

// Medições da cena em Play: folhas de vaso dentro de paredes, escadas de laje (vão sob a base, porta na frente,
// sentido) com fotos de longe, e o que há sob o campo de futebol.
public static class Script
{
    public static string Run()
    {
        var dir = Path.GetFullPath("../production/qa/evidence/cena-2026-09-30");
        Directory.CreateDirectory(dir);
        var sb = new StringBuilder();
        // ---------------------------------------------------------------- caixas dos prédios
        var caixas = new List<BoxCollider>();
        var colisao = GameObject.Find("Colisao");
        if (colisao != null) foreach (var b in colisao.GetComponentsInChildren<BoxCollider>()) if (b.size.y > 2.2f) caixas.Add(b);
        sb.AppendLine($"caixas de predio: {caixas.Count}");
        // ---------------------------------------------------------------- vasos
        var vasos = GameObject.Find("Vasos");
        var piores = new List<(float prof, string nome, Vector3 pos, string caixa)>();
        int total = 0, comFolhaDentro = 0;
        if (vasos != null)
        {
            foreach (Transform v in vasos.transform)
            {
                total++;
                float pior = 0f; string cx = "";
                foreach (var mf in v.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.name != "planta" || mf.sharedMesh == null) continue;
                    var vs = mf.sharedMesh.vertices; var m = mf.transform.localToWorldMatrix;
                    for (int i = 0; i < vs.Length; i += 3)
                    {
                        var w = m.MultiplyPoint3x4(vs[i]);
                        foreach (var b in caixas)
                        {
                            if (!b.bounds.Contains(w)) continue;
                            var l = b.transform.InverseTransformPoint(w) - b.center; var h = b.size * 0.5f;
                            float d = Mathf.Min(h.x - Mathf.Abs(l.x), h.z - Mathf.Abs(l.z), h.y - Mathf.Abs(l.y));
                            if (d > pior) { pior = d; cx = b.name; }
                        }
                    }
                }
                if (pior > 0.005f) { comFolhaDentro++; piores.Add((pior, v.name, v.position, cx)); }
            }
        }
        sb.AppendLine($"vasos: {total}, com folha dentro de predio (>5mm): {comFolhaDentro}");
        foreach (var p in piores.OrderByDescending(p => p.prof).Take(12)) sb.AppendLine($"  {p.nome} {p.pos:F1} {p.prof * 100:F1}cm em {p.caixa}");
        // ---------------------------------------------------------------- escadas de laje
        var raizEsc = GameObject.Find("EscadasLaje");
        int e = 0;
        if (raizEsc != null)
            foreach (Transform c in raizEsc.transform)
            {
                var rs = c.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                // vão sob a base: menor y da malha vs chão por raio em 5 pontos da base
                float vao = 0f;
                foreach (var mf in c.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.sharedMesh == null) continue;
                    var vs = mf.sharedMesh.vertices; var m = mf.transform.localToWorldMatrix;
                    float minY = float.MaxValue; Vector3 pmin = Vector3.zero;
                    foreach (var v in vs) { var w = m.MultiplyPoint3x4(v); if (w.y < minY) { minY = w.y; pmin = w; } }
                    if (Physics.Raycast(pmin + Vector3.up * 0.05f, Vector3.down, out var hit, 5f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(c))
                        vao = Mathf.Max(vao, pmin.y - hit.point.y);
                }
                // porta/janela na frente: renderers com material de madeira/vidro dentro da caixa da escada alargada 0,3 m
                var caixa = b; caixa.Expand(new Vector3(0.3f, 0f, 0.3f));
                var aberturas = new List<string>();
                foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    if (r.transform.IsChildOf(c) || r.sharedMaterial == null) continue;
                    string mn = r.sharedMaterial.name.ToLowerInvariant();
                    if (!(mn.Contains("madeira") || mn.Contains("vidro") || mn.Contains("porta"))) continue;
                    if (caixa.Intersects(r.bounds) && r.bounds.size.y > 1.2f) aberturas.Add(r.name + ":" + r.sharedMaterial.name);
                }
                sb.AppendLine($"escada {c.name} centro={b.center:F1} tam={b.size:F1} vaoBase={vao * 100:F0}cm aberturasNaFrente={aberturas.Count} {string.Join(",", aberturas.Take(3))}");
                if (e < 6)
                {
                    bool longoX = b.size.x >= b.size.z;
                    var eixoFino = longoX ? Vector3.forward : Vector3.right;
                    var origem = b.center + Vector3.up * 0.3f;
                    bool mais = Physics.Raycast(origem, eixoFino, 3f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                    var aberto = mais ? -eixoFino : eixoFino;
                    var eixoLongo = longoX ? Vector3.right : Vector3.forward;
                    Foto(Path.Combine(dir, $"laje_{e}_frente.png"), b.center + aberto * 11f + eixoLongo * 4f + Vector3.up * 5f, b.center);
                    Foto(Path.Combine(dir, $"laje_{e}_cima.png"), b.center + aberto * 4f + Vector3.up * 12f, b.center);
                }
                e++;
            }
        // ---------------------------------------------------------------- campo
        foreach (var p in new[] { new Vector3(37f, 6f, 8f), new Vector3(33f, 6f, 8f), new Vector3(41f, 6f, 8f), new Vector3(37f, 6f, 0f), new Vector3(37f, 6f, 16f) })
        {
            var hits = Physics.RaycastAll(p, Vector3.down, 10f, Tri.MascaraCamera, QueryTriggerInteraction.Ignore).OrderByDescending(h => h.point.y);
            sb.Append($"campo sob {p.x},{p.z}: ");
            foreach (var h in hits.Take(4)) sb.Append($"{h.collider.name}(y={h.point.y:F2}) ");
            var rend = new List<string>();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if (r.enabled && r.bounds.Contains(new Vector3(p.x, 3.3f, p.z)) || (r.enabled && r.bounds.size.y < 0.3f && r.bounds.Contains(new Vector3(p.x, r.bounds.center.y, p.z)) && Mathf.Abs(r.bounds.center.y - 3.3f) < 0.5f))
                    rend.Add(r.name + "/" + (r.sharedMaterial != null ? r.sharedMaterial.name : "-"));
            sb.AppendLine(" renderers: " + string.Join(", ", rend.Take(6)));
        }
        Foto(Path.Combine(dir, "campo_cima.png"), new Vector3(37f, 40f, 8.1f), new Vector3(37f, 3.3f, 8f));
        File.WriteAllText(Path.Combine(dir, "diag_cena.txt"), sb.ToString());
        return sb.ToString();
    }

    static void Foto(string arq, Vector3 pos, Vector3 alvo)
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
