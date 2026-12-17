// G1 (20/10/2026): "foto" das próprias lâminas 3D do capim para o atlas dos cartões de cobertura (modo de edição, câmera temporária
// só no editor, sem gravar a cena). Faixa de touceira densa de 1,2 m x 0,6 m vista de lado, fundo transparente -> G1/dados/atlas_raw.png.
// Também cria as malhas dos cartões (3 cartões cruzados a 60°, 2 variantes) em Vegetacao_G1/Malhas.
using UnityEngine; using UnityEditor; using UnityEngine.Rendering.Universal; using System.Collections.Generic;
public static class Script {
  const string V = "Assets/PipaVerse/Cenario/ReeloCity/Vegetacao_G1/";
  // v11: 5 cartões de 0,6 x 0,45 m a 36°, normais de hemisfério (luz varia na touceira), atlas A (u 0..0,5) e B (u 0,5..1) alternados
  static Mesh Cartoes(string nome, int seed, float girar0, int primeiro) {
    var R = new System.Random(seed); var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var ix = new List<int>();
    const float W = 0.6f, H = 0.45f; const int COL = 2, LIN = 3;
    for (int k = 0; k < 5; k++) {
      float a = (girar0 + k * 36f + (float)R.NextDouble() * 10f - 5f) * Mathf.Deg2Rad; var dx = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
      var off = new Vector3((float)R.NextDouble() * 0.12f - 0.06f, 0, (float)R.NextDouble() * 0.12f - 0.06f); bool esp = R.NextDouble() < 0.5; float fase = (float)R.NextDouble();
      float u0 = ((k + primeiro) % 2 == 0) ? 0f : 0.5f; float hk = 0.85f + (float)R.NextDouble() * 0.3f;
      int b0 = v.Count;
      for (int i = 0; i <= LIN; i++) for (int j = 0; j <= COL; j++) {
        float s = (float)j / COL, t = (float)i / LIN;
        var p = off + dx * ((s - 0.5f) * W) + Vector3.up * (t * H * hk - 0.02f);
        v.Add(p); n.Add((p - new Vector3(0, -0.30f, 0)).normalized); uv.Add(new Vector2(u0 + 0.5f * (esp ? 1 - s : s), t)); c.Add(new Color(t, fase, 0, 1));
      }
      for (int i = 0; i < LIN; i++) for (int j = 0; j < COL; j++) { int q = b0 + i * (COL + 1) + j; ix.AddRange(new[] { q, q + COL + 1, q + 1, q + 1, q + COL + 1, q + COL + 2 }); }
    }
    var m = new Mesh { name = nome }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(ix, 0);
    var b = m.bounds; b.Expand(new Vector3(0.1f, 0.05f, 0.1f)); m.bounds = b;
    var cam = V + "Malhas/" + nome + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(cam)) AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(m, cam); return m;
  }
  // faixa de touceira 0,6 x 0,45 m vista de lado -> png (seed e mistura de tipos mudam entre A e B)
  static void Foto(int seed, double[] mistura, string arq) {
    Mesh L(string nm) => AssetDatabase.LoadAssetAtPath<Mesh>(V + "Malhas/" + nm + ".asset");
    var mCap = AssetDatabase.LoadAssetAtPath<Material>(V + "G1_Capim_Alto.mat"); var mGra = AssetDatabase.LoadAssetAtPath<Material>(V + "G1_Grama_Baixa.mat");
    var tipos = new[] { (L("G1_CapimBaixo_perto"), mCap, 0.65f, 0.22f, 0.40f), (L("G1_CapimB_perto"), mCap, 0.65f, 0.26f, 0.42f), (L("G1_GramaC_perto"), mGra, 0.10f, 0.10f, 0.16f), (L("G1_CapimA_perto"), mCap, 0.65f, 0.30f, 0.44f) };
    var raiz = new GameObject("_g1_atlas_tmp"); raiz.hideFlags = HideFlags.HideAndDontSave; var base0 = new Vector3(0, -800, 0); var R = new System.Random(seed);
    for (int i = 0; i < 80; i++) {
      double r = R.NextDouble(), acc = 0; int k = 0; for (; k < mistura.Length - 1; k++) { acc += mistura[k]; if (r < acc) break; }
      var tp = tipos[k]; float h = tp.Item4 + (float)R.NextDouble() * (tp.Item5 - tp.Item4);
      var g = new GameObject("t"); g.hideFlags = HideFlags.HideAndDontSave; g.transform.SetParent(raiz.transform, false); g.layer = 31;
      g.transform.position = base0 + new Vector3(0.08f + (float)R.NextDouble() * 0.44f, 0, (float)R.NextDouble() * 0.4f - 0.2f);
      g.transform.rotation = Quaternion.Euler(0, (float)R.NextDouble() * 360f, 0); g.transform.localScale = Vector3.one * (h / tp.Item3);
      g.AddComponent<MeshFilter>().sharedMesh = tp.Item1; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = tp.Item2; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    var go = new GameObject("_g1_atlas_cam"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>();
    var ud = cam.GetUniversalAdditionalCameraData(); ud.renderPostProcessing = false; ud.renderShadows = false; ud.antialiasing = AntialiasingMode.None;
    cam.orthographic = true; cam.orthographicSize = 0.225f; cam.aspect = 0.6f / 0.45f; cam.cullingMask = 1 << 31; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0);
    cam.transform.position = base0 + new Vector3(0.3f, 0.225f, -4f); cam.transform.rotation = Quaternion.identity; cam.nearClipPlane = 0.1f; cam.farClipPlane = 10f; cam.allowHDR = false;
    var rt = new RenderTexture(1024, 768, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render();
    RenderTexture.active = rt; var tx = new Texture2D(1024, 768, TextureFormat.RGBA32, false); tx.ReadPixels(new Rect(0, 0, 1024, 768), 0, 0); tx.Apply(); RenderTexture.active = null;
    System.IO.File.WriteAllBytes("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/G1/dados/" + arq, tx.EncodeToPNG());
    cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tx); Object.DestroyImmediate(go); Object.DestroyImmediate(raiz);
  }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Cartoes("G1_Cartoes_A", 71, 0f, 0); Cartoes("G1_Cartoes_B", 83, 18f, 1); AssetDatabase.SaveAssets();
    Foto(5, new[] { 0.45, 0.25, 0.30, 0.0 }, "atlasA_raw.png");     // mais verde, com grama baixa
    Foto(9, new[] { 0.30, 0.15, 0.15, 0.40 }, "atlasB_raw.png");     // mais seco, com capim de semente
    return "atlas A e B ok";
  }
}
