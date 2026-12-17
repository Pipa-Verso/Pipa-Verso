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
    /// 01/12/2026 (bug 8, "caí pelo mapa na Pracinha da Vila"): também repõe o CHÃO que não estava nas listas de chão do
    /// WebLod/WebMalhas/WebCirurgia (<see cref="ChaoExtra"/>: Patamar, Praça, terra, terraço, morro) e que foi decimado com o colisor
    /// junto — ex. inst24_1_tri_pedra_fff4e0_1_1_n: colisor ColisorSo/0099032707a9…_col (4.461 tri, origem apagada) e desenho
    /// Lod/d4405…_Vila_Patamares_pedra_7983_q60 → as duas voltam para Cenario/ReeloCity/Malhas/Vila_Patamares_pedra (7.983 tri).
    /// A origem sai do nome do arquivo gerado (começa pelo GUID da malha de onde veio); quando o colisor já é cópia de uma malha
    /// apagada, vale a do desenho no mesmo objeto, conferida pela caixa.
    /// </summary>
    public static class WebReporColisorChao
    {
        /// <summary>01/12/2026 (bug 8): chão fora das listas antigas (os mesmos padrões acrescentados no WebLod/WebMalhas/WebCirurgia).</summary>
        static readonly string[] ChaoExtra = { "Patamar", "Praca_", "Pracinha", "_terra", "Terraco", "Morro_" };
        static bool EhChaoExtra(Mesh o) { var p = AssetDatabase.GetAssetPath(o) + "/" + o.name; return ChaoExtra.Any(p.Contains); }

        /// <summary>
        /// 01/12/2026 (bug 8): de uma malha gerada (WebGerado/Lod, Malhas, Cirurgia, ColisorSo — o arquivo começa pelo GUID da malha de
        /// onde veio) até a malha original fora de WebGerado. Null se ela já é original ou se a cadeia quebra (origem apagada).
        /// </summary>
        static Mesh OriginalGerada(Mesh m)
        {
            for (int i = 0; i < 5 && m != null; i++)
            {
                var p = AssetDatabase.GetAssetPath(m);
                if (string.IsNullOrEmpty(p)) return null;
                if (!p.StartsWith("Assets/WebGerado/")) return i == 0 ? null : m;
                var arq = Path.GetFileNameWithoutExtension(p);
                if (arq.Length <= 33) return null;
                var src = AssetDatabase.GUIDToAssetPath(arq.Substring(0, 32));
                if (string.IsNullOrEmpty(src)) return null;
                var ms = AssetDatabase.LoadAllAssetsAtPath(src).OfType<Mesh>().ToList();
                if (ms.Count <= 1) { m = ms.FirstOrDefault(); continue; }
                // ColisorSo: {guid}_{localId}_col…; Lod/Malhas/Cirurgia: {guid}_{nome (até 40/50 letras)}_…
                var resto = arq.Substring(33);
                var lid = resto.Split('_')[0];
                m = ms.FirstOrDefault(x => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(x, out string _, out long l) && l.ToString() == lid)
                    ?? ms.Where(x => x.name.Length > 0 && resto.StartsWith(x.name.Substring(0, Mathf.Min(x.name.Length, 40)))).OrderByDescending(x => x.name.Length).FirstOrDefault();
            }
            return null;
        }

        /// <summary>01/12/2026 (bug 8): a malha original de um chão de <see cref="ChaoExtra"/> que está decimada neste colisor.</summary>
        static Mesh OrigemChaoExtra(MeshCollider mc)
        {
            var m = mc.sharedMesh; var mf = mc.GetComponent<MeshFilter>();
            foreach (var cand in new[] { m, mf != null ? mf.sharedMesh : null })
            {
                if (cand == null) continue;
                var o = OriginalGerada(cand);
                if (o == null || o == m || !EhChaoExtra(o)) continue;
                // a mesma peça: a decimação preserva as bordas, então a caixa da original bate com a do colisor
                if (Vector3.Distance(o.bounds.center, m.bounds.center) > 0.5f || Vector3.Distance(o.bounds.extents, m.bounds.extents) > 0.5f) continue;
                return o;
            }
            return null;
        }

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
            // 01/12/2026 (bug 8): decimações de chão de ChaoExtra (o nome do arquivo do Lod leva o nome da malha de origem: sem carregar)
            int extra = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/WebGerado/Lod" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (ChaoExtra.Any(Path.GetFileName(p).Contains) && g.Add(guid)) extra++;
            }
            sb.AppendLine($"decimações (WebLod) de chão fora das listas antigas (Patamar, Praça, terra…): {extra}");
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
                        var o = Origem(mc.sharedMesh);
                        bool chaoExtra = false;
                        if (o == null) { o = OrigemChaoExtra(mc); chaoExtra = o != null; }   // 01/12 (bug 8): Patamar, Praça, terra…
                        if (o == null) continue;
                        var antes = mc.sharedMesh;
                        if (feitas.Contains(o)) { Object.DestroyImmediate(mc); sb.AppendLine($"  {cena.name}: {Caminho(go)} parte extra de {antes.name} removida"); continue; }
                        mc.sharedMesh = o; feitas.Add(o); n++;
                        sb.AppendLine($"  {cena.name}: {Caminho(go)} {antes.name} ({Tri(antes)} tri) -> {AssetDatabase.GetAssetPath(o)} ({Tri(o)} tri)");
                        // 01/12 (bug 8): o desenho decimado do mesmo chão (WebLod 60 %) volta ao exato também — os furos do topo apareciam
                        var mf = go.GetComponent<MeshFilter>();
                        if (chaoExtra && mf != null && mf.sharedMesh != null && mf.sharedMesh != o && OriginalGerada(mf.sharedMesh) == o)
                        {
                            sb.AppendLine($"  {cena.name}: {Caminho(go)} desenho {mf.sharedMesh.name} ({Tri(mf.sharedMesh)} tri) -> exato ({Tri(o)} tri)");
                            mf.sharedMesh = o;
                        }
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
