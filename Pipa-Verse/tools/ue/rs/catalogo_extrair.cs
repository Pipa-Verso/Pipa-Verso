// 13/10/2026 — Fase 1 do SDK próprio: extrai o catálogo Genies peça por peça para assets nossos (PipaVerse.AvatarProprio).
// Roda em Play (precisa do SDK só aqui, no editor). Modo em tools/ue/catalogo_modo.txt: "teste" (base + 1 camisa + 1 cabelo)
// ou "tudo". Progresso em tools/ue/catalogo_extrair.txt. Avatar de trabalho escondido em y=-500.
using UnityEngine; using UnityEditor; using System; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
using Unity.Collections; using Cysharp.Threading.Tasks; using Genies.Sdk; using PipaVerse.AvatarProprio;
public static class Script {
  const string Proj = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/";
  const string Saida = "D:/Pipa Verse/Pipa-Verse/tools/ue/catalogo_extrair.txt";
  // modo "baixo" (13/10): a qualidade BAIXA que os moradores/motoristas usavam no Genies, num catálogo à parte
  static string Dados = "Assets/PipaVerse/AvatarProprio";
  static string Res = "Assets/PipaVerse/Resources/AvatarProprio";
  static string ResRel = "AvatarProprio";
  static AvatarLods LodAlvo = AvatarLods.High;
  const string IdBase = "AvatarBase/recmDqoKYpEG1TQV";
  const string Semente = "{\"JsonVersion\":\"2-0-0\",\"equippedAssetIds\":[\"AvatarBase/recmDqoKYpEG1TQV\",\"AvatarEyes/recmDYzqDfy87Fwx\"],\"colors\":{},\"bodyAttributes\":{},\"equippedTattooIds\":{}}";
  static StringBuilder log; static bool rodando;

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (rodando) return "já rodando";
    var modo = File.Exists(Proj + "../tools/ue/catalogo_modo.txt") ? File.ReadAllText(Proj + "../tools/ue/catalogo_modo.txt").Trim() : "teste";
    log = new StringBuilder(); rodando = true;
    catalogo = null; texSalvas.Clear(); transparente = null;
    if (modo == "baixo") { Dados = "Assets/PipaVerse/AvatarProprio/Baixo"; Res = "Assets/PipaVerse/Resources/AvatarProprio/Baixo"; ResRel = "AvatarProprio/Baixo"; LodAlvo = AvatarLods.Low; }
    else { Dados = "Assets/PipaVerse/AvatarProprio"; Res = "Assets/PipaVerse/Resources/AvatarProprio"; ResRel = "AvatarProprio"; LodAlvo = AvatarLods.High; }
    Rodar(modo).Forget(); return "iniciado modo " + modo;
  }
  static void L(string s) { log.Append(DateTime.Now.ToString("HH:mm:ss ") + s + "\n"); try { File.WriteAllText(Saida, log.ToString()); } catch { } }

  // ---------- foto da malha do avatar num instante ----------
  class Foto { public SkinnedMeshRenderer r; public Mesh malha; public Material[] mats; public string[] sig; public string[] ossos; public Transform[] tr; public Matrix4x4[] bind; public Matrix4x4 mr; public string raiz; public List<string> defIds; }
  static SkinnedMeshRenderer Smr(ManagedAvatar a) => a?.Root == null ? null : a.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh).OrderByDescending(r => r.sharedMesh.vertexCount).FirstOrDefault();
  static string Sig(Material m) {
    if (!m) return "-";
    var sb = new StringBuilder(m.shader.name);
    foreach (var p in m.GetTexturePropertyNames().OrderBy(x => x)) { var t = m.GetTexture(p); if (t && !(t is RenderTexture)) sb.Append("|" + t.name); }
    return sb.ToString();
  }
  static Foto Tirar(ManagedAvatar a) {
    var r = Smr(a);
    var f = new Foto { r = r, malha = UnityEngine.Object.Instantiate(r.sharedMesh), mats = r.sharedMaterials.ToArray(), tr = r.bones.ToArray(), mr = r.transform.localToWorldMatrix, raiz = r.rootBone ? r.rootBone.name : null };
    f.sig = f.mats.Select(Sig).ToArray(); f.ossos = f.tr.Select(b => b ? b.name : null).ToArray(); f.bind = f.malha.bindposes;
    try { f.defIds = Newtonsoft.Json.Linq.JObject.Parse(a.GetDefinition())["equippedAssetIds"].Select(x => (string)x).ToList(); } catch { f.defIds = new List<string>(); }
    return f;
  }
  static async UniTask<bool> EsperarNova(ManagedAvatar a, Mesh antes, float limite = 40f) {
    float t = 0, estavel = 0; Mesh ultima = null;
    while (t < limite) {
      await UniTask.Yield(); t += Time.unscaledDeltaTime;
      var r = Smr(a); var m = r ? r.sharedMesh : null;
      if (m == null || m == antes) { estavel = 0; continue; }
      if (m != ultima) { ultima = m; estavel = 0; continue; }
      estavel += Time.unscaledDeltaTime; if (estavel > 1.5f) return true;
    }
    return false;
  }

  // ---------- chaves de triângulo (para saber o que a roupa apagou do corpo) ----------
  struct ChaveTri : IEquatable<ChaveTri> { public Vector3Int a, b, c;
    public bool Equals(ChaveTri o) => a == o.a && b == o.b && c == o.c; public override int GetHashCode() => a.GetHashCode() * 486187739 ^ b.GetHashCode() * 16777619 ^ c.GetHashCode(); }
  static Vector3Int Q(Vector3 v) => new Vector3Int(Mathf.RoundToInt(v.x * 20000f), Mathf.RoundToInt(v.y * 20000f), Mathf.RoundToInt(v.z * 20000f));
  static ChaveTri Chave(Vector3[] v, int i0, int i1, int i2) {
    var a = Q(v[i0]); var b = Q(v[i1]); var c = Q(v[i2]);
    // gira para começar no menor (mesma orientação)
    int Cmp(Vector3Int x, Vector3Int y) => x.x != y.x ? x.x.CompareTo(y.x) : x.y != y.y ? x.y.CompareTo(y.y) : x.z.CompareTo(y.z);
    if (Cmp(b, a) < 0 && Cmp(b, c) < 0) return new ChaveTri { a = b, b = c, c = a };
    if (Cmp(c, a) < 0 && Cmp(c, b) < 0) return new ChaveTri { a = c, b = a, c = b };
    return new ChaveTri { a = a, b = b, c = c };
  }
  static List<ChaveTri> Chaves(Mesh m, int sub) { var v = m.vertices; var t = m.GetTriangles(sub); var l = new List<ChaveTri>(t.Length / 3); for (int i = 0; i < t.Length; i += 3) l.Add(Chave(v, t[i], t[i + 1], t[i + 2])); return l; }

  // ---------- recorte de uma parte da malha única ----------
  static Mesh Recortar(Mesh m, int sub, string[] nomesOssos, Matrix4x4[] bind, out string[] ossosUsados) {
    var tri = m.GetTriangles(sub);
    var mapa = new Dictionary<int, int>(); var ordem = new List<int>();
    foreach (var i in tri) if (!mapa.ContainsKey(i)) { mapa[i] = ordem.Count; ordem.Add(i); }
    var nova = new Mesh { name = m.name };
    if (ordem.Count > 65000) nova.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
    T[] Sub<T>(T[] src) => src == null || src.Length != m.vertexCount ? null : ordem.Select(i => src[i]).ToArray();
    nova.vertices = Sub(m.vertices);
    var n = Sub(m.normals); if (n != null) nova.normals = n;
    var tg = Sub(m.tangents); if (tg != null) nova.tangents = tg;
    var cor = Sub(m.colors32); if (cor != null) nova.colors32 = cor;
    for (int ch = 0; ch < 8; ch++) {
      if (!m.HasVertexAttribute((UnityEngine.Rendering.VertexAttribute)((int)UnityEngine.Rendering.VertexAttribute.TexCoord0 + ch))) continue;
      var uv = new List<Vector4>(); m.GetUVs(ch, uv); nova.SetUVs(ch, ordem.Select(i => uv[i]).ToList());
    }
    // pesos: todos os ossos de cada vértice (não só 4)
    var bpv = m.GetBonesPerVertex(); var pesos = m.GetAllBoneWeights();
    var inicio = new int[m.vertexCount]; int acc = 0; for (int i = 0; i < m.vertexCount; i++) { inicio[i] = acc; acc += bpv[i]; }
    var mapaOsso = new Dictionary<int, int>(); var listaOssos = new List<int>();
    var nb = new NativeArray<byte>(ordem.Count, Allocator.Temp); var lw = new List<BoneWeight1>();
    for (int k = 0; k < ordem.Count; k++) {
      int vi = ordem[k]; nb[k] = bpv[vi];
      for (int j = 0; j < bpv[vi]; j++) { var w = pesos[inicio[vi] + j]; if (!mapaOsso.TryGetValue(w.boneIndex, out var ni)) { ni = listaOssos.Count; mapaOsso[w.boneIndex] = ni; listaOssos.Add(w.boneIndex); } lw.Add(new BoneWeight1 { boneIndex = ni, weight = w.weight }); }
    }
    var nw = new NativeArray<BoneWeight1>(lw.ToArray(), Allocator.Temp);
    nova.SetBoneWeights(nb, nw); nb.Dispose(); nw.Dispose();
    nova.bindposes = listaOssos.Select(i => bind[i]).ToArray();
    ossosUsados = listaOssos.Select(i => nomesOssos[i]).ToArray();
    nova.SetTriangles(tri.Select(i => mapa[i]).ToArray(), 0, true);
    // blendshapes (expressões): só os que mexem nesta parte
    var dv = new Vector3[m.vertexCount]; var dn = new Vector3[m.vertexCount]; var dt = new Vector3[m.vertexCount];
    for (int s = 0; s < m.blendShapeCount; s++) {
      int frames = m.GetBlendShapeFrameCount(s); bool usa = false;
      for (int f = 0; f < frames && !usa; f++) { m.GetBlendShapeFrameVertices(s, f, dv, dn, dt); foreach (var i in ordem) if (dv[i].sqrMagnitude > 1e-12f) { usa = true; break; } }
      if (!usa) continue;
      for (int f = 0; f < frames; f++) { m.GetBlendShapeFrameVertices(s, f, dv, dn, dt); nova.AddBlendShapeFrame(m.GetBlendShapeName(s), m.GetBlendShapeFrameWeight(s, f), ordem.Select(i => dv[i]).ToArray(), ordem.Select(i => dn[i]).ToArray(), ordem.Select(i => dt[i]).ToArray()); }
    }
    nova.RecalculateBounds();
    return nova;
  }

  // ---------- texturas (KTX2 originais do cache, deduplicadas pelo hash do nome) ----------
  // o mesmo nome existe em lod0/lod1/lod2 (resoluções diferentes): guarda todos e escolhe pela resolução da textura em uso
  static Dictionary<string, List<string>> ktxTodos; static Dictionary<string, string> ktx; static Dictionary<string, Texture2D> texSalvas = new Dictionary<string, Texture2D>(); static Texture2D transparente;
  static void Indexar() {
    ktx = new Dictionary<string, string>(); ktxTodos = new Dictionary<string, List<string>>();
    foreach (var f in Directory.GetFiles(Proj + "cache", "*.ktx2", SearchOption.AllDirectories)) {
      var nome = Path.GetFileName(f); nome = nome.Substring(0, nome.Length - 5); var p = nome.LastIndexOf('.'); if (p > 0) nome = nome.Substring(0, p);
      var lod = f.Replace('\\', '/').Contains("/lod0/") ? 0 : f.Replace('\\', '/').Contains("/lod1/") ? 1 : 2;
      if (!ktxTodos.TryGetValue(nome, out var l)) ktxTodos[nome] = l = new List<string>(); l.Add(f);
      if (!ktx.TryGetValue(nome, out var at) || Lod(at) > lod) ktx[nome] = f;
    }
  }
  static int LarguraKtx(string f) { try { using var fs = File.OpenRead(f); var b = new byte[24]; fs.Read(b, 0, 24); return (int)BitConverter.ToUInt32(b, 20); } catch { return -1; } }
  static string MesmaResolucao(string chave, int largura) {
    if (ktxTodos == null || !ktxTodos.TryGetValue(chave, out var l)) return null;
    return l.FirstOrDefault(f => LarguraKtx(f) == largura);
  }
  static int Lod(string f) { f = f.Replace('\\', '/'); return f.Contains("/lod0/") ? 0 : f.Contains("/lod1/") ? 1 : 2; }
  static Texture Tex(Texture t) {
    if (t == null) return null;
    if (!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(t))) return CopiaLocal(t);
    if (t is RenderTexture) return Transparente();
    var chave = t.name.EndsWith(".png") ? t.name.Substring(0, t.name.Length - 4) : t.name;
    var arqNome = Limpo(chave);
    if (texSalvas.TryGetValue(arqNome, out var pronta) && pronta) return pronta;
    var caminho = Dados + "/Texturas/" + arqNome + ".asset";
    var ex = AssetDatabase.LoadAssetAtPath<Texture2D>(caminho); if (ex) return texSalvas[arqNome] = ex;
    var arq = MesmaResolucao(chave, t.width);
    if (arq == null) { Indexar(); arq = MesmaResolucao(chave, t.width); }
    if (arq == null && ktx.TryGetValue(chave, out var melhor)) { arq = melhor; L($"  aviso: {t.name} sem arquivo de {t.width}px; usei {LarguraKtx(melhor)}px"); }
    if (arq == null) { L("  FALTA textura no cache: " + t.name); return null; }
    var tex = LerKtx2(arq, t); if (tex == null) return null;
    tex.name = arqNome; AssetDatabase.CreateAsset(tex, caminho); return texSalvas[arqNome] = tex;
  }
  // texturas que já são assets do pacote Genies (pele, brilho...): copiamos para a nossa pasta, para o pacote poder sair
  static Texture CopiaLocal(Texture t) {
    var origem = AssetDatabase.GetAssetPath(t);
    if (origem.StartsWith(Dados)) return t;
    if (!origem.StartsWith("Packages/com.genies")) return t;
    var destino = Dados + "/Texturas/Pacote/" + Path.GetFileName(origem);
    var ex = AssetDatabase.LoadAssetAtPath<Texture>(destino); if (ex) return ex;
    Pasta(Dados + "/Texturas/Pacote");
    if (!AssetDatabase.CopyAsset(origem, destino)) { L("  não copiou " + origem); return t; }
    return AssetDatabase.LoadAssetAtPath<Texture>(destino) ?? t;
  }
  static Texture2D Transparente() {
    if (transparente) return transparente;
    var c = Dados + "/Texturas/transparente.asset"; transparente = AssetDatabase.LoadAssetAtPath<Texture2D>(c);
    if (transparente) return transparente;
    transparente = new Texture2D(4, 4, TextureFormat.RGBA32, false, true) { name = "transparente" };
    transparente.SetPixels32(Enumerable.Repeat(new Color32(0, 0, 0, 0), 16).ToArray()); transparente.Apply();
    AssetDatabase.CreateAsset(transparente, c); return transparente;
  }
  static Texture2D LerKtx2(string arq, Texture original) {
    var b = File.ReadAllBytes(arq);
    uint vk = BitConverter.ToUInt32(b, 12); int w = (int)BitConverter.ToUInt32(b, 20), h = (int)BitConverter.ToUInt32(b, 24);
    int niveis = Math.Max(1, (int)BitConverter.ToUInt32(b, 40)); uint super = BitConverter.ToUInt32(b, 44);
    if (super != 0) { L("  KTX2 supercomprimido: " + arq); return null; }
    TextureFormat fmt; bool linear;
    switch (vk) {
      case 145: fmt = TextureFormat.BC7; linear = true; break; case 146: fmt = TextureFormat.BC7; linear = false; break;
      case 141: case 142: fmt = TextureFormat.BC5; linear = true; break;
      case 131: case 133: fmt = TextureFormat.DXT1; linear = true; break; case 132: case 134: fmt = TextureFormat.DXT1; linear = false; break;
      case 137: fmt = TextureFormat.DXT5; linear = true; break; case 138: fmt = TextureFormat.DXT5; linear = false; break;
      case 37: fmt = TextureFormat.RGBA32; linear = true; break; case 43: fmt = TextureFormat.RGBA32; linear = false; break;
      default: L("  vkFormat " + vk + " desconhecido: " + arq); return null;
    }
    using var ms = new MemoryStream();
    for (int i = 0; i < niveis; i++) { long off = (long)BitConverter.ToUInt64(b, 80 + i * 24), len = (long)BitConverter.ToUInt64(b, 88 + i * 24); ms.Write(b, (int)off, (int)len); }
    var tex = new Texture2D(w, h, fmt, niveis, linear); tex.LoadRawTextureData(ms.ToArray());
    tex.wrapMode = original.wrapMode; tex.filterMode = original.filterMode; tex.anisoLevel = Math.Max(1, original.anisoLevel); tex.Apply(false, false);
    return tex;
  }
  static Material Mat(Material m, string nome) {
    if (m == null) return null;
    var c = new Material(m) { name = nome };
    foreach (var p in m.GetTexturePropertyNames()) { var t = m.GetTexture(p); if (t != null) c.SetTexture(p, Tex(t)); }
    AssetDatabase.CreateAsset(c, Dados + "/Materiais/" + nome + ".mat");
    return c;
  }
  static string Papel(Material m) {
    var s = m ? m.shader.name : "";
    if (s.Contains("MegaSkin")) return "pele"; if (s.Contains("MegaEyes")) return "olhos"; if (s.Contains("MegaHair")) return "cabelo";
    if (s.Contains("MegaFlair")) return m.name.ToLower().Contains("lash") ? "cilios" : "sobrancelha";
    if (m && m.name.Contains("RaceDefault")) return "boca"; return "roupa";
  }

  // ---------- esqueleto padrão ----------
  static GameObject SalvarEsqueleto(ManagedAvatar a, Foto f) {
    var orig = a.Root.transform; var mapa = new Dictionary<Transform, Transform>();
    Transform Copiar(Transform o, Transform pai) {
      if (o.GetComponent<SkinnedMeshRenderer>()) return null;
      var t = new GameObject(o.name).transform; t.SetParent(pai, false);
      t.localPosition = o.localPosition; t.localRotation = o.localRotation; t.localScale = o.localScale; mapa[o] = t;
      foreach (Transform c in o) Copiar(c, t); return t;
    }
    var raiz = Copiar(orig, null);
    // pose de repouso (bind) para os ossos da malha, de pai para filho
    var bindDe = new Dictionary<Transform, Matrix4x4>(); for (int i = 0; i < f.tr.Length; i++) if (f.tr[i]) bindDe[f.tr[i]] = f.mr * f.bind[i].inverse;
    var mOrig = orig.localToWorldMatrix.inverse;   // coloca tudo relativo à raiz do avatar
    foreach (var o in orig.GetComponentsInChildren<Transform>(true)) {
      if (!bindDe.TryGetValue(o, out var w) || !mapa.ContainsKey(o)) continue;
      var rel = mOrig * w; var t = mapa[o];
      t.position = raiz.TransformPoint(rel.GetColumn(3)); t.rotation = raiz.rotation * Quaternion.LookRotation(rel.GetColumn(2), rel.GetColumn(1));
    }
    raiz.position = Vector3.zero; raiz.rotation = Quaternion.identity; raiz.name = "EsqueletoAvatar";
    var model = raiz.Find("Model"); if (model) foreach (Transform c in model.Cast<Transform>().ToArray()) UnityEngine.Object.DestroyImmediate(c.gameObject);
    var rig = raiz.Find("SkeletonModifierRig"); if (rig) UnityEngine.Object.DestroyImmediate(rig.gameObject);
    var an = a.Root.GetComponentsInChildren<Animator>(true).FirstOrDefault(x => x.avatar && x.avatar.isHuman);
    var alvo = an && mapa.ContainsKey(an.transform) ? mapa[an.transform].gameObject : raiz.gameObject;
    var avatar = AvatarBuilder.BuildHumanAvatar(alvo, an.avatar.humanDescription); avatar.name = "EsqueletoAvatar_Humanoide";
    AssetDatabase.CreateAsset(avatar, Dados + "/EsqueletoAvatar_Humanoide.asset");
    var anim = alvo.AddComponent<Animator>(); anim.avatar = avatar; anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    L($"esqueleto: {raiz.GetComponentsInChildren<Transform>(true).Length} transforms, humanoide valido={avatar.isValid}");
    var pf = PrefabUtility.SaveAsPrefabAsset(raiz.gameObject, Res + "/EsqueletoAvatar.prefab");
    UnityEngine.Object.DestroyImmediate(raiz.gameObject);
    return pf;
  }

  // ---------- peça ----------
  static Foto fBase; static List<List<ChaveTri>> chavesBase; static HashSet<string> ossosBase;
  static PecaAvatar SalvarPeca(string id, string nome, TipoPeca tipo, string categoria, Foto f, IEnumerable<int> partes, int[] esconde, List<OssoExtra> extras, Foto fm = null, IEnumerable<int> partesM = null, int[] escondeM = null) {
    var safe = Limpo(id.Replace('/', '_'));
    var peca = ScriptableObject.CreateInstance<PecaAvatar>();
    peca.id = id; peca.nome = nome; peca.tipo = tipo; peca.categoria = categoria; peca.escondeBase = esconde ?? Array.Empty<int>(); peca.ossosExtras = extras ?? new List<OssoExtra>();
    AssetDatabase.StartAssetEditing();
    try {
      peca.partes = Partes(f, partes, safe, "", null);
      if (fm != null && partesM != null) {
        // o material é o mesmo da versão feminina (mesmas texturas): reaproveita
        peca.partesMasculino = Partes(fm, partesM, safe, "_m", peca.partes);
        peca.escondeBaseMasculino = escondeM ?? Array.Empty<int>();
      }
      var icone = Icone(id); if (icone) peca.icone = icone;
      var caminho = Res + "/Pecas/" + safe + ".asset";
      if (AssetDatabase.LoadAssetAtPath<PecaAvatar>(caminho)) AssetDatabase.DeleteAsset(caminho);
      AssetDatabase.CreateAsset(peca, caminho);
    } finally { AssetDatabase.StopAssetEditing(); }
    var cat = Catalogo();
    cat.entradas.RemoveAll(e => e.id == id);
    cat.entradas.Add(new EntradaCatalogo { id = id, nome = nome, tipo = tipo, categoria = categoria, caminho = ResRel + "/Pecas/" + safe, icone = peca.icone, noCatalogo = categoria != "npc" });
    EditorUtility.SetDirty(cat);
    L($"  peça {id} '{nome}': {peca.partes.Count} partes, {peca.partes.Sum(p => p.malha.vertexCount)} verts, esconde {peca.escondeBase.Length} tri; masc {peca.partesMasculino.Count} partes, esconde {peca.escondeBaseMasculino.Length} tri; {peca.ossosExtras.Count} ossos extras");
    return peca;
  }
  static List<ParteMalha> Partes(Foto f, IEnumerable<int> partes, string safe, string suf, List<ParteMalha> materiaisDe) {
    var l = new List<ParteMalha>(); int k = 0;
    foreach (var i in partes) {
      var malha = Recortar(f.malha, i, f.ossos, f.bind, out var usados); malha.name = safe + suf + "_" + i;
      var caminho = Dados + "/Malhas/" + malha.name + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(caminho)) AssetDatabase.DeleteAsset(caminho);
      AssetDatabase.CreateAsset(malha, caminho);
      var papel = Papel(f.mats[i]);
      if (papel == "olhos") papel = malha.bounds.center.x < 0 ? "olhoE" : "olhoD";
      Material mat;
      if (materiaisDe != null && k < materiaisDe.Count) mat = materiaisDe[k].material;
      else {
        var matCaminho = Dados + "/Materiais/" + safe + suf + "_" + i + "_" + papel + ".mat"; if (AssetDatabase.LoadAssetAtPath<Material>(matCaminho)) AssetDatabase.DeleteAsset(matCaminho);
        mat = Mat(f.mats[i], safe + suf + "_" + i + "_" + papel);
      }
      l.Add(new ParteMalha { malha = malha, material = mat, ossos = usados, ossoRaiz = f.raiz, papel = papel });
      k++;
    }
    return l;
  }
  static Texture2D Icone(string id) {
    var cru = id.Contains("/") ? id.Substring(id.IndexOf('/') + 1) : id;
    var arq = Directory.GetFiles(Proj + "cache", "*_icon.*.ktx2", SearchOption.AllDirectories).FirstOrDefault(x => x.Replace('\\', '/').Contains("/" + cru + "/"));
    if (arq == null) return null;
    var nome = Limpo("icone_" + cru); var caminho = Dados + "/Icones/" + nome + ".asset";
    var ex = AssetDatabase.LoadAssetAtPath<Texture2D>(caminho); if (ex) return ex;
    var t = LerKtx2(arq, Texture2D.whiteTexture); if (!t) return null; t.name = nome; Pasta(Dados + "/Icones"); AssetDatabase.CreateAsset(t, caminho); return t;
  }
  static CatalogoAvatar catalogo;
  static CatalogoAvatar Catalogo() {
    if (catalogo) return catalogo;
    catalogo = AssetDatabase.LoadAssetAtPath<CatalogoAvatar>(Res + "/Catalogo.asset");
    if (!catalogo) { catalogo = ScriptableObject.CreateInstance<CatalogoAvatar>(); AssetDatabase.CreateAsset(catalogo, Res + "/Catalogo.asset"); }
    return catalogo;
  }

  // compara a foto com a base: partes novas, triângulos do corpo apagados e ossos extras
  static (List<int> novas, int[] esconde, List<OssoExtra> extras) Diferenca(Foto f, Foto fBase, List<List<ChaveTri>> chavesBase) {
    var sigBase = new Dictionary<string, int>(); for (int i = 0; i < fBase.sig.Length; i++) sigBase[fBase.sig[i] + "#" + i] = i;
    var usadosBase = new HashSet<int>(); var novas = new List<int>(); var esconde = new List<int>();
    var restante = new Dictionary<int, HashSet<ChaveTri>>();
    for (int i = 0; i < f.sig.Length; i++) {
      int bi = -1; for (int k = 0; k < fBase.sig.Length; k++) if (!usadosBase.Contains(k) && fBase.sig[k] == f.sig[i]) { bi = k; break; }
      if (bi < 0) { novas.Add(i); continue; }
      usadosBase.Add(bi); restante[bi] = new HashSet<ChaveTri>(Chaves(f.malha, i));
    }
    for (int bi = 0; bi < fBase.sig.Length; bi++) {
      var lista = chavesBase[bi];
      for (int t = 0; t < lista.Count; t++) if (!restante.TryGetValue(bi, out var rs) || !rs.Contains(lista[t])) esconde.Add(bi * 1000000 + t);
    }
    var extras = new List<OssoExtra>();
    var bindDe = new Dictionary<Transform, Matrix4x4>(); for (int i = 0; i < f.tr.Length; i++) if (f.tr[i]) bindDe[f.tr[i]] = f.mr * f.bind[i].inverse;
    foreach (var b in f.tr) {
      if (!b || ossosBase.Contains(b.name) || extras.Any(e => e.nome == b.name)) continue;
      var w = bindDe[b]; var pw = b.parent && bindDe.TryGetValue(b.parent, out var x) ? x : (b.parent ? b.parent.localToWorldMatrix : Matrix4x4.identity);
      var loc = pw.inverse * w;
      extras.Add(new OssoExtra { nome = b.name, pai = b.parent ? b.parent.name : null, posicao = loc.GetColumn(3), rotacao = Quaternion.LookRotation(loc.GetColumn(2), loc.GetColumn(1)), escala = new Vector3(loc.GetColumn(0).magnitude, loc.GetColumn(1).magnitude, loc.GetColumn(2).magnitude) });
    }
    return (novas, esconde.ToArray(), extras);
  }

  static ManagedAvatar av, avM;
  const string SementeM = "{\"JsonVersion\":\"2-0-0\",\"equippedAssetIds\":[\"AvatarBase/recmDqoKYpEG1TQV\",\"AvatarEyes/recmDYzqDfy87Fwx\",\"AvatarBase/recmdZ4c4ENEO817\"],\"colors\":{},\"bodyAttributes\":{},\"equippedTattooIds\":{}}";
  static async UniTask<ManagedAvatar> Carregar(string def, string nome, float x) {
    var a = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.ByDefinition { DefinitionToLoad = def, AvatarName = nome, TargetLods = new[] { LodAlvo } });
    a.Root.transform.position = new Vector3(x, -500, 0);
    float t = 0; while ((Smr(a) == null || Smr(a).sharedMesh.vertexCount < 50) && t < 60) { await UniTask.Yield(); t += Time.unscaledDeltaTime; }
    await EsperarNova(a, null, 5f);
    return a;
  }
  static async UniTask NovoBase() { try { av?.Dispose(); } catch { } av = await Carregar(Semente, "ExtratorCatalogoF", 0); }
  static async UniTask NovoBaseM() { try { avM?.Dispose(); } catch { } avM = await Carregar(SementeM, "ExtratorCatalogoM", 3); }
  static Foto fBaseM; static List<List<ChaveTri>> chavesBaseM;

  static async UniTask<Foto> Vestir(ManagedAvatar a, Func<ManagedAvatar, UniTask> vestir) {
    var antes = Smr(a).sharedMesh; await vestir(a);
    if (!await EsperarNova(a, antes)) return null;
    return Tirar(a);
  }
  static async UniTask Despir(ManagedAvatar a, Func<ManagedAvatar, UniTask> tirar, Foto baseF, bool masc) {
    var m2 = Smr(a).sharedMesh; await tirar(a); await EsperarNova(a, m2, 15f);
    if (Smr(a).sharedMesh.vertexCount != baseF.malha.vertexCount) { L("  base " + (masc ? "masculina" : "feminina") + " não voltou; recarregando"); if (masc) await NovoBaseM(); else await NovoBase(); }
  }
  // monta um avatar pela ficha (base + peça), como o jogo carrega os NPCs; devolve a foto e o avatar (descartar depois de salvar)
  static async UniTask<(Foto f, ManagedAvatar a)> PorFicha(string semente, string id, float x) {
    var def = semente.Replace("\"],\"colors\"", "\",\"" + id + "\"],\"colors\"");
    var a = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.ByDefinition { DefinitionToLoad = def, AvatarName = "ExtratorFicha", TargetLods = new[] { LodAlvo } });
    a.Root.transform.position = new Vector3(x, -520, 0);
    float t = 0; while ((Smr(a) == null || Smr(a).sharedMesh.vertexCount < 50) && t < 60) { await UniTask.Yield(); t += Time.unscaledDeltaTime; }
    await EsperarNova(a, null, 6f);
    return (Tirar(a), a);
  }
  static async UniTask Extrair(string nome, TipoPeca tipo, string categoria, Func<ManagedAvatar, UniTask> vestir, Func<ManagedAvatar, UniTask> tirar, string idFicha = null) {
    if (Catalogo().entradas.Any(e => e.nome == nome && (e.categoria == categoria || categoria == "npc"))) return;   // retomada: já extraída
    try {
      if (av == null || av.Root == null) await NovoBase();
      if (avM == null || avM.Root == null) await NovoBaseM();
      ManagedAvatar tmpF = null, tmpM = null;
      // ids hexadecimais: o SDK não veste pelo id (só os "rec..."); vai direto pela ficha
      var f = idFicha != null ? null : await Vestir(av, vestir);   // peças das fichas: sempre pela ficha (vestir pelo id travou o Unity em 13/10)
      Foto fm = null;
      if (f == null && idFicha != null) {
        // vestir pelo SDK não aceitou o id: monta pela ficha (base + peça), igual ao jogo
        (f, tmpF) = await PorFicha(Semente, idFicha, 6);
        (fm, tmpM) = await PorFicha(SementeM, idFicha, 9);
        if (f.malha.vertexCount == fBase.malha.vertexCount) { L($"  {nome}: nem pela ficha a peça apareceu"); try { tmpF.Dispose(); tmpM.Dispose(); } catch { } return; }
        L($"  {nome}: montada pela ficha");
      }
      if (f == null) { L($"  {nome}: a malha não mudou (já vestida ou falhou)"); return; }
      if (tmpF == null) fm = await Vestir(avM, vestir);
      var id = idFicha ?? f.defIds.Except(fBase.defIds).FirstOrDefault() ?? ("sem_id/" + Limpo(nome));
      var (novas, esconde, extras) = Diferenca(f, fBase, chavesBase);
      List<int> novasM = null; int[] escondeM = null;
      if (fm != null) { var d = Diferenca(fm, fBaseM, chavesBaseM); if (d.novas.Count == novas.Count) { novasM = d.novas; escondeM = d.esconde; } else L($"  {nome}: versão masculina com {d.novas.Count} partes (feminina {novas.Count}); fica só a feminina"); }
      else L($"  {nome}: não vestiu no masculino");
      if (novas.Count == 0) L($"  {nome}: nenhuma parte nova");
      else {
        if (categoria == "npc") tipo = TipoAuto(f, novas);
        if (tipo == TipoPeca.Barba && categoria == "npc") categoria = "npc";
        SalvarPeca(id, nome, tipo, categoria, f, novas, esconde, extras, fm, novasM, escondeM);
      }
      UnityEngine.Object.Destroy(f.malha); if (fm != null) UnityEngine.Object.Destroy(fm.malha);
      if (tmpF != null) { try { tmpF.Dispose(); } catch { } try { tmpM?.Dispose(); } catch { } return; }
      await Despir(av, tirar, fBase, false);
      if (fm != null) await Despir(avM, tirar, fBaseM, true);
    } catch (Exception e) {
      L($"  ERRO {nome}: {e.Message}");
      try { await NovoBase(); } catch (Exception e2) { L("  não recarregou a base feminina: " + e2.Message); av = null; }
      try { await NovoBaseM(); } catch (Exception e2) { L("  não recarregou a base masculina: " + e2.Message); avM = null; }
    }
  }

  // peça fora do catálogo padrão: cabelo/barba (shader de cabelo; barba fica abaixo dos olhos) ou roupa
  static TipoPeca TipoAuto(Foto f, List<int> novas) {
    if (!novas.Any(i => Papel(f.mats[i]) == "cabelo")) return TipoPeca.Roupa;
    float olhos = float.NaN;
    for (int i = 0; i < fBase.mats.Length; i++) if (Papel(fBase.mats[i]) == "olhos") { olhos = SubBounds(fBase.malha, i).center.y; break; }
    var b = SubBounds(f.malha, novas.First(i => Papel(f.mats[i]) == "cabelo"));
    return !float.IsNaN(olhos) && b.max.y < olhos ? TipoPeca.Barba : TipoPeca.Cabelo;
  }
  static Bounds SubBounds(Mesh m, int sub) {
    var v = m.vertices; var t = m.GetTriangles(sub); var b = new Bounds(v[t[0]], Vector3.zero);
    foreach (var i in t) b.Encapsulate(v[i]); return b;
  }
  // todas as peças usadas pelas fichas do jogo (NPCs, motoristas, multidão) e pelo save do jogador
  static List<string> PecasDasFichas() {
    var ids = new HashSet<string>();
    var rx = new System.Text.RegularExpressions.Regex("(WardrobeGear|AvatarBase|AvatarEyes)/[A-Za-z0-9]+");
    foreach (var f in Directory.GetFiles(Proj + "Assets/PipaVerse/Resources", "*.json", SearchOption.AllDirectories))
      foreach (System.Text.RegularExpressions.Match m in rx.Matches(File.ReadAllText(f))) ids.Add(m.Value);
    try { foreach (System.Text.RegularExpressions.Match m in rx.Matches(PlayerPrefs.GetString("pipaverse.demo", ""))) ids.Add(m.Value); } catch { }
    return ids.OrderBy(x => x).ToList();
  }

  static async UniTaskVoid Rodar(string modo) {
    try {
      Pasta(Dados + "/Texturas"); Pasta(Dados + "/Materiais"); Pasta(Dados + "/Malhas"); Pasta(Res + "/Pecas");
      if (!AvatarSdk.IsLoggedIn) await PipaVerse.Avatares.AvatarJogador.Entrar();
      Indexar(); L($"modo {modo}; {ktx.Count} texturas no cache; logado={AvatarSdk.IsLoggedIn}");
      await NovoBase();
      fBase = Tirar(av);
      ossosBase = new HashSet<string>(fBase.ossos.Where(x => x != null));
      foreach (var t in av.Root.GetComponentsInChildren<Transform>(true)) ossosBase.Add(t.name);
      chavesBase = Enumerable.Range(0, fBase.malha.subMeshCount).Select(i => Chaves(fBase.malha, i)).ToList();
      L($"base: {fBase.malha.vertexCount} verts, partes: {string.Join(", ", fBase.mats.Select((m, i) => i + ":" + Papel(m) + "(" + chavesBase[i].Count + " tri)"))}");
      var cat = Catalogo();
      cat.esqueleto = SalvarEsqueleto(av, fBase);
      SalvarPeca(IdBase, "Corpo base", TipoPeca.Base, "base", fBase, Enumerable.Range(0, fBase.malha.subMeshCount), null, null);
      await NovoBaseM();
      fBaseM = Tirar(avM);
      foreach (var t in avM.Root.GetComponentsInChildren<Transform>(true)) ossosBase.Add(t.name);
      chavesBaseM = Enumerable.Range(0, fBaseM.malha.subMeshCount).Select(i => Chaves(fBaseM.malha, i)).ToList();
      bool mesmaTopologia = fBaseM.malha.subMeshCount == fBase.malha.subMeshCount && Enumerable.Range(0, fBase.malha.subMeshCount).All(i => chavesBase[i].Count == chavesBaseM[i].Count && fBase.sig[i] == fBaseM.sig[i]);
      L($"base masculina: {fBaseM.malha.vertexCount} verts, mesma topologia da feminina={mesmaTopologia}");
      SalvarPeca("AvatarBase/recmdZ4c4ENEO817", "Corpo base masculino", TipoPeca.Base, "base", fBaseM, Enumerable.Range(0, fBaseM.malha.subMeshCount), null, null);
      AssetDatabase.SaveAssets();

      var cats = Enum.GetValues(typeof(WearablesCategory)).Cast<WearablesCategory>().Where(c => c != WearablesCategory.All).ToList();
      int limite = modo == "teste" ? 1 : int.MaxValue;
      foreach (var c in modo == "teste" ? new List<WearablesCategory> { WearablesCategory.Shirt } : modo == "baixo" ? new List<WearablesCategory>() : cats) {
        var lista = await AvatarSdk.GetDefaultWearablesByCategoryAsync(c);
        L($"== {c}: {lista?.Count ?? 0}");
        foreach (var w in (lista ?? new List<WearableAssetInfo>()).Take(limite)) await Extrair(w.Name, TipoPeca.Roupa, c.ToString(), a => AvatarSdk.EquipWearableAsync(a, w), a => AvatarSdk.UnEquipWearableAsync(a, w));
        AssetDatabase.SaveAssets();
      }
      foreach (var ht in modo == "baixo" ? new HairType[0] : new[] { HairType.Hair, HairType.FacialHair }) {
        var lista = await AvatarSdk.GetDefaultHairAssets(ht);
        L($"== {ht}: {lista?.Count ?? 0}");
        var h = ht;
        foreach (var w in (lista ?? new List<WearableAssetInfo>()).Take(limite)) await Extrair(w.Name, ht == HairType.Hair ? TipoPeca.Cabelo : TipoPeca.Barba, ht.ToString(), a => AvatarSdk.EquipHairAsync(a, w), a => AvatarSdk.UnEquipHairAsync(a, h));
        AssetDatabase.SaveAssets();
        if (modo == "teste") break;
      }
      AssetDatabase.SaveAssets();
      if (modo != "teste") {
        var faltam = PecasDasFichas().Where(id => !Catalogo().entradas.Any(e => e.id == id) && !id.StartsWith("AvatarEyes/")).ToList();
        L($"== peças das fichas fora do catálogo padrão: {faltam.Count}");
        foreach (var id in faltam) {
          var cru = id.Substring(id.IndexOf('/') + 1);
          await Extrair(id, TipoPeca.Roupa, "npc", a => AvatarSdk.EquipWearableByWearableIdAsync(a, cru), a => AvatarSdk.UnEquipWearableByWearableIdAsync(a, cru), id);
        }
        AssetDatabase.SaveAssets();
        var aindaFaltam = PecasDasFichas().Where(id => !Catalogo().entradas.Any(e => e.id == id) && !id.StartsWith("AvatarEyes/")).ToList();
        L("sem extrair: " + (aindaFaltam.Count == 0 ? "nenhuma" : string.Join(", ", aindaFaltam)));
      }
      L("FIM: " + Catalogo().entradas.Count + " entradas");
    } catch (Exception e) { L("ERRO GERAL " + e); }
    finally { try { av?.Dispose(); } catch { } try { avM?.Dispose(); } catch { } av = null; avM = null; rodando = false; AssetDatabase.SaveAssets(); }
  }

  static string Limpo(string s) { foreach (var ch in Path.GetInvalidFileNameChars()) s = s.Replace(ch, '_'); return s.Replace(' ', '_'); }
  static void Pasta(string caminho) { var partes = caminho.Split('/'); var atual = partes[0]; for (int i = 1; i < partes.Length; i++) { var prox = atual + "/" + partes[i]; if (!AssetDatabase.IsValidFolder(prox)) AssetDatabase.CreateFolder(atual, partes[i]); atual = prox; } }
}
