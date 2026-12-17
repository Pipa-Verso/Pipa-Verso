// 17/10/2026 (grind, pedido do Eduardo): corrimão e grade das pontes da Laje Nova e corrimãos de escada SEM parede de tijolo ao
// lado viram trilhos de grind (mesmo formato dos Grind_* das pistas: gatilho fino ao longo da linha de cima da barra).
// Como acha as barras: cada malha candidata é separada em pedaços conectados; pedaço comprido (≥ 1 m), fino de lado (≤ 12 cm) e
// com até 1,4 m de altura (barra solta ou grade com os postes soldados), inclinado no máximo 40° (escada), é uma barra; a linha
// de grind é a aresta de cima ao longo do eixo principal.
// Barra com parede a menos de 40 cm de um dos lados (raio horizontal dos dois lados, na altura da barra) fica de fora.
// GRAVAR = false só mede (relatório); true cria "Grind_Cidade" na cena e salva.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
    const bool GRAVAR = true;
    public static string Run() {
        if (EditorApplication.isPlaying) return "ABORTADO: Unity em Play";
        var sb = new StringBuilder(); var trilhos = new List<(Vector3 a, Vector3 b, string de)>(); int pedacos = 0, finos = 0, parede = 0;
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
            var n = mf.name; if (!mf.sharedMesh) continue;
            bool ln = mf.GetComponentsInParent<Transform>().Any(p => p.name.Contains("LajeNova"));
            bool corrimao = n.ToLower().Contains("corrimao") || n.ToLower().Contains("corrimão");   // corrimão de escada em qualquer bairro
            bool ponte = ln && (n.StartsWith("Ponte_") || n.StartsWith("Passarela_"));              // corrimão/grade das pontes da Laje Nova
            if (!corrimao && !ponte) continue;
            var m = mf.sharedMesh; var v = m.vertices; var tri = m.triangles; var L2W = mf.transform.localToWorldMatrix;
            // pedaços conectados (união-busca nos triângulos; vértices na mesma posição se juntam)
            var pai = new int[v.Length]; for (int i = 0; i < pai.Length; i++) pai[i] = i;
            int Raiz(int x) { while (pai[x] != x) { pai[x] = pai[pai[x]]; x = pai[x]; } return x; }
            void Unir(int a, int b) { a = Raiz(a); b = Raiz(b); if (a != b) pai[a] = b; }
            var mesmo = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < v.Length; i++) { var k = Vector3Int.RoundToInt(v[i] * 1000f); if (mesmo.TryGetValue(k, out int o)) Unir(i, o); else mesmo[k] = i; }
            for (int i = 0; i < tri.Length; i += 3) { Unir(tri[i], tri[i + 1]); Unir(tri[i], tri[i + 2]); }
            var grupos = new Dictionary<int, List<int>>();
            for (int i = 0; i < v.Length; i++) { int r = Raiz(i); if (!grupos.TryGetValue(r, out var g)) grupos[r] = g = new List<int>(); g.Add(i); }
            foreach (var g in grupos.Values) {
                if (g.Count < 8) continue; pedacos++;
                var pts = g.Select(i => (Vector3)(L2W.MultiplyPoint3x4(v[i]))).ToArray();
                var c = Vector3.zero; foreach (var p in pts) c += p; c /= pts.Length;
                // eixo principal: iteração de potência na covariância
                float xx = 0, xy = 0, xz = 0, yy = 0, yz = 0, zz = 0;
                foreach (var p in pts) { var d = p - c; xx += d.x * d.x; xy += d.x * d.y; xz += d.x * d.z; yy += d.y * d.y; yz += d.y * d.z; zz += d.z * d.z; }
                var e = new Vector3(1f, 0.1f, 0.3f).normalized;
                for (int it = 0; it < 30; it++) e = new Vector3(xx * e.x + xy * e.y + xz * e.z, xy * e.x + yy * e.y + yz * e.z, xz * e.x + yz * e.y + zz * e.z).normalized;
                float mn = float.MaxValue, mx = float.MinValue; float larg = 0f, topo = float.MinValue;
                var lado = Vector3.Cross(e, Vector3.up).normalized; var cima = Vector3.Cross(lado, e).normalized;
                float lmn = float.MaxValue, lmx = float.MinValue, cmn = float.MaxValue, cmx = float.MinValue;
                foreach (var p in pts) { var d = p - c; float s = Vector3.Dot(d, e); mn = Mathf.Min(mn, s); mx = Mathf.Max(mx, s);
                    float l = Vector3.Dot(d, lado), u = Vector3.Dot(d, cima); lmn = Mathf.Min(lmn, l); lmx = Mathf.Max(lmx, l); cmn = Mathf.Min(cmn, u); cmx = Mathf.Max(cmx, u); }
                larg = Mathf.Max(lmx - lmn, cmx - cmn); float comp = mx - mn;
                float incl = Mathf.Asin(Mathf.Abs(e.y)) * Mathf.Rad2Deg;
                if (comp < 1f || (lmx - lmn) > 0.12f || (cmx - cmn) > 1.4f || incl > 40f || lado.sqrMagnitude < 0.5f) continue;   // barra solta ou grade inteira (postes soldados): fina de lado, até 1,4 m de altura
                finos++;
                var a = c + e * mn + cima * cmx; var b = c + e * mx + cima * cmx;
                // parede de tijolo ao lado: raio horizontal dos dois lados no meio da barra, 10 cm abaixo do topo
                var meio = (a + b) / 2f - Vector3.up * 0.1f; bool temParede = false;
                foreach (var s in new[] { -1f, 1f }) {
                    foreach (var h in Physics.RaycastAll(meio, lado * s, 0.4f, ~0, QueryTriggerInteraction.Ignore)) {
                        if (h.transform == mf.transform || h.transform.IsChildOf(mf.transform)) continue;
                        var bs = h.collider.bounds.size; if (bs.y > 1.0f && Mathf.Max(bs.x, bs.z) > 1.0f) { temParede = true; break; }
                    }
                    if (temParede) break;
                }
                if (temParede) { parede++; continue; }
                trilhos.Add((a, b, n));
            }
        }
        // barra mais baixa paralela a outra do mesmo corrimão (a menos de 15 cm de lado): só a de cima vale (o skate desliza no topo)
        int baixas = 0; var fica = new List<(Vector3 a, Vector3 b, string de)>();
        foreach (var t in trilhos.OrderByDescending(t => (t.a.y + t.b.y) / 2f)) {
            var d = (t.b - t.a).normalized; var m_ = (t.a + t.b) / 2f;
            bool baixa = fica.Any(o => { var od = (o.b - o.a).normalized; if (Mathf.Abs(Vector3.Dot(od, d)) < 0.97f) return false;
                var w = m_ - o.a; var perp = w - od * Vector3.Dot(w, od); perp.y = 0f; float s_ = Vector3.Dot(w, od);
                return perp.magnitude < 0.15f && s_ > -0.5f && s_ < (o.b - o.a).magnitude + 0.5f && (o.a.y + o.b.y) / 2f > m_.y; });
            if (baixa) baixas++; else fica.Add(t);
        }
        trilhos = fica;
        sb.AppendLine($"barras de baixo descartadas: {baixas}");
        sb.AppendLine($"pedaços {pedacos}, barras finas e compridas {finos}, encostadas em parede {parede}, trilhos {trilhos.Count} ({trilhos.Sum(t => (t.b - t.a).magnitude):0} m)");
        foreach (var gr in trilhos.GroupBy(t => System.Text.RegularExpressions.Regex.Replace(t.de, @"[\d]+$", ""))) sb.AppendLine($"   {gr.Key}: {gr.Count()} trilhos, {gr.Sum(t => (t.b - t.a).magnitude):0.0} m; ex. {gr.First().a} → {gr.First().b}");
        if (GRAVAR) {
            var velho = GameObject.Find("Grind_Cidade"); if (velho) Object.DestroyImmediate(velho);
            var raiz = new GameObject("Grind_Cidade").transform; int k = 0;
            foreach (var t in trilhos) {
                var o = new GameObject($"Grind_rail_{t.de}_{k++}"); o.transform.SetParent(raiz, false);
                o.transform.SetPositionAndRotation((t.a + t.b) / 2f, Quaternion.LookRotation(t.b - t.a, Vector3.up));
                var bc = o.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(0.05f, 0.05f, (t.b - t.a).magnitude);
            }
            EditorSceneManager.MarkSceneDirty(raiz.gameObject.scene); EditorSceneManager.SaveScene(raiz.gameObject.scene);
            sb.AppendLine("gravado Grind_Cidade e cena salva");
        }
        return sb.ToString();
    }
}
