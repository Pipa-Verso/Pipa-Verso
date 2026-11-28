#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PipaVerse.Web
{
    /// <summary>
    /// Corte por camada da versão Web (27/10/2026, plano do Eduardo, pilares 3 e 4). Na cena da cópia:
    /// - fios elétricos, isoladores, interiores de vitrine, grades e miúdos de calçada vão para a camada 15 "CorteWeb", que a
    ///   câmera corta a 50 m (DistanciaDeCorte.CamadaWeb) — onde já são menores que 1 pixel. Prédios, ruas, árvores grandes e o
    ///   horizonte não mudam. Só muda de camada quem não tem colisor no mesmo objeto (a física continua igual);
    /// - MeshCollider de decorativo onde o jogador não pisa (fios, interiores atrás do vidro, luzes internas, flores) sai.
    /// </summary>
    public static class WebCorte
    {
        const string Rel = "D:/Pipa Verse/Pipa-Verse/tools/web/";
        static readonly string[] Cortar = { "Fiacao", "Ramal", "Fios_", "Fio_", "Bandeirola", "Isolador", "isolador", "Interior_Detalhes", "Luzes_Interior",
                                            "grade", "Grade", "Gradil", "Lixeira", "Vaso", "Placa", "Hidrante", "Corrimao" };
        static readonly string[] SemColisao = { "Fiacao", "Ramal", "Fios_", "Fio_", "Bandeirola", "Isolador", "isolador", "Interior_Detalhes", "Luzes_Interior", "Vinca", "Flor_", "Pedra_fundo", "Seixos_fundo", "FitaDagua" };

        /// <summary>O nome do objeto, de até 4 pais acima ou da malha contém alguma chave?</summary>
        static bool Casa(GameObject g, string[] chaves)
        {
            var t = g.transform;
            for (int i = 0; i < 5 && t != null; i++, t = t.parent) if (chaves.Any(t.name.Contains)) return true;
            var mf = g.GetComponent<MeshFilter>();
            return mf != null && mf.sharedMesh != null && chaves.Any(mf.sharedMesh.name.Contains);
        }

        [MenuItem("Pipa Verse/Web/5 Corte por camada")]
        public static void Aplicar()
        {
            // camada 15 com nome (só na cópia Web)
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var camadas = tm.FindProperty("layers");
            camadas.GetArrayElementAtIndex(DistanciaDeCorte.CamadaWeb).stringValue = "CorteWeb";
            tm.ApplyModifiedPropertiesWithoutUndo();

            var cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single);
            int corte = 0, semCol = 0;
            foreach (var raiz in cena.GetRootGameObjects())
            {
                foreach (var r in raiz.GetComponentsInChildren<Renderer>(true))
                {
                    var g = r.gameObject;
                    if ((g.layer == 0 || g.layer == DistanciaDeCorte.Camada) && g.GetComponent<Collider>() == null && Casa(g, Cortar)) { g.layer = DistanciaDeCorte.CamadaWeb; corte++; }
                }
                foreach (var mc in raiz.GetComponentsInChildren<MeshCollider>(true))
                    if (Casa(mc.gameObject, SemColisao)) { Object.DestroyImmediate(mc, true); semCol++; }
            }
            var cam = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(c => c.CompareTag("MainCamera"));
            bool pos = false;
            if (cam != null && cam.GetComponent<DistanciaDeCorte>() == null) { cam.gameObject.AddComponent<DistanciaDeCorte>(); pos = true; }
            EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
            var txt = $"corte a {DistanciaDeCorte.MetrosWeb} m (camada {DistanciaDeCorte.CamadaWeb}): {corte} objetos; MeshCollider decorativo removido: {semCol}; DistanciaDeCorte posto na câmera: {pos} (câmera achada: {cam != null})";
            File.WriteAllText(Rel + "relatorio_corte.txt", txt);
            Debug.Log("[Web] " + txt);
        }
    }
}
#endif
