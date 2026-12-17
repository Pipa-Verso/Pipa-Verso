string D = "Assets/PipaVerse/Cenario/MataEncosta/";
void Normal(string p) { var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(p); ti.textureType = UnityEditor.TextureImporterType.NormalMap; ti.SaveAndReimport(); }
void Leg(string p) { var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(p); ti.isReadable = true; ti.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed; ti.SaveAndReimport(); }
Normal(D + "Bark007_2K-JPG_NormalGL.jpg"); Normal(D + "LeafSet009_2K-PNG_NormalGL.png"); Normal(D + "LeafSet010_2K-PNG_NormalGL.png");
// folha: cor + opacidade no alfa (recorte das folhas)
string Folha(string set)
{
    Leg(D + set + "_Color.png"); Leg(D + set + "_Opacity.png");
    var c = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(D + set + "_Color.png");
    var o = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(D + set + "_Opacity.png");
    var pc = c.GetPixels32(); var po = o.GetPixels32();
    for (int i = 0; i < pc.Length; i++) pc[i].a = po[i].r;
    var t = new UnityEngine.Texture2D(c.width, c.height, UnityEngine.TextureFormat.RGBA32, true); t.SetPixels32(pc); t.Apply();
    string p = D + set + "_CorAlfa.png"; System.IO.File.WriteAllBytes(p, t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
    UnityEditor.AssetDatabase.ImportAsset(p);
    var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(p); ti.alphaIsTransparency = true; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.45f; ti.SaveAndReimport();
    return p;
}
var lit = UnityEngine.Shader.Find("Universal Render Pipeline/Lit");
UnityEngine.Material Mat(string nome, string cor, string nrm, bool folha)
{
    var m = new UnityEngine.Material(lit) { name = nome };
    m.SetTexture("_BaseMap", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(cor)); m.SetColor("_BaseColor", UnityEngine.Color.white);
    m.SetTexture("_BumpMap", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(nrm)); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP");
    m.SetFloat("_Smoothness", folha ? 0.35f : 0.12f);
    if (folha) { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.45f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; }
    m.enableInstancing = true;
    UnityEditor.AssetDatabase.CreateAsset(m, D + nome + ".mat"); return m;
}
var a = Folha("LeafSet009_2K-PNG"); var b = Folha("LeafSet010_2K-PNG");
Mat("mata_casca", D + "Bark007_2K-JPG_Color.jpg", D + "Bark007_2K-JPG_NormalGL.jpg", false);
Mat("mata_folha_A", a, D + "LeafSet009_2K-PNG_NormalGL.png", true);
Mat("mata_folha_B", b, D + "LeafSet010_2K-PNG_NormalGL.png", true);
UnityEditor.AssetDatabase.SaveAssets();
return "materiais ok";
