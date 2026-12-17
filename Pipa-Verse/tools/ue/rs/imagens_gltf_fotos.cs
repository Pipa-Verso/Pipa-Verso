// Agente O (05/11/2026): fotos de ANTES/DEPOIS da compressão de TODAS as texturas (WebImagensGltf) — FORA DO PLAY.
// Uso: bash tools/rs.sh imagens_gltf_fotos.cs 900   (editor parado; nada é gravado em Assets: cópias só na memória, destruídas no fim)
// Cada modelo é instanciado longe da cidade (y = -4000, HideAndDontSave), fotografado com as texturas atuais, depois com cópias
// comprimidas pelas MESMAS regras do WebImagensGltf (cor DXT1/DXT5 pelo alfa real, normal BC5, metal-rugosidade/oclusão DXT1,
// placa/texto BC7, avatar/pipa BC7 onde o DXT mancha, dados/UI intactos; teto 1024, 512 para dados de cenário dos glb) e fotografado
// de novo. Saída: production/qa/evidence/imagens-gltf-2026-11-05/<modelo>_{antes,depois}_{longe,perto}.png + medidas.txt
// (MB antes/depois e o formato escolhido de cada textura). A malha não é tocada (só materiais-cópia na memória).
using UnityEngine; using UnityEditor; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  static readonly string[] Modelos = {
    "Assets/PipaVerse/Cenario/CasasFavelaLN/CasaFavela_C.glb",                                // casa da favela (Laje Nova)
    "Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/203_genipabu_build.glb",                // prédio do Centro
    "Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/B75_one_facade_building.glb",           // fachada do Centro
    "Assets/PipaVerse/Environment/Shops/BarbeariaDaQuebrada/Models/T22/T22_Barbearia_LOD0.glb", // loja
    "Assets/PipaVerse/Veiculos/Chevette/Chevette.glb",                                        // veículo
    "Assets/PipaVerse/Cenario/CasasNovas/Praca_Casa2.glb",                                    // casa nova
    "Assets/PipaVerse/Personagens/Jogaveis/jogador_menino_1/jogador_menino_1.gltf",           // avatar: rosto e roupa (perto = cabeça)
    "Assets/PipaVerse/PipasModelos/FonteGlb/Aguia_LOD0.glb",                                  // pipa
    "Assets/PipaVerse/Environment/Shops/ReeloMecanica/Prefabs/PF_Shop_ReeloMecanica.prefab",  // placa/letreiro com texto
    "Assets/PipaVerse/Veiculos/Fusca/Fusca.glb" };                                            // carro
  static readonly string[] Legivel = { "placa", "letreiro", "logo", "texto", "letra", "cartaz", "banner", "poster", "outdoor", "_sign", "sign_", "signage", "label", "painel", "cardapio", "cardápio", "numero", "número", "grafite", "pichacao", "pichação", "adesivo", "etiqueta", "fonte", "font_" };
  static readonly string[] NomeDados = { "vat", "lut", "lookup", "ruido", "ruído", "noise", "flow", "_pos", "posicao", "posição", "dados", "distancia", "distância", "height", "altura", "parallax", "_data" };
  static readonly string[] Perto = { "/AvatarProprio/", "/Personagens/", "/Genies", "/Acessorios/", "/PipasModelos/", "/PipaRealista", "/DigoGenies" };
  enum Tipo { Cor, Normal, Orm, Ao, Fora }
  static Tipo Slot(string prop) { var s = prop.ToLowerInvariant();
    if (s.Contains("transmission") || s.Contains("sheen") || s.Contains("specular") || s.Contains("thickness")) return Tipo.Fora;
    if (s.Contains("normal") || s.Contains("bump")) return Tipo.Normal; if (s.Contains("metallic") || s.Contains("roughness") || s.Contains("gloss") || s.Contains("maskmap")) return Tipo.Orm;
    if (s.Contains("occlusion")) return Tipo.Ao; if (s.Contains("basecolor") || s.Contains("basemap") || s.Contains("maintex") || s.Contains("emiss") || s.Contains("albedo")) return Tipo.Cor; return Tipo.Fora; }
  static long Bytes(int w, int h, int bits, bool bloco) { long t = 0; while (true) { t += bloco ? (long)((w + 3) / 4) * ((h + 3) / 4) * bits * 2 : (long)w * h * bits / 8; if (w <= 1 && h <= 1) break; w = Mathf.Max(1, w / 2); h = Mathf.Max(1, h / 2); } return t; }
  static long Atual(Texture2D t) { var f = t.format; if (f == TextureFormat.DXT1 || f == TextureFormat.BC4) return Bytes(t.width, t.height, 4, true); if (f == TextureFormat.DXT5 || f == TextureFormat.BC5 || f == TextureFormat.BC7 || f == TextureFormat.BC6H) return Bytes(t.width, t.height, 8, true); return Bytes(t.width, t.height, 32, false); }
  static Texture2D Ler(Texture src, int w, int h, bool srgb) {
    var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
    Graphics.Blit(src, rt); var ant = RenderTexture.active; RenderTexture.active = rt;
    var l = new Texture2D(w, h, TextureFormat.RGBA32, false, !srgb); l.ReadPixels(new Rect(0, 0, w, h), 0, 0); l.Apply();
    RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt); return l; }
  // igual ao WebImagensGltf.Mancha: PSNR < 36 dB ou > 1% dos pixels com erro > 20/255 => BC7
  static bool Mancha(Texture2D l, bool srgb, bool alfa) {
    var c = new Texture2D(l.width, l.height, TextureFormat.RGBA32, false, !srgb); c.SetPixels32(l.GetPixels32()); c.Apply();
    EditorUtility.CompressTexture(c, alfa ? TextureFormat.DXT5 : TextureFormat.DXT1, TextureCompressionQuality.Best);
    var v = Ler(c, c.width, c.height, srgb); var a = l.GetPixels32(); var b = v.GetPixels32(); Object.DestroyImmediate(c); Object.DestroyImmediate(v);
    double se = 0; int ruins = 0;
    for (int i = 0; i < a.Length; i++) { int d0 = a[i].r - b[i].r, d1 = a[i].g - b[i].g, d2 = a[i].b - b[i].b, d3 = alfa ? a[i].a - b[i].a : 0;
      se += d0 * d0 + d1 * d1 + d2 * d2 + d3 * d3; if (Mathf.Max(Mathf.Max(Mathf.Abs(d0), Mathf.Abs(d1)), Mathf.Max(Mathf.Abs(d2), Mathf.Abs(d3))) > 20) ruins++; }
    double mse = se / (a.Length * (alfa ? 4.0 : 3.0)); double psnr = mse <= 0 ? 99 : 10 * System.Math.Log10(65025.0 / mse); return psnr < 36 || ruins > a.Length / 100; }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play — saia do Play (LEI: nada de RenderTexture em Play)";
    var dir = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/imagens-gltf-2026-11-05/"; Directory.CreateDirectory(dir);
    var med = new StringBuilder("modelo\ttexturas\tcomprimidas\tficam\tMB_antes\tMB_depois\n"); int fotos = 0;
    foreach (var caminho in Modelos) {
      var fonte = AssetDatabase.LoadAssetAtPath<GameObject>(caminho); if (fonte == null) { med.AppendLine(caminho + "\tNÃO ACHADO"); continue; }
      string nome = Path.GetFileNameWithoutExtension(caminho);
      var inst = Object.Instantiate(fonte); inst.name = "_imgltf_tmp";
      foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
      inst.transform.position = new Vector3(0, -4000, 0);
      var rs = inst.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) { Object.DestroyImmediate(inst); continue; }
      var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
      // câmera: longe = objeto inteiro em 3/4; perto = de frente, a 1,6 m do chão (personagem: na cabeça, a 55 cm)
      float tam = b.extents.magnitude;
      var longeOlho = b.center + new Vector3(1f, 0.45f, -1f).normalized * tam * 2.1f;
      bool pessoa = caminho.Contains("/Personagens/");
      var alvoPerto = pessoa ? new Vector3(b.center.x, b.max.y - 0.13f, b.min.z) : new Vector3(b.center.x, Mathf.Min(b.min.y + 1.6f, b.center.y), b.min.z);
      var pertoOlho = alvoPerto + new Vector3(0.25f, 0.05f, -1f).normalized * (pessoa ? 0.55f : Mathf.Max(2.5f, tam * 0.2f));
      // R (05/11): também do lado +z (a 1ª rodada só via o lado -z = fundo da Mecânica e nuca do avatar)
      var longeOlhoF = b.center + new Vector3(1f, 0.45f, 1f).normalized * tam * 2.1f;
      var alvoPertoF = new Vector3(alvoPerto.x, alvoPerto.y, b.max.z);
      var pertoOlhoF = alvoPertoF + new Vector3(0.25f, 0.05f, 1f).normalized * (pessoa ? 0.55f : Mathf.Max(2.5f, tam * 0.2f));
      var poses = new[] { ("longe", longeOlho, b.center), ("perto", pertoOlho, alvoPerto), ("longeF", longeOlhoF, b.center), ("pertoF", pertoOlhoF, alvoPertoF) };
      void Fotos(string fase) { foreach (var (pn, olho, alvo) in poses) {
          var go = new GameObject("_imgltf_cam"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>();
          go.transform.position = olho; go.transform.rotation = Quaternion.LookRotation(alvo - olho, Vector3.up);
          cam.fieldOfView = 45; cam.nearClipPlane = 0.02f; cam.farClipPlane = tam * 10 + 100; cam.clearFlags = CameraClearFlags.Skybox;
          int W = 1600, H = 900; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render();
          RenderTexture.active = rt; var tx = new Texture2D(W, H, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply(); RenderTexture.active = null;
          File.WriteAllBytes(dir + nome + "_" + fase + "_" + pn + ".png", tx.EncodeToPNG()); fotos++;
          cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tx); Object.DestroyImmediate(go); } }
      Fotos("antes");
      // tipo de cada textura pelos slots dos materiais
      var uso = new Dictionary<Texture2D, Tipo>();
      foreach (var m in rs.SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct())
        foreach (var p in m.GetTexturePropertyNames()) { var t = m.GetTexture(p) as Texture2D; if (t == null) continue;
          var s = Slot(p); if (s == Tipo.Fora) continue;
          uso[t] = uso.TryGetValue(t, out var a) ? (a == s ? a : ((a == Tipo.Orm && s == Tipo.Ao) || (a == Tipo.Ao && s == Tipo.Orm) ? Tipo.Orm : Tipo.Fora)) : s; }
      var copias = new Dictionary<Texture2D, Texture2D>(); var criados = new List<Object>(); long antes = 0, depois = 0; int fora = 0; var notas = new StringBuilder();
      bool cenario = caminho.Contains("/Cenario/") || caminho.Contains("/Environment/");
      Texture2D Copia(Texture2D t, Material m) {
        if (copias.TryGetValue(t, out var c)) return c;
        var tp0 = AssetDatabase.GetAssetPath(t); bool glb = tp0.EndsWith(".glb") || tp0.EndsWith(".gltf");
        var ti = AssetImporter.GetAtPath(tp0) as TextureImporter;
        var tipo = uso.TryGetValue(t, out var tp) ? tp : Tipo.Fora; long ba = Atual(t); antes += ba;
        if (ti != null && ti.textureType == TextureImporterType.NormalMap) tipo = Tipo.Normal;
        string dado = t.isReadable ? "Read/Write (lida na CPU)" : t.filterMode == FilterMode.Point ? "filtro Point"
                    : (ti != null && (ti.textureType == TextureImporterType.SingleChannel || ti.textureType == TextureImporterType.Sprite || ti.textureType == TextureImporterType.GUI)) ? ti.textureType.ToString()
                    : NomeDados.Any(k => t.name.ToLowerInvariant().Contains(k)) ? "nome de dado" : tipo == Tipo.Fora ? "slot fora do PBR" : null;
        if (tipo == Tipo.Normal && ti != null && ti.sRGBTexture && ti.textureType != TextureImporterType.NormalMap) dado = "normal em sRGB";
        if (dado != null) { fora++; depois += ba; notas.AppendLine($"  fica: {t.name} ({dado})"); return copias[t] = null; }
        var nm = (m.name + " " + t.name).ToLowerInvariant();
        bool cor = tipo == Tipo.Cor, legivel = cor && Legivel.Any(nm.Contains), perto = Perto.Any(caminho.Contains) || Perto.Any(tp0.Contains);
        int teto = legivel ? 2048 : cor || tipo == Tipo.Normal ? 1024 : (cenario ? 512 : 1024);
        if (!glb) teto = Mathf.Min(teto, Mathf.Max(t.width, t.height)); // importador: só o formato muda (o tamanho é o do Texturas())
        float e = Mathf.Min(1f, (float)teto / Mathf.Max(t.width, t.height));
        int w = (Mathf.Max(4, Mathf.RoundToInt(t.width * e)) + 3) / 4 * 4, h = (Mathf.Max(4, Mathf.RoundToInt(t.height * e)) + 3) / 4 * 4;
        bool srgb = ti != null ? ti.sRGBTexture : cor;
        var n = Ler(t, w, h, srgb); var px = n.GetPixels32();
        // R (05/11): normal do importador em DXT5nm/RGBA guarda X no alfa (lido do Blit: R=255) — o BC5 do importador desfaz isso
        // sozinho; aqui a cópia é feita à mão, então X vai para o R antes do BC5 (senão a normal fica toda inclinada em +X)
        if (tipo == Tipo.Normal && ti != null && ti.textureType == TextureImporterType.NormalMap && t.format != TextureFormat.BC5)
          for (int i = 0; i < px.Length; i++) { px[i].r = px[i].a; px[i].b = 255; px[i].a = 255; }
        bool alfa = false; if (tipo != Tipo.Normal && (!glb || (cor && m.renderQueue >= 2450))) for (int i = 0; i < px.Length; i++) if (px[i].a < 254) { alfa = true; break; }
        var f = tipo == Tipo.Normal ? TextureFormat.BC5 : legivel ? TextureFormat.BC7 : (alfa ? TextureFormat.DXT5 : TextureFormat.DXT1);
        if (perto && (f == TextureFormat.DXT1 || f == TextureFormat.DXT5) && Mancha(n, srgb, alfa)) f = TextureFormat.BC7;
        Object.DestroyImmediate(n);
        var z = new Texture2D(w, h, TextureFormat.RGBA32, true, !srgb) { name = t.name + "_cmp", wrapMode = t.wrapMode, filterMode = t.filterMode, anisoLevel = t.anisoLevel, hideFlags = HideFlags.HideAndDontSave };
        z.SetPixels32(px); z.Apply(true, false);
        EditorUtility.CompressTexture(z, f, TextureCompressionQuality.Best); z.Apply(false, true);
        depois += Bytes(w, h, f == TextureFormat.DXT1 ? 4 : 8, true); notas.AppendLine($"  {t.name}: {t.width}x{t.height} {t.format} -> {w}x{h} {f}");
        criados.Add(z); return copias[t] = z; }
      foreach (var r in rs) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) { var m = ms[i]; if (m == null) continue;
          Material nm2 = null;
          foreach (var p in m.GetTexturePropertyNames()) { var t = m.GetTexture(p) as Texture2D; if (t == null) continue;
            var c = Copia(t, m); if (c == null) continue; if (nm2 == null) { nm2 = new Material(m) { hideFlags = HideFlags.HideAndDontSave }; criados.Add(nm2); } nm2.SetTexture(p, c); }
          if (nm2 != null) ms[i] = nm2; } r.sharedMaterials = ms; }
      Fotos("depois");
      med.AppendLine($"{nome}\t{copias.Count}\t{copias.Count - fora}\t{fora}\t{antes / 1048576f:F1}\t{depois / 1048576f:F1}"); med.Append(notas);
      Object.DestroyImmediate(inst); foreach (var o in criados) Object.DestroyImmediate(o);
      EditorUtility.UnloadUnusedAssetsImmediate(); System.GC.Collect();
    }
    File.WriteAllText(dir + "medidas.txt", med.ToString());
    return "fotos " + fotos + " em " + dir + "\n" + med;
  }
}
