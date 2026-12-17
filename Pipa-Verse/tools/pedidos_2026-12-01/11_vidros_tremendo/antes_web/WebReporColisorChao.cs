#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PipaVerse.Web
{
    /// <summary>
    /// 28/11/2026 (bug1d, b18: "depois de falar com o Digo o jogador entra no chão e cai"): repõe nos MeshCollider da CÓPIA a malha
    /// de colisão EXATA onde a <see cref="WebCirurgia"/> pôs uma decimada (9 malhas só de colisão de Otimizado/ColisaoO12A/J, ex.
    /// Chao_grama_cidade 196.820 -> 49.202 triângulos, com buracos). Não refaz a divisão: abre só o núcleo e as cenas de setor que
    /// citam essas malhas, troca o sharedMesh (e apaga os MeshCollider irmãos das partes _p1.. da mesma malha) e grava.
    /// Antes de gravar copia cada cena para tools/pedidos_2026-11-28/bug1d_chao_build/antes_copia (Desfazer() devolve).
    /// Depois: <c>WebOtimizar.SoConteudo</c> (bundles + cópia para Build/Windows), sem recompilar o jogo.
    /// </summary>
    public static class WebReporColisorChao
    {
        const string Rel = "D:/Pipa Verse/Pipa-Verse/tools/web/relatorio_repor_colisor_chao.txt";
        const string Antes = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-28/bug1d_chao_build/antes_copia";
        const string Nucleo = "Assets/PipaVerse/Cenas/ReeloCity.unity";
        const string Cenas = "Assets/WebGerado/Setores/Cenas";

        /// <summary>A malha exata de onde veio uma malha da Cirurgia (direto ou via ColisorSo), se a origem é malha só de colisão.</summary>
        static Mesh Origem(Mesh m)
        {
            var p = AssetDatabase.GetAssetPath(m);
            if (string.IsNullOrEmpty(p)) return null;
            var arq = Path.GetFileName(p);
            if (p.StartsWith("Assets/WebGerado/ColisorSo/") && arq.Length > 32)
            {
                var cp = AssetDatabase.GUIDToAssetPath(arq.Substring(0, 32));
                if (!cp.StartsWith("Assets/WebGerado/Cirurgia/")) return null;
                m = AssetDatabase.LoadAssetAtPath<Mesh>(cp); if (m == null) return null;
                p = cp; arq = Path.GetFileName(cp);
            }
            if (!p.StartsWith("Assets/WebGerado/Cirurgia/") || arq.Length <= 32) return null;
            var src = AssetDatabase.GUIDToAssetPath(arq.Substring(0, 32));
            if (string.IsNullOrEmpty(src) || !src.Contains("/Colisao")) return null;   // só malha de colisão (ColisaoO12A/J, Colisao_T14)
            var ms = AssetDatabase.LoadAllAssetsAtPath(src).OfType<Mesh>().ToList();
            return ms.FirstOrDefault(x => x.name == m.name) ?? (ms.Count == 1 ? ms[0] : null);
        }

        static HashSet<string> GuidsRuins(StringBuilder sb)
        {
            var g = new HashSet<string>();
            foreach (var pasta in new[] { "Assets/WebGerado/Cirurgia", "Assets/WebGerado/ColisorSo" })
                foreach (var guid in AssetDatabase.FindAssets("t:Mesh", new[] { pasta }))
                {
                    var m = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(guid));
                    if (m != null && Origem(m) != null) g.Add(guid);
                }
            sb.AppendLine($"malhas decimadas de colisão (Cirurgia + cópias ColisorSo delas): {g.Count}");
            return g;
        }

        static int Consertar(UnityEngine.SceneManagement.Scene cena, StringBuilder sb)
        {
            int n = 0;
            foreach (var raiz in cena.GetRootGameObjects())
                foreach (var go in raiz.GetComponentsInChildren<MeshCollider>(true).Select(c => c.gameObject).Distinct().ToList())
                {
                    var feitas = new HashSet<Mesh>();
                    foreach (var mc in go.GetComponents<MeshCollider>())
                    {
                        if (mc.sharedMesh == null) continue;
                        var o = Origem(mc.sharedMesh); if (o == null) continue;
                        var antes = mc.sharedMesh;
                        if (feitas.Contains(o)) { Object.DestroyImmediate(mc); sb.AppendLine($"  {cena.name}: {Caminho(go)} parte extra de {antes.name} removida"); continue; }
                        mc.sharedMesh = o; feitas.Add(o); n++;
                        sb.AppendLine($"  {cena.name}: {Caminho(go)} {antes.name} ({Tri(antes)} tri) -> {AssetDatabase.GetAssetPath(o)} ({Tri(o)} tri)");
                    }
                }
            return n;
        }

        static int Tri(Mesh m) { long t = 0; for (int s = 0; s < m.subMeshCount; s++) t += m.GetIndexCount(s) / 3; return (int)t; }
        static string Caminho(GameObject g) { var s = g.name; for (var t = g.transform.parent; t != null; t = t.parent) s = t.name + "/" + s; return s; }

        static void Guardar(string cena)
        {
            var dest = Path.Combine(Antes, cena.Replace('/', '_'));
            Directory.CreateDirectory(Antes);
            if (!File.Exists(dest)) File.Copy(cena, dest);
        }

        /// <summary>Conserta núcleo e cenas de setor. Devolve quantos colisores trocou.</summary>
        public static int Aplicar()
        {
            var sb = new StringBuilder($"bug1d repor colisor de chão exato — {System.DateTime.Now:dd/MM/yyyy HH:mm}\n");
            var ruins = GuidsRuins(sb);
            var alvo = new List<string> { Nucleo };
            foreach (var f in Directory.GetFiles(Cenas, "*.unity"))
            {
                var t = File.ReadAllText(f);
                if (ruins.Any(t.Contains)) alvo.Add(f.Replace('\\', '/'));
            }
            sb.AppendLine($"cenas a abrir: {alvo.Count} (núcleo + {alvo.Count - 1} de setor que citam as malhas)");
            int total = 0;
            foreach (var c in alvo)
            {
                var cena = EditorSceneManager.OpenScene(c, OpenSceneMode.Single);
                int n = Consertar(cena, sb);
                if (n > 0) { Guardar(c); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena); }
                total += n;
            }
            AssetDatabase.SaveAssets();
            sb.AppendLine($"TOTAL: {total} colisores com a malha exata de volta");
            File.WriteAllText(Rel, sb.ToString());
            Debug.Log("[Web] " + sb.ToString().Replace('\n', ' '));
            return total;
        }

        /// <summary>Batchmode: conserta e refaz só o conteúdo Addressables + cópia para Build/Windows (WebOtimizar.SoConteudo sai do editor).</summary>
        public static void AplicarEConteudo()
        {
            int n;
            try { n = Aplicar(); }
            catch (System.Exception e) { File.AppendAllText(Rel, "Failed: " + e); if (Application.isBatchMode) EditorApplication.Exit(1); return; }
            if (n == 0) { File.AppendAllText(Rel, "nada trocado — conteúdo não refeito\n"); if (Application.isBatchMode) EditorApplication.Exit(2); return; }
            WebOtimizar.SoConteudo();
        }

        /// <summary>Devolve as cenas guardadas em antes_copia (desfaz o Aplicar).</summary>
        public static void Desfazer()
        {
            int n = 0;
            if (Directory.Exists(Antes))
                foreach (var f in Directory.GetFiles(Antes, "*.unity"))
                {
                    // o nome guardado é o caminho com '/' -> '_'; acha a cena pelo mesmo nome
                    var real = new[] { Nucleo }.Concat(Directory.GetFiles(Cenas, "*.unity").Select(x => x.Replace('\\', '/')))
                        .FirstOrDefault(x => x.Replace('/', '_') == Path.GetFileName(f));
                    if (real == null) continue;
                    File.Copy(f, real, true); n++;
                }
            AssetDatabase.Refresh();
            File.AppendAllText(Rel, $"Desfazer: {n} cenas devolvidas\n");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
    }
}
#endif
