// 20/10/2026 (LEI do Eduardo: "todo .glb passa no otimiza_glb" + "otimizar antes de compilar").
// O otimiza_glb.cs só troca materiais da cena e dos prefabs; os .glb carregados por Resources.Load (poses da loja de pipas:
// Resources/Lojas/segurar_<nome>_na_mao.glb) entravam no build INTEIROS: texturas do glTFast sem compressão e malhas cruas
// (o feixe da amarração tem 138 mil vértices, 46 voltas de fio). Para cada .glb dentro de uma pasta Resources:
//  - texturas → PNG em Assets/PipaVerse/TexturasGlb/<hash>.png (o mesmo esquema/arquivo do otimiza_glb), lado ≤ 1024,
//    cor em DXT1/DXT5, dados lineares (normal) em BC7, mips + streaming de mip;
//  - materiais "_compr" (cópia do material do glTFast com as texturas novas);
//  - malha com mais de LIMITE_V vértices simplificada (UnityMeshSimplifier, MIT) na qualidade Q, com a curvatura preservada;
//  - muitas peças com o mesmo material (os 90 nós da rabiola) → uma malha por material (menos draw calls, mesmo desenho);
//  - todas as malhas copiadas para .asset (o prefab NÃO aponta para o .glb, que então não entra no build);
//  - grava Resources/.../<nome>.prefab com a MESMA hierarquia/transform da raiz do glb (o JogoCenasLoja carrega pelo mesmo nome)
//    e move o .glb para <pasta acima de Resources>/FonteGlb/ (fora do Resources: Resources.Load acha só o prefab).
// Prints antes × depois (a 1,5 m e de perto) em tools/loja/otimiza_prints/.
// ARG: "medir" = só mede (todos);
// (3º campo opcional = prefixo do nome do .glb; padrão "segurar_". Ex.: "teste:0.3:Pipa_Rasgada") "teste:Q" = mede, simplifica em memória e tira os prints, sem gravar nada; "fazer:Q" = grava.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.IO;
using UnityMeshSimplifier; using UnityEngine.Profiling;
public static class Script {
  const string ARG = "@ARG@";
  const int MAX = 1024, LIMITE_V = 20000, JUNTAR_ACIMA = 8;
  const string PRINTS = "D:/Pipa Verse/Pipa-Verse/tools/loja/otimiza_prints";
  static List<string> DBG = new List<string>();
  const string COMUM = "Assets/PipaVerse/TexturasGlb";

