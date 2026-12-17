// 06/12/2026 (Eduardo: "hora que você terminar essa compilação você vai apagar toda essa merda ... e compila de novo sem regerar o
// mapa todo"): objetos cuja malha (MeshFilter ou MeshCollider) não tem NENHUM triângulo — sobras de recortes de out/2026 e as 4 ruas
// velhas do Centro zeradas em 06/12. Davam "mesh must have at least one non-degenerate triangle" na build e ficavam na cena sem nada
// para ver nem pisar. LEI "tirar = apagar o objeto": o componente vazio sai; se o objeto fica só com o Transform e sem filhos, ele sai.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PipaVerse.Web
{
    /// <summary>Apaga das cenas os objetos/componentes de malha sem triângulos; usado na fonte (relay) e na cópia de build.</summary>
    public static class WebMalhasVazias
    {
        /// <summary>Verdadeiro se a malha existe e não tem nenhum índice em nenhuma submalha.</summary>
        public static bool Vazia(Mesh m)
        {
            if (m == null) return false;
            for (int s = 0; s < m.subMeshCount; s++) if (m.GetIndexCount(s) > 0) return false;
            return true;
        }

        /// <summary>Limpa as cenas dadas (abre uma por vez, grava só as que mudaram). <paramref name="aplicar"/> falso = só mede.</summary>
        public static string Limpar(IEnumerable<string> cenas, bool aplicar, HashSet<string> malhasVistas = null)
        {
            var sb = new StringBuilder(); int nCenas = 0, nObj = 0, nComp = 0, nPulados = 0;
            foreach (var caminho in cenas)
            {
                if (!File.Exists(caminho)) continue;
                var cena = EditorSceneManager.OpenScene(caminho, OpenSceneMode.Single);
                int antes = nObj + nComp;
                var todos = new List<GameObject>();
                foreach (var r in cena.GetRootGameObjects()) todos.AddRange(r.GetComponentsInChildren<Transform>(true).Select(t => t.gameObject));
                foreach (var go in todos)
                {
                    if (go == null) continue;
                    var mf = go.GetComponent<MeshFilter>(); var mc = go.GetComponent<MeshCollider>();
                    bool mfVazia = mf != null && Vazia(mf.sharedMesh), mcVazia = mc != null && Vazia(mc.sharedMesh);
                    if (!mfVazia && !mcVazia) continue;
                    if (malhasVistas != null) { if (mfVazia) malhasVistas.Add(AssetDatabase.GetAssetPath(mf.sharedMesh)); if (mcVazia) malhasVistas.Add(AssetDatabase.GetAssetPath(mc.sharedMesh)); }
                    if (PrefabUtility.IsPartOfPrefabInstance(go))
                    { nPulados++; sb.AppendLine($"  PULADO (dentro de prefab): {Caminho(go)}"); continue; }
                    // o objeto inteiro sai se, sem os componentes vazios, sobra só o Transform e ele não tem filhos
                    var resto = go.GetComponents<Component>().Where(c => !(c is Transform) && !(mfVazia && (c == mf || c is MeshRenderer)) && !(mcVazia && c == mc)).ToList();
                    bool inteiro = resto.Count == 0 && go.transform.childCount == 0;
                    sb.AppendLine($"  {(inteiro ? "objeto" : "componente")}: {Caminho(go)} ({(mfVazia ? "visual " + mf.sharedMesh.name : "")}{(mcVazia ? " colisor " + mc.sharedMesh.name : "")})");
                    if (inteiro) nObj++; else nComp++;
                    if (!aplicar) continue;
                    if (inteiro) { Object.DestroyImmediate(go); continue; }
                    if (mcVazia) Object.DestroyImmediate(mc);
                    if (mfVazia) { var mr = go.GetComponent<MeshRenderer>(); if (mr != null) Object.DestroyImmediate(mr); Object.DestroyImmediate(mf); }
                }
                if (nObj + nComp > antes) { nCenas++; sb.AppendLine($"cena {caminho}: {nObj + nComp - antes}"); if (aplicar) EditorSceneManager.SaveScene(cena); }
            }
            return $"malhas vazias: {nObj} objetos e {nComp} componentes em {nCenas} cenas ({(aplicar ? "APAGADOS" : "só medido")}), {nPulados} pulados\n" + sb;
        }

        static string Caminho(GameObject go) { var s = go.name; var t = go.transform.parent; while (t != null) { s = t.name + "/" + s; t = t.parent; } return s; }

        /// <summary>Cópia de build: limpa a cidade e TODAS as cenas de setor já geradas e faz só o registro + build (sem regerar o mapa).</summary>
        public static void WindowsSoBuildSemVazias()
        {
            var cenas = new List<string> { "Assets/PipaVerse/Cenas/ReeloCity.unity" };
            cenas.AddRange(EditorBuildSettings.scenes.Select(s => s.path));
            if (Directory.Exists("Assets/WebGerado/Setores/Cenas")) cenas.AddRange(Directory.GetFiles("Assets/WebGerado/Setores/Cenas", "*.unity").Select(p => p.Replace('\\', '/')));
            var rel = Limpar(cenas.Distinct(), true);
            File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/web/relatorio_malhas_vazias.txt", rel);
            Debug.Log("[WebMalhasVazias] " + rel.Split('\n')[0]);
            WebOtimizar.WindowsSoBuild();
        }
    }
}
