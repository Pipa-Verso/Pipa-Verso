using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace PipaVerse.EditorTools
{
    /// <summary>
    /// Análise de desempenho em batchmode (12/10/2026, travando em PC com placa de 2 GB). Só lê, não muda nada.
    /// Cena(): triângulos por raiz e por malha (× cópias), quem tem LOD, texturas da cena fora do streaming de mips.
    /// Perfil(): lê o perfil gravado pela cópia de desenvolvimento (-profiler-log-file) e soma o tempo próprio de cada
    /// marcador da thread principal (scripts aparecem como "Classe.Update()").
    /// Saída: tools/ue/analise_desempenho.txt
    /// </summary>
    public static class AnaliseDesempenho
    {
        const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/ue/analise_desempenho.txt";
        const string PERFIL = "D:/Pipa Verse/Pipa-Verse/tools/ue/perfil.raw";

        public static void Tudo()
        {
            var sb = new StringBuilder();
            try { Perfil(sb); } catch (System.Exception e) { sb.AppendLine("perfil: " + e); }
            try { Cena(sb); } catch (System.Exception e) { sb.AppendLine("cena: " + e); }
            File.WriteAllText(SAIDA, sb.ToString());
        }

        static void Perfil(StringBuilder sb)
        {
            if (!File.Exists(PERFIL)) { sb.AppendLine("sem perfil.raw"); return; }
            ProfilerDriver.LoadProfile(PERFIL, false);
            int f0 = ProfilerDriver.firstFrameIndex, f1 = ProfilerDriver.lastFrameIndex;
            var proprio = new Dictionary<string, double>(); var total = new Dictionary<string, double>();
            int n = 0; double soma = 0;
            for (int f = Mathf.Max(f0, f1 - 900); f <= f1; f++)
            {
                using (var v = ProfilerDriver.GetHierarchyFrameDataView(f, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, HierarchyFrameDataView.columnSelfTime, false))
                {
                    if (v == null || !v.valid) continue;
                    n++; soma += v.frameTimeMs;
                    var filhos = new List<int>(); var pilha = new Stack<int>(); pilha.Push(v.GetRootItemID());
                    while (pilha.Count > 0)
                    {
                        int id = pilha.Pop();
                        string nome = v.GetItemName(id);
                        double s = v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnSelfTime);
                        double t = v.GetItemColumnDataAsDouble(id, HierarchyFrameDataView.columnTotalTime);
                        proprio[nome] = (proprio.TryGetValue(nome, out var a) ? a : 0) + s;
                        total[nome] = (total.TryGetValue(nome, out var b) ? b : 0) + t;
                        v.GetItemChildren(id, filhos);
                        foreach (var c in filhos) pilha.Push(c);
                    }
                }
            }
            sb.AppendLine($"PERFIL: {n} quadros, quadro médio {soma / Mathf.Max(1, n):F1} ms (thread principal)");
            sb.AppendLine("-- tempo próprio por quadro (ms), 45 maiores");
            foreach (var kv in proprio.OrderByDescending(k => k.Value).Take(45)) sb.AppendLine($"{kv.Value / n,8:F2}  {kv.Key}");
            sb.AppendLine("-- tempo total por quadro (ms) de scripts e sistemas, 45 maiores");
            foreach (var kv in total.Where(k => k.Key.Contains("()") || k.Key.Contains("Update") || k.Key.Contains("Animat") || k.Key.Contains("Physics") || k.Key.Contains("Render") || k.Key.Contains("Cull") || k.Key.Contains("Skin"))
                                     .OrderByDescending(k => k.Value).Take(45)) sb.AppendLine($"{kv.Value / n,8:F2}  {kv.Key}");
            sb.AppendLine();
        }

        static void Cena(StringBuilder sb)
        {
            var cena = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity");
            var porRaiz = new Dictionary<string, long>(); var porMalha = new Dictionary<Mesh, (int n, long tri)>();
            long totalTri = 0; int comLod = 0, rend = 0, sombra = 0;
            var texturas = new HashSet<Texture>();
            foreach (var raiz in cena.GetRootGameObjects())
            {
                foreach (var r in raiz.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                    Mesh m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                    if (m == null) continue;
                    long tri = 0; for (int i = 0; i < m.subMeshCount; i++) tri += m.GetIndexCount(i) / 3;
                    // static batching bakeado: a malha combinada aparece em cada renderer; conta só o trecho dele
                    if (r.isPartOfStaticBatch && r is MeshRenderer) { tri = 0; var mr = (MeshRenderer)r; for (int i = 0; i < r.sharedMaterials.Length; i++) tri += m.GetSubMesh(Mathf.Min(mr.subMeshStartIndex + i, m.subMeshCount - 1)).indexCount / 3; }
                    rend++; totalTri += tri;
                    if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) sombra++;
                    if (r.GetComponentInParent<LODGroup>() != null) comLod++;
                    porRaiz[raiz.name] = (porRaiz.TryGetValue(raiz.name, out var a) ? a : 0) + tri;
                    var e = porMalha.TryGetValue(m, out var x) ? x : (0, 0); porMalha[m] = (e.n + 1, e.tri + tri);
                    foreach (var mat in r.sharedMaterials) if (mat != null) foreach (var p in mat.GetTexturePropertyNameIDs()) { var t = mat.GetTexture(p); if (t != null) texturas.Add(t); }
                }
            }
            sb.AppendLine($"CENA: {rend} renderers ativos, {totalTri / 1e6:F1} milhões de triângulos no total, {comLod} com LOD, {sombra} projetam sombra");
            sb.AppendLine("-- triângulos por objeto raiz (mil)");
            foreach (var kv in porRaiz.OrderByDescending(k => k.Value).Take(30)) sb.AppendLine($"{kv.Value / 1000f,10:F0}  {kv.Key}");
            sb.AppendLine("-- malhas que mais somam (mil tri = cópias × tri)");
            foreach (var kv in porMalha.OrderByDescending(k => k.Value.tri).Take(40)) sb.AppendLine($"{kv.Value.tri / 1000f,10:F0}  {kv.Value.n}×  {kv.Key.name}  ({AssetDatabase.GetAssetPath(kv.Key)})");
            long fixo = 0, stream = 0; var lista = new List<(long b, string s)>();
            foreach (var t in texturas)
            {
                long b = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t);
                var t2 = t as Texture2D; bool st = t2 != null && t2.streamingMipmaps;
                if (st) stream += b; else { fixo += b; lista.Add((b, $"{t.name} {t.width}x{t.height} {(t2 != null ? t2.format.ToString() : t.GetType().Name)} ({AssetDatabase.GetAssetPath(t)})")); }
            }
            sb.AppendLine($"-- texturas da cena: {texturas.Count}; fora do streaming {fixo / 1048576f:F0} MB, com streaming {stream / 1048576f:F0} MB. Maiores fora do streaming:");
            foreach (var (b, s) in lista.OrderByDescending(k => k.b).Take(40)) sb.AppendLine($"{b / 1048576f,8:F1} MB  {s}");
        }
    }
}
