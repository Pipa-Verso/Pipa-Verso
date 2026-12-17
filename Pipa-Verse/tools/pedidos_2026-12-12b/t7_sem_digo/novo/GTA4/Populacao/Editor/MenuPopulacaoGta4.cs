using System.IO;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.GTA4.Editor
{
    /// <summary>Menus da frente Trânsito e População (GTA IV): cria os assets com os números padrão e pontos de cenário.</summary>
    public static class MenuPopulacaoGta4
    {
        const string PASTA = "Assets/PipaVerse/Dados/GTA4";

        static void GarantirPasta()
        {
            if (!AssetDatabase.IsValidFolder("Assets/PipaVerse/Dados")) AssetDatabase.CreateFolder("Assets/PipaVerse", "Dados");
            if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Dados", "GTA4");
        }

        [MenuItem("PipaVerse/GTA4/Trânsito e População/Criar PopCiclo padrão (POP-01)")]
        static void CriarPopCiclo()
        {
            GarantirPasta();
            var a = ScriptableObject.CreateInstance<PopCiclo>(); a.PreencherPadrao();
            var caminho = AssetDatabase.GenerateUniqueAssetPath(PASTA + "/PopCiclo.asset");
            AssetDatabase.CreateAsset(a, caminho); AssetDatabase.SaveAssets();
            Selection.activeObject = a; Debug.Log("[GTA4] PopCiclo criado em " + caminho);
        }

        [MenuItem("PipaVerse/GTA4/Trânsito e População/Criar catálogo de veículos padrão (TRA-08)")]
        static void CriarCatalogo()
        {
            GarantirPasta();
            var a = ScriptableObject.CreateInstance<CatalogoVeiculosTransito>(); a.PreencherPadrao();
            var caminho = AssetDatabase.GenerateUniqueAssetPath(PASTA + "/CatalogoVeiculosTransito.asset");
            AssetDatabase.CreateAsset(a, caminho); AssetDatabase.SaveAssets();
            Selection.activeObject = a; Debug.Log("[GTA4] Catálogo criado em " + caminho);
        }

        [MenuItem("PipaVerse/GTA4/Trânsito e População/Novo ponto de cenário na vista (POP-07)")]
        static void NovoPonto()
        {
            var raiz = GameObject.Find("PontosCenario_Manuais") ?? new GameObject("PontosCenario_Manuais");
            var go = new GameObject("Cenario_RodaConversa");
            go.transform.SetParent(raiz.transform, false);
            var sv = SceneView.lastActiveSceneView;
            if (sv != null) go.transform.position = sv.pivot;
            go.AddComponent<PontoCenarioPop>().tipo = "RodaConversa";
            Undo.RegisterCreatedObjectUndo(go, "Novo ponto de cenário");
            Selection.activeGameObject = go;
        }

        [MenuItem("PipaVerse/GTA4/Trânsito e População/Nova base de serviço na vista (POP-15)")]
        static void NovaBase()
        {
            var go = new GameObject("BaseServico_Policia");
            var sv = SceneView.lastActiveSceneView;
            if (sv != null) go.transform.position = sv.pivot;
            go.AddComponent<BaseServico>();
            Undo.RegisterCreatedObjectUndo(go, "Nova base de serviço");
            Selection.activeGameObject = go;
        }

        [MenuItem("PipaVerse/GTA4/Trânsito e População/Exportar tipos de cenário (lista)")]
        static void ListarTipos()
        {
            var sb = new System.Text.StringBuilder("tipo;hora;tarefa;maxNoRaio;raio;atrai;animacao_que_falta\n");
            foreach (var t in CatalogoCenarios.Tipos.Values)
                sb.AppendLine($"{t.nome};{t.horaIni}-{t.horaFim};{t.tarefa};{t.maxNoRaio};{t.raio};{t.atrai};{t.animacaoDesejada}");
            var arq = Path.Combine(Application.dataPath, "..", "Temp", "tipos_cenario_gta4.csv");
            File.WriteAllText(arq, sb.ToString()); Debug.Log("[GTA4] " + arq + "\n" + sb);
        }
    }
}
