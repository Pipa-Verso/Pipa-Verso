// 30/10/2026 — coleção Quebrada/Jotaz (42 peças aprovadas pelo Eduardo) no catálogo próprio do avatar ("Pode levar pro Unity").
// Dados do Blender: tools/roupas/unity/dados/<peça>_<F|M>.json (tools/roupas/exportar_unity.py) + tools/roupas/unity/pecas.json
// (nome, categoria, guarda-roupa?, preço na loja). Fase pelo ARG (sed @ARG@):
//   "tex"        copia texturas (Roupas/tex, 2048) e ícones (foto de catálogo) para AvatarProprio/ReeloWear e acerta a importação;
//   "pecas a b"  peças a..b-1 do manifesto: malha F/M (bindposes do corpo base de mesmo sexo), material URP Lit, PecaAvatar e entrada
//                no Catalogo (noCatalogo = guarda-roupa, precoLoja = Reelo Wear);
//   "conferir"   relê tudo e mede (ossos sem par, índices do recorte, malhas, texturas).
using UnityEngine; using UnityEditor; using System; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using Newtonsoft.Json.Linq; using PipaVerse.AvatarProprio;
public static class Script {
  const string T = "D:/Pipa Verse/Pipa-Verse/";
  const string Dados = T + "tools/roupas/unity/dados/";
  const string Raiz = "Assets/PipaVerse/AvatarProprio/ReeloWear";
  const string PastaPecas = "Assets/PipaVerse/Resources/AvatarProprio/Pecas/";
  const string MatRef = "b24ba1c0ae799464aa1a50097bfab469";   // material da camisa polo do catálogo (URP Lit, normal + metallic)
  static readonly string[] Mapas = { "AlbedoTransparency", "Normal", "MetallicSmoothness" };

  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: Unity em Play";
    var arg = "@ARG@".Trim().Split(' ');
    var lista = JArray.Parse(File.ReadAllText(T + "tools/roupas/unity/pecas.json"));
    foreach (var p in new[] { Raiz, Raiz + "/Malhas", Raiz + "/Materiais", Raiz + "/Texturas", Raiz + "/Icones" })
      if (!AssetDatabase.IsValidFolder(p)) AssetDatabase.CreateFolder(Path.GetDirectoryName(p).Replace('\\', '/'), Path.GetFileName(p));
    if (arg[0] == "tex") return Texturas(lista);
    if (arg[0] == "pecas") return Pecas(lista, int.Parse(arg[1]), int.Parse(arg[2]));
    if (arg[0] == "conferir") return Conferir(lista);
    return "ARG? tex | pecas a b | conferir";
  }

  static string Proj(string asset) => T + "PipaVerse-Unity63/" + asset;

  // ---------------------------------------------------------------- texturas e ícones
  static string Texturas(JArray lista) {
    var sb = new StringBuilder(); var novos = new List<string>();
    foreach (JObject p in lista) {
      string o = (string)p["objeto"];
      foreach (var m in Mapas) {
        var src = T + "Roupas/tex/" + o + "_" + m + ".png"; var dst = Raiz + "/Texturas/" + o + "_" + m + ".png";
        if (!File.Exists(src)) { sb.Append("FALTA " + src + "\n"); continue; }
        if (!File.Exists(Proj(dst)) || new FileInfo(src).Length != new FileInfo(Proj(dst)).Length) { File.Copy(src, Proj(dst), true); novos.Add(dst); }
      }
      var fsrc = T + "Roupas/fotos_catalogo/" + (string)p["foto"] + "_frente.png"; var fdst = Raiz + "/Icones/" + o + ".png";
      if (!File.Exists(fsrc)) { sb.Append("FALTA " + fsrc + "\n"); continue; }
      if (!File.Exists(Proj(fdst)) || new FileInfo(fsrc).Length != new FileInfo(Proj(fdst)).Length) { File.Copy(fsrc, Proj(fdst), true); novos.Add(fdst); }
    }
    AssetDatabase.StartAssetEditing();
    try { foreach (var a in novos) AssetDatabase.ImportAsset(a); } finally { AssetDatabase.StopAssetEditing(); }
    int acertados = 0;
    AssetDatabase.StartAssetEditing();
    try {
      foreach (var a in novos) {
        var ti = AssetImporter.GetAtPath(a) as TextureImporter; if (ti == null) { sb.Append("sem importador " + a + "\n"); continue; }
        if (a.Contains("/Icones/")) {
          // ícone de interface: sem compressão e sem streaming de mip (LEI ui-sem-streaming), 256 px
          ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.mipmapEnabled = false; ti.streamingMipmaps = false;
          ti.maxTextureSize = 256; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.alphaIsTransparency = true;
        } else {
          ti.maxTextureSize = 2048; ti.mipmapEnabled = true; ti.textureCompression = TextureImporterCompression.Compressed;
          if (a.EndsWith("_Normal.png")) ti.textureType = TextureImporterType.NormalMap;
          else { ti.textureType = TextureImporterType.Default; ti.sRGBTexture = !a.EndsWith("_MetallicSmoothness.png"); }
        }
        ti.SaveAndReimport(); acertados++;
      }
    } finally { AssetDatabase.StopAssetEditing(); }
    return $"texturas/ícones novos {novos.Count}, importação acertada {acertados}\n" + sb;
  }

  // ---------------------------------------------------------------- malhas, materiais, peças e catálogo
  static Dictionary<string, Matrix4x4> Bind(PecaAvatar basePeca, bool masc) {
    var d = new Dictionary<string, Matrix4x4>();
    var partes = masc && basePeca.partesMasculino.Count > 0 ? basePeca.partesMasculino : basePeca.partes;
    foreach (var pa in partes) {
      if (pa.malha == null) continue; var bp = pa.malha.bindposes;
      for (int i = 0; i < pa.ossos.Length && i < bp.Length; i++) if (pa.ossos[i] != null && !d.ContainsKey(pa.ossos[i])) d[pa.ossos[i]] = bp[i];
    }
    return d;
  }

  static (Mesh malha, string[] ossos, int[] esconde) Malha(string objeto, string sexo, Dictionary<string, Matrix4x4> bind, StringBuilder sb) {
    var j = JObject.Parse(File.ReadAllText(Dados + objeto + "_" + sexo + ".json"));
    var ossos = j["ossos"].ToObject<string[]>();
    var falta = ossos.Where(o => !bind.ContainsKey(o)).ToList();
    if (falta.Count > 0) throw new Exception($"{objeto}_{sexo}: ossos sem par no corpo base: {string.Join(",", falta)}");
    var pos = j["pos"].ToObject<float[][]>(); var nor = j["nor"].ToObject<float[][]>(); var uv = j["uv"].ToObject<float[][]>();
    var wi = j["wi"].ToObject<int[][]>(); var ww = j["ww"].ToObject<float[][]>(); var tris = j["tris"].ToObject<int[][]>();
    var caminho = Raiz + "/Malhas/" + objeto + "_" + sexo + ".asset";
    var m = AssetDatabase.LoadAssetAtPath<Mesh>(caminho); bool nova = m == null;
    if (nova) m = new Mesh(); else m.Clear();
    m.name = objeto + "_" + sexo;
    m.indexFormat = pos.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
    m.vertices = pos.Select(v => new Vector3(v[0], v[1], v[2])).ToArray();
    m.normals = nor.Select(v => new Vector3(v[0], v[1], v[2]).normalized).ToArray();
    m.uv = uv.Select(v => new Vector2(v[0], v[1])).ToArray();
    m.triangles = tris.SelectMany(t => t).ToArray();
    m.boneWeights = Enumerable.Range(0, pos.Length).Select(i => new BoneWeight {
      boneIndex0 = wi[i][0], weight0 = ww[i][0], boneIndex1 = wi[i][1], weight1 = ww[i][1],
      boneIndex2 = wi[i][2], weight2 = ww[i][2], boneIndex3 = wi[i][3], weight3 = ww[i][3] }).ToArray();
    m.bindposes = ossos.Select(o => bind[o]).ToArray();
    m.RecalculateTangents(); m.RecalculateBounds();
    if (nova) AssetDatabase.CreateAsset(m, caminho); else EditorUtility.SetDirty(m);
    sb.Append($"  {m.name}: {pos.Length} vért, {tris.Length} tri, {ossos.Length} ossos, recorte {j["esconde"].Count()}, caixa {m.bounds.min:F3}..{m.bounds.max:F3}\n");
    return (m, ossos, j["esconde"].ToObject<int[]>());
  }

  static Material Material(string objeto) {
    var caminho = Raiz + "/Materiais/" + objeto + ".mat";
    var refm = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(MatRef));
    var mat = AssetDatabase.LoadAssetAtPath<Material>(caminho); bool novo = mat == null;
    if (novo) mat = new Material(refm); else mat.CopyPropertiesFromMaterial(refm);
    mat.name = objeto;
    Texture2D Tx(string m) => AssetDatabase.LoadAssetAtPath<Texture2D>(Raiz + "/Texturas/" + objeto + "_" + m + ".png");
    var cor = Tx("AlbedoTransparency"); var nrm = Tx("Normal"); var met = Tx("MetallicSmoothness");
    if (!cor || !nrm || !met) throw new Exception(objeto + ": textura faltando (rode a fase tex)");
    mat.SetTexture("_BaseMap", cor); mat.SetTexture("_MainTex", cor); mat.SetTexture("_BumpMap", nrm); mat.SetTexture("_MetallicGlossMap", met);
    mat.SetColor("_BaseColor", Color.white); mat.SetColor("_Color", Color.white);
    mat.SetFloat("_Smoothness", 1f); mat.SetFloat("_GlossMapScale", 1f);   // a lisura vem do alfa do mapa (pintado no Blender)
    mat.EnableKeyword("_NORMALMAP"); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
    if (novo) AssetDatabase.CreateAsset(mat, caminho); else EditorUtility.SetDirty(mat);
    return mat;
  }

  static string Pecas(JArray lista, int a, int b) {
    var cat = AssetDatabase.LoadAssetAtPath<CatalogoAvatar>("Assets/PipaVerse/Resources/AvatarProprio/Catalogo.asset");
    var baseF = cat.Peca(MontadorAvatar.IdBaseFeminina); var baseM = cat.Peca(MontadorAvatar.IdMasculino);
    var bindF = Bind(baseF, false); var bindM = Bind(baseM, true);
    var sb = new StringBuilder($"ossos com bindpose: F {bindF.Count}, M {bindM.Count}\n");
    for (int k = a; k < b && k < lista.Count; k++) {
      var p = (JObject)lista[k]; string o = (string)p["objeto"];
      try {
        var (mf, of, ef) = Malha(o, "F", bindF, sb);
        var (mm, om, em) = Malha(o, "M", bindM, sb);
        var mat = Material(o);
        string id = "ReeloWear/" + o, caminho = PastaPecas + "ReeloWear_" + o + ".asset";
        var peca = AssetDatabase.LoadAssetAtPath<PecaAvatar>(caminho); bool nova = peca == null;
        if (nova) peca = ScriptableObject.CreateInstance<PecaAvatar>();
        peca.name = "ReeloWear_" + o; peca.id = id; peca.nome = (string)p["nome"]; peca.tipo = TipoPeca.Roupa; peca.categoria = (string)p["categoria"];
        peca.icone = AssetDatabase.LoadAssetAtPath<Texture2D>(Raiz + "/Icones/" + o + ".png");
        peca.partes = new List<ParteMalha> { new ParteMalha { malha = mf, material = mat, ossos = of, ossoRaiz = "Hips", papel = "roupa" } };
        peca.partesMasculino = new List<ParteMalha> { new ParteMalha { malha = mm, material = mat, ossos = om, ossoRaiz = "Hips", papel = "roupa" } };
        peca.escondeBase = ef; peca.escondeBaseMasculino = em; peca.ossosExtras = new List<OssoExtra>();
        peca.modoCabeloChapeu = peca.categoria == "Hat" ? 1 : 0;   // boné: achata o cabelo (como os bonés do catálogo)
        peca.publico = PublicoPeca.Masculino;   // 31/10/2026: aba Masculino da loja e do guarda-roupa
        if (nova) AssetDatabase.CreateAsset(peca, caminho); else EditorUtility.SetDirty(peca);
        var e = cat.entradas.Find(x => x.id == id);
        if (e == null) { e = new EntradaCatalogo(); cat.entradas.Add(e); }
        e.id = id; e.nome = peca.nome; e.tipo = TipoPeca.Roupa; e.categoria = peca.categoria; e.caminho = "AvatarProprio/Pecas/ReeloWear_" + o;
        e.icone = peca.icone; e.noCatalogo = (bool)p["guarda"]; e.precoLoja = (int)p["preco"]; e.publico = PublicoPeca.Masculino;
        sb.Append($"{o}: {peca.categoria}, guarda-roupa {e.noCatalogo}, loja {e.precoLoja} RC\n");
      } catch (Exception ex) { sb.Append("FALHOU " + o + ": " + ex.Message + "\n"); }
    }
    EditorUtility.SetDirty(cat);
    AssetDatabase.SaveAssets();
    EditorUtility.UnloadUnusedAssetsImmediate();
    return sb.ToString();
  }

  // ---------------------------------------------------------------- conferência
  static string Conferir(JArray lista) {
    var cat = AssetDatabase.LoadAssetAtPath<CatalogoAvatar>("Assets/PipaVerse/Resources/AvatarProprio/Catalogo.asset");
    var sb = new StringBuilder();
    var baseF = cat.Peca(MontadorAvatar.IdBaseFeminina); var baseM = cat.Peca(MontadorAvatar.IdMasculino);
    int[] TrisPorParte(PecaAvatar b, bool masc) => (masc && b.partesMasculino.Count > 0 ? b.partesMasculino : b.partes).Select(x => x.malha ? x.malha.triangles.Length / 3 : 0).ToArray();
    var tf = TrisPorParte(baseF, false); var tm = TrisPorParte(baseM, true);
    sb.Append("corpo F tri/parte: " + string.Join(",", tf) + "\ncorpo M tri/parte: " + string.Join(",", tm) + "\n");
    int ok = 0, loja = 0, guarda = 0;
    foreach (JObject p in lista) {
      string o = (string)p["objeto"], id = "ReeloWear/" + o;
      var e = cat.Entrada(id); var peca = e != null ? AssetDatabase.LoadAssetAtPath<PecaAvatar>(PastaPecas + "ReeloWear_" + o + ".asset") : null;
      if (peca == null) { sb.Append("SEM PEÇA " + id + "\n"); continue; }
      var erros = new List<string>();
      // 31/10/2026: material, texturas e ícone pelas DEPENDÊNCIAS do arquivo (não carrega textura em massa — LEI)
      var deps = new HashSet<string>(AssetDatabase.GetDependencies(PastaPecas + "ReeloWear_" + o + ".asset", true));
      if (!deps.Contains(Raiz + "/Materiais/" + o + ".mat")) erros.Add("sem material");
      foreach (var m in Mapas) if (!deps.Contains(Raiz + "/Texturas/" + o + "_" + m + ".png")) erros.Add("sem " + m);
      if (!deps.Contains(Raiz + "/Icones/" + o + ".png")) erros.Add("sem ícone");
      if (e.publico != PublicoPeca.Masculino || peca.publico != PublicoPeca.Masculino) erros.Add("público ≠ Masculino");
      foreach (var (lp, esc, tri) in new[] { (peca.partes, peca.escondeBase, tf), (peca.partesMasculino, peca.escondeBaseMasculino, tm) }) {
        var pa = lp[0];
        if (!pa.malha) erros.Add("malha nula");
        else {
          if (pa.malha.bindposes.Length != pa.ossos.Length) erros.Add("bindposes≠ossos");
          var bw = pa.malha.boneWeights; if (bw.Any(w => Mathf.Abs(w.weight0 + w.weight1 + w.weight2 + w.weight3 - 1f) > 0.01f)) erros.Add("peso≠1");
        }
        foreach (var k in esc) { int parte = k / 1000000, t = k % 1000000; if (parte >= tri.Length || t >= tri[parte]) { erros.Add("recorte fora " + k); break; } }
      }
      if (e.precoLoja > 0) loja++; if (e.noCatalogo) guarda++;
      if (erros.Count == 0) ok++; else sb.Append(o + ": " + string.Join("; ", erros) + "\n");
    }
    return $"peças ok {ok}/{lista.Count}; na loja {loja}; no guarda-roupa {guarda}; entradas no catálogo {cat.entradas.Count}\n" + sb;
  }
}
