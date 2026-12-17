// 11/11/2026 (agente 1B-pipas-remover): importa a pipa QUADRADA de 3 varetas (aprovada pelo Eduardo) em Resources/PipaRealista:
// os glb (já copiados pelo instalar2.sh) e as texturas novas; cria os materiais base por CÓPIA dos que existem, só trocando as
// texturas (mesmo shader e ajustes): Pipa_seda_quadrada (de Pipa_seda), Pipa_seda_rasgada_quadrada (de Pipa_seda_rasgada),
// Impermeavel/mat/Pipa_plastico_quadrada e Pipa_tecido_quadrada (de Pipa_*_raia). Não mexe em nada que o PLANADOR usa
// (Pipa_seda, Pipa_plastico_classica, Pipa_tecido_classica ficam como estão). Fora do Play. Não carrega textura em lote.
using UnityEditor; using UnityEngine; using System.Text;
public static class Script {
  const string R = "Assets/PipaVerse/Resources/PipaRealista/";
  static void Tex(string p, bool srgb, bool normal = false, bool alfa = false) {
    AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
    var ti = (TextureImporter)AssetImporter.GetAtPath(p); if (ti == null) return;
    ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
    ti.sRGBTexture = srgb; ti.mipmapEnabled = true; ti.streamingMipmaps = false; ti.anisoLevel = 8; ti.maxTextureSize = 2048;
    ti.textureCompression = TextureImporterCompression.Compressed; ti.wrapMode = TextureWrapMode.Clamp;
    ti.alphaSource = alfa ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; ti.alphaIsTransparency = false;
    ti.SaveAndReimport(); }
  /// <summary>Copia o material e troca, em todas as propriedades de textura, a textura de nome "de" pela do caminho "para".</summary>
  static string Copiar(string orig, string novo, params (string de, string para)[] trocas) {
    var m0 = AssetDatabase.LoadAssetAtPath<Material>(orig); if (m0 == null) return "FALTA " + orig + "; ";
    var m = new Material(m0) { name = System.IO.Path.GetFileNameWithoutExtension(novo) };
    int n = 0;
    foreach (var prop in m.GetTexturePropertyNames()) {
      var t = m.GetTexture(prop); if (t == null) continue;
      foreach (var (de, para) in trocas) if (t.name == de) { m.SetTexture(prop, AssetDatabase.LoadAssetAtPath<Texture2D>(para)); n++; }
    }
    if (AssetDatabase.LoadAssetAtPath<Material>(novo) != null) AssetDatabase.DeleteAsset(novo);
    AssetDatabase.CreateAsset(m, novo);
    return $"{novo}: {n} texturas trocadas; ";
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var sb = new StringBuilder();
    foreach (var g in new[] { "fina_LOD0", "fina_LOD1", "fina_LOD2", "fina_Montagem", "grossa_LOD0", "grossa_LOD1", "grossa_LOD2", "grossa_Montagem" })
      AssetDatabase.ImportAsset(R + "Pipa_quadrada_" + g + ".glb", ImportAssetOptions.ForceSynchronousImport);
    AssetDatabase.ImportAsset(R + "Pipa_quadrada_Rasgada.glb", ImportAssetOptions.ForceSynchronousImport);
    Tex(R + "tex/papel_neutro_quadrada_cor.png", true); Tex(R + "tex/papel_neutro_quadrada_rug.png", false);
    Tex(R + "tex/papel_PipaC_rasgada_quadrada_cor.png", true);
    Tex(R + "Impermeavel/tex/plastico_cor_quadrada.png", true, false, true); Tex(R + "Impermeavel/tex/plastico_normal_quadrada.png", false, true);
    Tex(R + "Impermeavel/tex/tecido_cor_quadrada.png", true); Tex(R + "Impermeavel/tex/tecido_normal_quadrada.png", false, true);
    sb.Append(Copiar(R + "mat/Pipa_seda.mat", R + "mat/Pipa_seda_quadrada.mat",
      ("papel_neutro_cor", R + "tex/papel_neutro_quadrada_cor.png"), ("papel_neutro_rug", R + "tex/papel_neutro_quadrada_rug.png")));
    sb.Append(Copiar(R + "mat/Pipa_seda_rasgada.mat", R + "mat/Pipa_seda_rasgada_quadrada.mat",
      ("papel_PipaC_rasgada_cor", R + "tex/papel_PipaC_rasgada_quadrada_cor.png")));
    sb.Append(Copiar(R + "Impermeavel/mat/Pipa_plastico_raia.mat", R + "Impermeavel/mat/Pipa_plastico_quadrada.mat",
      ("plastico_cor_raia", R + "Impermeavel/tex/plastico_cor_quadrada.png"), ("plastico_normal_raia", R + "Impermeavel/tex/plastico_normal_quadrada.png")));
    sb.Append(Copiar(R + "Impermeavel/mat/Pipa_tecido_raia.mat", R + "Impermeavel/mat/Pipa_tecido_quadrada.mat",
      ("tecido_cor_raia", R + "Impermeavel/tex/tecido_cor_quadrada.png"), ("tecido_normal_raia", R + "Impermeavel/tex/tecido_normal_quadrada.png")));
    AssetDatabase.SaveAssets();
    foreach (var g in new[] { "Pipa_quadrada_fina_LOD0", "Pipa_quadrada_fina_Montagem", "Pipa_quadrada_Rasgada" }) {
      var o = AssetDatabase.LoadAssetAtPath<GameObject>(R + g + ".glb");
      sb.Append(g + (o != null ? $" ok ({o.GetComponentsInChildren<MeshFilter>(true).Length} malhas); " : " NÃO IMPORTOU; "));
    }
    return sb.ToString();
  }
}
