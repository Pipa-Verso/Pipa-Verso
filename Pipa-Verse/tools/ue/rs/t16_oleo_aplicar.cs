// [20/10 T16] Mancha escura chapada na calçada da mecânica = submalha 0 de SM_Rampa_ReeloMecanica (4 manchas de óleo, polígonos
// de 21 vértices a 2 mm da calçada, MAT_Mecanica_Oleo opaco quase preto, sem textura). Correção: mancha de óleo realista —
// textura de óleo com borda irregular e esfumada (alfa), material transparente brilhante, UV planar por mancha, 5 mm acima.
// Backup em tools/agentes_20-10/T16/antes. Edit mode, com a trava.
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq; using System.IO;
public static class Script {
  const string RAIZ = "Assets/PipaVerse/Environment/Shops/ReeloMecanica/";
  const string BK = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T16/antes/";
  static float Fbm(float x, float y, int o) { float s = 0, a = 0.5f, f = 1; for (int i = 0; i < o; i++) { s += a * Mathf.PerlinNoise(x * f + 17.3f * i, y * f + 9.1f * i); a *= 0.5f; f *= 2.03f; } return s / (1f - Mathf.Pow(0.5f, o)); }
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO: play/compilando";
    string proj = Path.GetDirectoryName(Application.dataPath) + "/";
    string meshP = RAIZ + "Models/SM_Rampa_ReeloMecanica_faces.asset", matP = RAIZ + "Materials/MAT_Mecanica_Oleo.mat";
    Directory.CreateDirectory(BK);
    if (!File.Exists(BK + "SM_Rampa_ReeloMecanica_faces.asset")) File.Copy(proj + meshP, BK + "SM_Rampa_ReeloMecanica_faces.asset");
    if (!File.Exists(BK + "MAT_Mecanica_Oleo.mat")) File.Copy(proj + matP, BK + "MAT_Mecanica_Oleo.mat");
    // ---- textura 512: núcleo mais escuro, borda irregular esfumada, manchinhas e variação de tom (óleo no concreto)
    int N = 512; var tex = new Texture2D(N, N, TextureFormat.RGBA32, false); var px = new Color32[N * N];
    for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) {
      float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f, r = Mathf.Sqrt(u * u + v * v), ang = Mathf.Atan2(v, u);
      float borda = 0.62f + 0.24f * Fbm(Mathf.Cos(ang) * 1.6f + 3f, Mathf.Sin(ang) * 1.6f + 3f, 4);       // raio da borda: 0,62..0,86
      float rr = r + 0.10f * (Fbm(u * 5f + 11f, v * 5f + 2f, 3) - 0.5f);                                     // borda rendada
      float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(borda - 0.30f, borda, rr));
      float nucleo = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, borda - 0.15f, rr));
      float var_ = Fbm(u * 9f + 40f, v * 9f + 7f, 4);
      float gotas = 0f;                                                                                       // respingos em volta
      { float g = Fbm(u * 26f + 70f, v * 26f + 30f, 2); if (rr > borda - 0.1f && rr < 0.95f && g > 0.68f) gotas = Mathf.InverseLerp(0.68f, 0.78f, g) * (1f - Mathf.InverseLerp(0.8f, 0.95f, rr)); }
      a = Mathf.Max(a * (0.45f + 0.30f * nucleo + 0.20f * var_), gotas * 0.45f);
      if (r > 0.96f) a = 0f;
      float c = Mathf.Lerp(0.11f, 0.035f, nucleo) * (0.8f + 0.4f * var_);
      px[y * N + x] = new Color(c * 1.05f, c * 0.95f, c * 0.82f, Mathf.Clamp01(a));
    }
    tex.SetPixels32(px); tex.Apply();
    string texP = RAIZ + "Materials/T_Mecanica_Oleo.png";
    File.WriteAllBytes(proj + texP, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
    AssetDatabase.ImportAsset(texP, ImportAssetOptions.ForceSynchronousImport);
    var ti = (TextureImporter)AssetImporter.GetAtPath(texP);
    ti.alphaIsTransparency = true; ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 512;
    ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.mipmapEnabled = true; ti.sRGBTexture = true; ti.SaveAndReimport();
    var t2 = AssetDatabase.LoadAssetAtPath<Texture2D>(texP);
    // ---- material transparente
    var mat = AssetDatabase.LoadAssetAtPath<Material>(matP);
    mat.SetTexture("_BaseMap", t2); mat.SetColor("_BaseColor", Color.white);
    mat.SetFloat("_Surface", 1f); mat.SetFloat("_Blend", 0f); mat.SetFloat("_AlphaClip", 0f);
    mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
    mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One); mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
    mat.SetFloat("_ZWrite", 0f); if (mat.HasProperty("_BlendModePreserveSpecular")) mat.SetFloat("_BlendModePreserveSpecular", 0f);
    mat.SetFloat("_Smoothness", 0.68f); mat.SetFloat("_Metallic", 0f);
    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mat.DisableKeyword("_ALPHAPREMULTIPLY_ON"); mat.DisableKeyword("_ALPHATEST_ON");
    mat.SetOverrideTag("RenderType", "Transparent"); mat.SetShaderPassEnabled("DepthOnly", false); mat.SetShaderPassEnabled("ShadowCaster", false);
    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 10;
    EditorUtility.SetDirty(mat);
    // ---- malha: UV planar por mancha (giro diferente em cada uma) e 5 mm acima da calçada
    var m = AssetDatabase.LoadAssetAtPath<Mesh>(meshP);
    var vs = m.vertices; var uv = new List<Vector2>(); m.GetUVs(0, uv); var t0 = m.GetTriangles(0);
    var set = new HashSet<int>(t0); var pai = set.ToDictionary(i => i, i => i); int Fd(int x) { while (pai[x] != x) x = pai[x] = pai[pai[x]]; return x; }
    for (int k = 0; k < t0.Length; k += 3) { pai[Fd(t0[k + 1])] = Fd(t0[k]); pai[Fd(t0[k + 2])] = Fd(t0[k]); }
    int n = 0; string s = "";
    foreach (var g in set.GroupBy(Fd)) {
      var ids = g.ToList(); float x0 = ids.Min(i => vs[i].x), x1 = ids.Max(i => vs[i].x), z0 = ids.Min(i => vs[i].z), z1 = ids.Max(i => vs[i].z);
      float ga = n * 1.7f + 0.4f; var rot = new Vector2(Mathf.Cos(ga), Mathf.Sin(ga));
      foreach (var i in ids) {
        float a = (vs[i].x - x0) / (x1 - x0) * 2f - 1f, b = (vs[i].z - z0) / (z1 - z0) * 2f - 1f;
        var p = new Vector2(a * rot.x - b * rot.y, a * rot.y + b * rot.x);   // gira dentro do círculo unitário
        uv[i] = p * 0.5f + new Vector2(0.5f, 0.5f);
        vs[i].y = 0.165f;
      }
      n++; s += $"mancha{n} x {x0:F2}..{x1:F2} z {z0:F2}..{z1:F2}; ";
    }
    m.vertices = vs; m.SetUVs(0, uv); m.RecalculateBounds(); EditorUtility.SetDirty(m);
    AssetDatabase.SaveAssets();
    // quem mais usa o material (cena aberta)
    var usa = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(r => r.sharedMaterials.Contains(mat)).Select(r => r.name).ToList();
    return $"ok: {n} manchas UV+y0,165 | {s} | material transparente rq={mat.renderQueue} | textura {texP} | usam o material: {string.Join(",", usa)}";
  } }
