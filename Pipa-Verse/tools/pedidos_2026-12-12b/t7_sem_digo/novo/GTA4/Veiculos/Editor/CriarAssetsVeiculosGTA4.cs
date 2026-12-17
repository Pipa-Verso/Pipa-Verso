using System.IO;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.GTA4.EditorVeiculos
{
    /// <summary>
    /// Cria em Assets/PipaVerse/Resources/GTA4 os assets ajustáveis da frente de veículos com os números padrão do GTA IV:
    /// CatalogoVeiculos (+ uma FichaVeiculo por modelo), SuperficiesVeiculo e GeracaoTrafego. Não sobrescreve o que já existe.
    /// Rodar FORA do Play: menu Pipa Verse/GTA4/Criar assets de veículos.
    /// </summary>
    public static class CriarAssetsVeiculosGTA4
    {
        const string Pasta = "Assets/PipaVerse/Resources/GTA4";

        [MenuItem("Pipa Verse/GTA4/Criar assets de veículos")]
        public static void Criar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[GTA4] Saia do Play antes de criar os assets."); return; }
            if (!AssetDatabase.IsValidFolder("Assets/PipaVerse/Resources")) AssetDatabase.CreateFolder("Assets/PipaVerse", "Resources");
            if (!AssetDatabase.IsValidFolder(Pasta)) AssetDatabase.CreateFolder("Assets/PipaVerse/Resources", "GTA4");
            if (!AssetDatabase.IsValidFolder(Pasta + "/Fichas")) AssetDatabase.CreateFolder(Pasta, "Fichas");

            var catPath = Pasta + "/CatalogoVeiculos.asset";
            var cat = AssetDatabase.LoadAssetAtPath<CatalogoVeiculos>(catPath);
            if (cat == null) { cat = ScriptableObject.CreateInstance<CatalogoVeiculos>(); AssetDatabase.CreateAsset(cat, catPath); }
            foreach (var m in TabelaHandling.Modelos)
            {
                var fp = $"{Pasta}/Fichas/Ficha_{m}.asset";
                var f = AssetDatabase.LoadAssetAtPath<FichaVeiculo>(fp);
                if (f == null) { f = TabelaHandling.Padrao(m); f.name = "Ficha_" + m; AssetDatabase.CreateAsset(f, fp); }
                if (cat.Achar(m) == null) cat.fichas.Add(f);
            }
            EditorUtility.SetDirty(cat);

            var supPath = Pasta + "/SuperficiesVeiculo.asset";
            if (AssetDatabase.LoadAssetAtPath<SuperficiesVeiculo>(supPath) == null) AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<SuperficiesVeiculo>(), supPath);
            var gerPath = Pasta + "/GeracaoTrafego.asset";
            if (AssetDatabase.LoadAssetAtPath<GeracaoTrafego>(gerPath) == null) AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GeracaoTrafego>(), gerPath);

            AssetDatabase.SaveAssets();
            Debug.Log("[GTA4] Assets de veículos prontos em " + Pasta);
        }
    }
}
