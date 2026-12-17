// Aplica as pinturas APROVADAS do campinho da Vila (Campinho_Vila_aprovado_2026-10-15.blend) na cena ReeloCity.
// Rodar SÓ no modo edição: bash tools/rs.sh <este arquivo>. Não cria .cs em Assets; cria só png/mat/mesh.
// Geometria = a mesma do Blender: cópia da malha da grama grama_obj12_dfc8bc_0_0 1,5 cm acima, UV = retângulo da grama.
// Idempotente: apaga/recria Campinho_Pinturas. Salva a cena só se ela estava limpa antes (não grava mudança alheia).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Text;
public static class Script {
  const string ORIGEM_PNG = "D:/Pipa Verse/Pipa-Verse/tools/campinho/campinho_pinturas_aprovado_2026-10-15.png";
  const string PASTA = "Assets/PipaVerse/Cenario/Campinho";
  const float ALTURA = 0.015f; const float GX0 = 21.90f, GX1 = 52.00f, GZ0 = -8.00f, GZ1 = 23.85f;
  public static string Run(){
    if (EditorApplication.isPlayingOrWillChangePlaymode) return "ABORTADO: editor em Play";
    var sb = new StringBuilder();
    var cena = EditorSceneManager.GetActiveScene(); bool sujaAntes = cena.isDirty;
    sb.AppendLine($"cena {cena.path} suja antes={sujaAntes}");
    var grama = GameObject.Find("grama_obj12_dfc8bc_0_0"); if (grama == null) return "grama do campinho não achada";
    // backup da cena
    var bk = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Backups/cena_antes_campinho_1510";
    Directory.CreateDirectory(bk); var cenaAbs = Path.GetFullPath(cena.path);
    if (!File.Exists(bk + "/ReeloCity.unity")) File.Copy(cenaAbs, bk + "/ReeloCity.unity");
    // textura
    Directory.CreateDirectory(PASTA);
    var png = PASTA + "/campinho_pinturas.png"; File.Copy(ORIGEM_PNG, png, true);
    AssetDatabase.ImportAsset(png, ImportAssetOptions.ForceUpdate);
    var ti = (TextureImporter)AssetImporter.GetAtPath(png);
    ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.alphaSource = TextureImporterAlphaSource.FromInput;
    ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp; ti.anisoLevel = 8;
    ti.filterMode = FilterMode.Trilinear; ti.maxTextureSize = 4096; ti.textureCompression = TextureImporterCompression.CompressedHQ;
    ti.streamingMipmaps = false; ti.SaveAndReimport();
    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(png);
    // malha
    var src = grama.GetComponent<MeshFilter>().sharedMesh; var tr = grama.transform;
    var vs = src.vertices; var uv = new Vector2[vs.Length]; var nv = new Vector3[vs.Length];
    for (int i = 0; i < vs.Length; i++) {
      var w = tr.TransformPoint(vs[i]); w.y += ALTURA; nv[i] = w;
      uv[i] = new Vector2((w.x - GX0) / (GX1 - GX0), (w.z - GZ0) / (GZ1 - GZ0));
    }
    var me = new Mesh { name = "Campinho_Pinturas" };
    me.indexFormat = vs.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
    me.vertices = nv; me.uv = uv;
    var tris = new System.Collections.Generic.List<int>(); for (int s = 0; s < src.subMeshCount; s++) tris.AddRange(src.GetTriangles(s));
    me.SetTriangles(tris, 0); me.RecalculateNormals(); me.RecalculateBounds();
    var mPath = PASTA + "/Campinho_Pinturas.asset"; AssetDatabase.DeleteAsset(mPath); AssetDatabase.CreateAsset(me, mPath);
    // material URP Lit transparente
    var matPath = PASTA + "/Campinho_Pinturas.mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
    if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
    mat.SetTexture("_BaseMap", tex); mat.SetColor("_BaseColor", Color.white);
    mat.SetFloat("_Surface", 1); mat.SetFloat("_Blend", 0); mat.SetFloat("_AlphaClip", 0);
    mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
    mat.SetFloat("_SrcBlendAlpha", 1); mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
    mat.SetFloat("_ZWrite", 0); mat.SetFloat("_Smoothness", 0.1f); mat.SetFloat("_Metallic", 0); mat.SetFloat("_ReceiveShadows", 1);
    mat.SetOverrideTag("RenderType", "Transparent"); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mat.DisableKeyword("_ALPHATEST_ON");
    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 50; // 2950: antes dos outros transparentes
    mat.SetShaderPassEnabled("ShadowCaster", false); mat.SetShaderPassEnabled("DepthOnly", false);
    EditorUtility.SetDirty(mat); AssetDatabase.SaveAssets();
    // objeto
    var vila = GameObject.Find("ReeloCityBairros/Bairro_Vila"); if (vila == null) return "Bairro_Vila não achado";
    var velho = vila.transform.Find("Campinho_Pinturas"); if (velho) Object.DestroyImmediate(velho.gameObject);
    var go = new GameObject("Campinho_Pinturas"); go.transform.SetParent(vila.transform, false);
    go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one;
    go.layer = grama.layer; GameObjectUtility.SetStaticEditorFlags(go, 0);
    go.AddComponent<MeshFilter>().sharedMesh = me;
    var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = true;
    EditorSceneManager.MarkSceneDirty(cena);
    sb.AppendLine($"Campinho_Pinturas: {nv.Length} vértices, {tris.Count / 3} tri, bounds {mr.bounds.center:F3} {mr.bounds.size:F3}, tex {tex.width}x{tex.height}");
    if (!sujaAntes) { EditorSceneManager.SaveScene(cena); sb.AppendLine("cena salva (backup em " + bk + ")"); }
    else sb.AppendLine("cena NÃO salva: já estava suja antes (mudanças de outra sessão); salvar depois de conferir");
    return sb.ToString();
  }
}