  static long MemTex(IEnumerable<Texture> ts) => ts.Where(t => t).Distinct().Sum(t => Profiler.GetRuntimeMemorySizeLong(t));
  static long MemMesh(IEnumerable<Mesh> ms) => ms.Where(m => m).Distinct().Sum(m => Profiler.GetRuntimeMemorySizeLong(m));
  static IEnumerable<Mesh> Malhas(GameObject g) => g.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh).Concat(g.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(r => r.sharedMesh)).Where(m => m);
  static int Verts(GameObject g) => Malhas(g).Sum(m => m.vertexCount);
  static int Tris(GameObject g) => Malhas(g).Sum(m => (int)m.triangles.Length / 3);
  static IEnumerable<Texture> Texs(GameObject g) => g.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m)
      .SelectMany(m => m.GetTexturePropertyNames().Select(p => m.GetTexture(p))).Where(t => t);

  static GameObject Instanciar(GameObject src, UnityEngine.SceneManagement.Scene sc) {
    var g = (GameObject)PrefabUtility.InstantiatePrefab(src, sc);
    try { PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); } catch { }
    return g;
  }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var cenaAb = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); bool sujaAntes = cenaAb.isDirty;
    var modo = ARG.Split(':')[0]; float Q = ARG.Contains(":") ? float.Parse(ARG.Split(':')[1], System.Globalization.CultureInfo.InvariantCulture) : 1f;
    bool gravar = modo == "fazer", fotos = modo != "medir"; var FILTRO = ARG.Split(':').Length > 2 ? ARG.Split(':')[2] : (modo == "medir" ? "" : "segurar_");
    var glbs = AssetDatabase.FindAssets("", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath)
      .Where(p => p.EndsWith(".glb", System.StringComparison.OrdinalIgnoreCase) && p.Contains("/Resources/") && Path.GetFileName(p).StartsWith(FILTRO)).Distinct().OrderBy(p => p).ToList();
    var log = new List<string> { $"{glbs.Count} .glb em Resources" };
    if (fotos) Directory.CreateDirectory(PRINTS);
    var ps = EditorSceneManager.NewPreviewScene();
    var texNova = new Dictionary<Texture, string>(); var pngs = new List<(string arq, bool srgb, TextureWrapMode wrap, bool alfa)>();
    if (gravar && !AssetDatabase.IsValidFolder(COMUM)) AssetDatabase.CreateFolder("Assets/PipaVerse", "TexturasGlb");
    try {
      foreach (var glb in glbs) {
        var nome = Path.GetFileNameWithoutExtension(glb); var src = AssetDatabase.LoadAssetAtPath<GameObject>(glb);
        if (!src) { log.Add(nome + ": sem GameObject"); continue; }
        long disco = new FileInfo(Path.GetFullPath(glb)).Length;
        var antes = Instanciar(src, ps);
        int vA = Verts(antes), tA = Tris(antes), rA = antes.GetComponentsInChildren<Renderer>(true).Length;
        long texA = MemTex(Texs(antes)), meshA = MemMesh(Malhas(antes));
        var texInfo = string.Join(",", Texs(antes).Distinct().OfType<Texture2D>().Select(t => $"{t.name}{t.width}x{t.height}{t.format}"));
        string linha = $"{nome}: ANTES disco {disco / 1048576f:0.00} MB, {vA} vért/{tA} tri, {rA} renderers, malha {meshA / 1048576f:0.00} MB, texturas {texA / 1048576f:0.00} MB [{texInfo}]";
        if (modo == "medir") { log.Add(linha); Object.DestroyImmediate(antes); continue; }

        var depois = Instanciar(src, ps);
        // texturas e materiais
        var mats = depois.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().ToList();
        var troca = new Dictionary<Material, Material>();
        foreach (var m in mats) {
          var c = new Material(m) { name = m.name + "_compr", enableInstancing = true };
          foreach (var p in c.GetTexturePropertyNames()) {
            var tx = c.GetTexture(p) as Texture2D; if (!tx) continue;
            if (!texNova.TryGetValue(tx, out var arq)) {
              bool srgb = tx.isDataSRGB; int w = Mathf.Min(MAX, tx.width), h = Mathf.Max(4, Mathf.RoundToInt(tx.height * (w / (float)tx.width)));
              var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
              Graphics.Blit(tx, rt); var ant = RenderTexture.active; RenderTexture.active = rt;
              var cp = new Texture2D(w, h, TextureFormat.RGBA32, false, !srgb); cp.ReadPixels(new Rect(0, 0, w, h), 0, 0); cp.Apply(); RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt);
              bool alfa = false; var px = cp.GetPixels32(); for (int k = 0; k < px.Length; k += 7) if (px[k].a < 250) { alfa = true; break; }
              var hash = Hash128.Compute(cp.GetRawTextureData()); hash.Append(srgb ? 1 : 0); hash.Append((int)tx.wrapMode);
              arq = $"{COMUM}/{hash}.png";
              if (gravar && !File.Exists(Path.GetFullPath(arq))) { File.WriteAllBytes(Path.GetFullPath(arq), cp.EncodeToPNG()); pngs.Add((arq, srgb, tx.wrapMode, alfa)); }
              Object.DestroyImmediate(cp); texNova[tx] = arq;
            }
          }
          troca[m] = c;
        }
        // juntar peças do mesmo material (rabiola: 90 nós)
        var rends = depois.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.GetComponent<MeshFilter>() && r.GetComponent<MeshFilter>().sharedMesh).ToList();
        var malhasNovas = new List<Mesh>();
        if (rends.Count > JUNTAR_ACIMA) {
          var novosJ = new List<GameObject>(); var raiz = depois.transform; var w2l = raiz.worldToLocalMatrix;
          foreach (var grupo in rends.SelectMany(r => Enumerable.Range(0, r.sharedMaterials.Length).Select(i => (r, i))).Where(x => x.i < x.r.GetComponent<MeshFilter>().sharedMesh.subMeshCount).GroupBy(x => x.r.sharedMaterials[x.i])) {
            if (grupo.Key == null) continue;
            var ci = grupo.Select(x => new CombineInstance { mesh = x.r.GetComponent<MeshFilter>().sharedMesh, subMeshIndex = x.i, transform = w2l * x.r.transform.localToWorldMatrix }).ToArray();
            int nv = ci.Sum(c => c.mesh.vertexCount);
            var mj = new Mesh { name = nome + "_" + grupo.Key.name, indexFormat = nv > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; mj.CombineMeshes(ci, true, true);
            // cópia de um nó (fica na cena de prévia, nunca na cena aberta), sem filhos, na origem da raiz
            var g = Object.Instantiate(grupo.First().r.gameObject, raiz, false); g.name = "junto_" + grupo.Key.name;
            for (int k2 = g.transform.childCount - 1; k2 >= 0; k2--) Object.DestroyImmediate(g.transform.GetChild(k2).gameObject);
            g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; g.transform.localScale = Vector3.one;
            g.GetComponent<MeshFilter>().sharedMesh = mj; g.GetComponent<MeshRenderer>().sharedMaterials = new[] { grupo.Key }; malhasNovas.Add(mj); novosJ.Add(g);
          }
          foreach (var r in rends) if (r && !novosJ.Contains(r.gameObject)) Object.DestroyImmediate(r.gameObject);
        }
        // simplificar as malhas grandes e copiar todas (o prefab não aponta para o .glb)
        var simpl = new List<string>();
        foreach (var f in depois.GetComponentsInChildren<MeshFilter>(true)) {
          var orig = f.sharedMesh; if (!orig) continue; Mesh nova;
          if (orig.vertexCount > LIMITE_V && Q < 1f) {
            var s = new MeshSimplifier { SimplificationOptions = new SimplificationOptions { PreserveBorderEdges = true, PreserveUVSeamEdges = false, PreserveUVFoldoverEdges = true,
              PreserveSurfaceCurvature = true, EnableSmartLink = true, VertexLinkDistance = 0.000001, MaxIterationCount = 100, Agressiveness = 7.0, ManualUVComponentCount = false, UVComponentCount = 2 } };
            s.Initialize(orig); s.SimplifyMesh(Q); nova = s.ToMesh(); nova.RecalculateBounds();
            simpl.Add($"{orig.name} {orig.vertexCount}→{nova.vertexCount}");
          } else if (malhasNovas.Contains(orig)) nova = orig; else nova = Object.Instantiate(orig);
          nova.name = orig.name; f.sharedMesh = nova; if (!malhasNovas.Contains(nova)) malhasNovas.Add(nova);
        }
        foreach (var sk in depois.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
          var orig = sk.sharedMesh; if (!orig) continue; var nova = Object.Instantiate(orig); nova.name = orig.name;   // sem simplificar: bindposes e pesos intactos
          sk.sharedMesh = nova; malhasNovas.Add(nova); }
        foreach (var r in depois.GetComponentsInChildren<Renderer>(true)) r.sharedMaterials = r.sharedMaterials.Select(m => m && troca.TryGetValue(m, out var n) ? n : m).ToArray();
        int vD = Verts(depois), tD = Tris(depois), rD = depois.GetComponentsInChildren<Renderer>(true).Length;
        long meshD = MemMesh(malhasNovas);
        linha += $" | DEPOIS {vD} vért/{tD} tri, {rD} renderers, malha {meshD / 1048576f:0.00} MB" + (simpl.Count > 0 ? " (" + string.Join("; ", simpl) + ")" : "");


        if (gravar) {
          // texturas: importar as novas com compressão, e ligar nos materiais
          if (pngs.Count > 0) {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var (arq, srgb, wrap, alfa) in pngs) {
              var ti = (TextureImporter)AssetImporter.GetAtPath(arq); if (ti == null) continue;
              ti.textureType = TextureImporterType.Default; ti.sRGBTexture = srgb; ti.mipmapEnabled = true; ti.streamingMipmaps = true;
              ti.maxTextureSize = MAX; ti.compressionQuality = 50; ti.anisoLevel = 4; ti.isReadable = false;
              ti.textureCompression = srgb ? TextureImporterCompression.Compressed : TextureImporterCompression.CompressedHQ;   // cor DXT1/5; normal/dados BC7
              ti.alphaSource = alfa ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; ti.alphaIsTransparency = alfa;
              ti.wrapMode = wrap; ti.filterMode = FilterMode.Trilinear; ti.SaveAndReimport(); }
            pngs.Clear();
          }
          var dirR = Path.GetDirectoryName(glb).Replace('\\', '/');
          var baseDir = dirR.Substring(0, dirR.IndexOf("/Resources")); var sub = dirR.Substring(dirR.IndexOf("/Resources") + "/Resources".Length).Trim('/');
          var pastaOt = CriarPasta(baseDir + "/Otimizado/" + nome);
          foreach (var c in troca.Values) {
            foreach (var p in c.GetTexturePropertyNames()) { var tx = c.GetTexture(p); if (tx && texNova.TryGetValue(tx, out var arq)) c.SetTexture(p, AssetDatabase.LoadAssetAtPath<Texture2D>(arq)); }
            var arqM = $"{pastaOt}/{Seguro(c.name)}.mat"; if (AssetDatabase.LoadAssetAtPath<Material>(arqM)) AssetDatabase.DeleteAsset(arqM); AssetDatabase.CreateAsset(c, arqM); }
          int k = 0;
          foreach (var m in malhasNovas) { m.UploadMeshData(false); var arqMs = $"{pastaOt}/{Seguro(m.name)}_{k++}.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(arqMs)) AssetDatabase.DeleteAsset(arqMs); AssetDatabase.CreateAsset(m, arqMs); }
          var fonte = CriarPasta(baseDir + "/FonteGlb" + (sub.Length > 0 ? "/" + sub : ""));
          var destGlb = fonte + "/" + Path.GetFileName(glb);
          if (AssetDatabase.LoadMainAssetAtPath(destGlb)) AssetDatabase.DeleteAsset(destGlb);
          var err = AssetDatabase.MoveAsset(glb, destGlb); if (!string.IsNullOrEmpty(err)) { linha += " ERRO ao mover: " + err; }
          depois.name = nome;
          PrefabUtility.SaveAsPrefabAsset(depois, dirR + "/" + nome + ".prefab", out bool ok);
          var pf = AssetDatabase.LoadAssetAtPath<GameObject>(dirR + "/" + nome + ".prefab");
          long texD = MemTex(Texs(pf));
          linha += $", texturas {texD / 1048576f:0.00} MB [{string.Join(",", Texs(pf).Distinct().OfType<Texture2D>().Select(t => $"{t.width}x{t.height}{t.format}"))}]; prefab {(ok ? "gravado" : "FALHOU")}; glb → {destGlb}";
          var depsGlb = AssetDatabase.GetDependencies(dirR + "/" + nome + ".prefab", true).Where(d => d.EndsWith(".glb")).ToList();
          if (depsGlb.Count > 0) linha += " AVISO: prefab ainda depende de " + string.Join(",", depsGlb);
        }
        if (fotos) Fotos(nome, antes, gravar ? AssetDatabase.LoadAssetAtPath<GameObject>(Path.ChangeExtension(glb, ".prefab")) : depois);
        log.Add(linha);
        Object.DestroyImmediate(antes); if (depois) Object.DestroyImmediate(depois);
      }
    } finally { EditorSceneManager.ClosePreviewScene(ps); }
    if (gravar) AssetDatabase.SaveAssets();
    log.AddRange(DBG.Take(4)); DBG.Clear(); log.Add($"cena aberta suja antes={sujaAntes} depois={cenaAb.isDirty}");
    return string.Join("\n", log);
  }

  static string Seguro(string s) => new string(s.Select(ch => char.IsLetterOrDigit(ch) || ch == '_' ? ch : '_').ToArray());
  static string CriarPasta(string p) {
    var partes = p.Split('/'); var cur = partes[0];
    for (int i = 1; i < partes.Length; i++) { var nx = cur + "/" + partes[i]; if (!AssetDatabase.IsValidFolder(nx)) AssetDatabase.CreateFolder(cur, partes[i]); cur = nx; }
    return cur;
  }

  // prints lado a lado: antes | depois, a 1,5 m (FOV 50, como a câmera de 3ª pessoa) e de perto (o objeto enchendo o quadro)
  static void Fotos(string nome, GameObject antes, GameObject depois) {
    var escala = 1f;
    var ta = Resources.Load<TextAsset>(nome); if (ta) { var mt = System.Text.RegularExpressions.Regex.Match(ta.text, "\"escala\"\\s*:\\s*([0-9.eE+-]+)"); if (mt.Success) escala = float.Parse(mt.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture); }
    const int L = 768;
    var quadros = new List<Texture2D>();
    foreach (var (dist, tag) in new[] { (1.5f, "1_5m"), (-1f, "perto") }) {
      foreach (var g in new[] { antes, depois }) {
        var pr = new PreviewRenderUtility();
        try {
          // desenha cada malha direto (DrawMesh), na escala do jogo e centrada na origem; nada é instanciado
          var mfs = g.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh && f.GetComponent<Renderer>()).Select(f => (mesh: f.sharedMesh, tr: f.transform, mats: f.GetComponent<Renderer>().sharedMaterials))
            .Concat(g.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh).Select(r => (mesh: r.sharedMesh, tr: r.transform, mats: r.sharedMaterials))).ToList();
          var raizInv = g.transform.worldToLocalMatrix; var esc = Matrix4x4.Scale(Vector3.one * escala);
          // enquadramento pelos vértices de verdade; "perto" = só a peça com mais vértices (o feixe), enchendo o quadro
          var b = new Bounds(); bool primeiro = true;
          var alvo = dist > 0 ? mfs : mfs.OrderByDescending(f => f.mesh.vertexCount).Take(1).ToList();
          foreach (var f in alvo) { var m = esc * raizInv * f.tr.localToWorldMatrix;
            foreach (var v in f.mesh.vertices) { var pnt = m.MultiplyPoint3x4(v); if (primeiro) { b = new Bounds(pnt, Vector3.zero); primeiro = false; } else b.Encapsulate(pnt); } }
          var centro = Matrix4x4.Translate(-b.center);
          pr.camera.fieldOfView = 50f; pr.camera.nearClipPlane = 0.005f; pr.camera.farClipPlane = 20f;
          pr.lights[0].intensity = 1.2f; pr.lights[0].transform.rotation = Quaternion.Euler(35f, 150f, 0f);
          pr.lights[1].intensity = 0.6f; pr.lights[1].transform.rotation = Quaternion.Euler(340f, 210f, 0f); pr.ambientColor = new Color(0.45f, 0.45f, 0.45f);
          float d = dist > 0 ? dist : b.extents.magnitude / Mathf.Tan(25f * Mathf.Deg2Rad) * 0.75f;
          var olhar = Quaternion.Euler(20f, 210f, 0f);
          pr.camera.transform.position = -(olhar * Vector3.forward * d); pr.camera.transform.rotation = olhar;
          pr.BeginStaticPreview(new Rect(0, 0, L, L)); pr.camera.clearFlags = CameraClearFlags.SolidColor; pr.camera.backgroundColor = new Color(0.62f, 0.7f, 0.78f);
          foreach (var f in mfs) { var ms = f.mats; var m = centro * esc * raizInv * f.tr.localToWorldMatrix;
            for (int sm = 0; sm < f.mesh.subMeshCount && sm < ms.Length; sm++) if (ms[sm]) pr.DrawMesh(f.mesh, m, ms[sm], sm); }
          pr.Render(true, true); var t = pr.EndStaticPreview();
          var r2 = new Texture2D(L, L, TextureFormat.RGBA32, false); var cs = new Color[L * L];
          for (int y = 0; y < L; y++) for (int x = 0; x < L; x++) cs[y * L + x] = t.GetPixelBilinear((x + 0.5f) / L, (y + 0.5f) / L);
          r2.SetPixels(cs); r2.Apply(); quadros.Add(r2); Object.DestroyImmediate(t);
        } finally { pr.Cleanup(); }
      }
    }
    // 2×2: linha de cima 1,5 m (antes | depois), linha de baixo de perto (antes | depois)
    var fim = new Texture2D(L * 2 + 8, L * 2 + 8, TextureFormat.RGBA32, false); var branco = Enumerable.Repeat(Color.white, fim.width * fim.height).ToArray(); fim.SetPixels(branco);
    for (int i = 0; i < 4; i++) { int cx = (i % 2) * (L + 8), cy = (i < 2 ? L + 8 : 0); fim.SetPixels(cx, cy, L, L, quadros[i].GetPixels()); Object.DestroyImmediate(quadros[i]); }
    fim.Apply(); File.WriteAllBytes($"{PRINTS}/{nome}.png", fim.EncodeToPNG()); Object.DestroyImmediate(fim);
  }
}
