// 14/10/2026 — Extração COMPLETA do que sobrou do Genies (ordem do Eduardo: "copie tudo, não quero nada faltando").
// Roda em Play, com o pacote Genies presente. Para cada item: aplica no avatar de trabalho (feminino e masculino), compara com
// o avatar sem nada e grava SÓ a diferença como dado nosso, mais os arquivos brutos baixados do CDN.
//   maquiagem (6 categorias): propriedades do material MegaSkin que mudaram (texturas _Lipstick/_Blush..., cores, opacidade)
//   tatuagens: textura de cada tatuagem (arquivo do CDN) + posição/rotação/escala de cada um dos 8 lugares no corpo
//   rosto (lábios, queixo, nariz, olhos, sobrancelha): deslocamento de cada vértice + blendshapes + ossos
//   olhos: material MegaEyes inteiro de cada cor de olho
//   cores: todas as paletas do Genies (12 tipos)
//   inventário interno: biblioteca de animações, decoração, modelos e imagens (lista + arquivos)
// Saída: Assets/PipaVerse/AvatarProprio/Extras/<tipo>/*.json (+ texturas em AvatarProprio/Texturas) e cópia bruta do cache
// em Pipa Verse/GeniesBruto. Progresso: tools/ue/catalogo_extras.txt. Modo em tools/ue/catalogo_extras_modo.txt
// ("tudo" ou uma lista: maquiagem,tatuagens,rosto,olhos,cores,inventario,bruto).
using UnityEngine; using UnityEditor; using System; using System.IO; using System.Linq; using System.Text; using System.Reflection;
using System.Collections.Generic; using System.Threading.Tasks; using Cysharp.Threading.Tasks; using Genies.Sdk;
using Newtonsoft.Json; using Newtonsoft.Json.Linq;
public static class Script {
  const string Proj = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/";
  const string Saida = "D:/Pipa Verse/Pipa-Verse/tools/ue/catalogo_extras.txt";
  const string Bruto = "D:/Pipa Verse/GeniesBruto/";
  const string Dados = "Assets/PipaVerse/AvatarProprio";
  const string Extras = "Assets/PipaVerse/AvatarProprio/Extras";
  const string SementeF = "{\"JsonVersion\":\"2-0-0\",\"equippedAssetIds\":[\"AvatarBase/recmDqoKYpEG1TQV\",\"AvatarEyes/recmDYzqDfy87Fwx\"],\"colors\":{},\"bodyAttributes\":{},\"equippedTattooIds\":{}}";
  const string SementeM = "{\"JsonVersion\":\"2-0-0\",\"equippedAssetIds\":[\"AvatarBase/recmDqoKYpEG1TQV\",\"AvatarEyes/recmDYzqDfy87Fwx\",\"AvatarBase/recmdZ4c4ENEO817\"],\"colors\":{},\"bodyAttributes\":{},\"equippedTattooIds\":{}}";
  static StringBuilder log; static bool rodando; static HashSet<string> modos;
  static ManagedAvatar avF, avM;
  static readonly JsonSerializerSettings Js = new JsonSerializerSettings { ReferenceLoopHandling = ReferenceLoopHandling.Ignore, Formatting = Formatting.Indented, Error = (s, e) => e.ErrorContext.Handled = true };

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (rodando) return "já rodando";
    var arqModo = Proj + "../tools/ue/catalogo_extras_modo.txt";
    var m = File.Exists(arqModo) ? File.ReadAllText(arqModo).Trim() : "tudo";
    modos = new HashSet<string>(m == "tudo" ? new[] { "cores", "olhos", "maquiagem", "tatuagens", "rosto", "flair", "inventario", "bruto" } : m.Split(',').Select(x => x.Trim()));
    log = new StringBuilder(); rodando = true; texSalvas.Clear();
    Rodar().Forget(); return "iniciado: " + string.Join(",", modos);
  }
  static void L(string s) { log.Append(DateTime.Now.ToString("HH:mm:ss ") + s + "\n"); try { File.WriteAllText(Saida, log.ToString()); } catch { } }

  // ---------- 14/10: o Genies agora entrega o avatar em VÁRIAS malhas (corpo "Default" + rosto "unified-face"). Juntamos tudo
  // numa malha só, na ordem antiga das partes (rosto sem sobrancelha/cílios, depois o resto, depois sobrancelha/cílios), que é
  // a ordem do corpo base do catálogo — assim os índices de "esconde" e as partes continuam batendo. ----------
  static List<SkinnedMeshRenderer> Smrs(ManagedAvatar a) => a?.Root == null ? new List<SkinnedMeshRenderer>() : a.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh && r.enabled && r.gameObject.activeInHierarchy).ToList();
  static int TotalV(ManagedAvatar a) => Smrs(a).Sum(r => r.sharedMesh.vertexCount);
  static string Assin(ManagedAvatar a) => string.Join(",", Smrs(a).Select(r => r.sharedMesh.GetInstanceID()));
  static bool EhFlair(Material m) => m && m.shader.name.Contains("MegaFlair");
  static (Mesh malha, Material[] mats, Transform[] ossos, Matrix4x4 mr, string raiz) Juntar(ManagedAvatar a) {
    var rs = Smrs(a); var rosto = rs.FirstOrDefault(r => r.name == "unified-face");
    var corpo = rs.Where(r => r != rosto).OrderByDescending(r => r.sharedMesh.vertexCount).ToList();
    var principal = corpo.FirstOrDefault() ?? rosto;
    var ordem = new List<(SkinnedMeshRenderer r, int sub)>();
    if (rosto) for (int s = 0; s < rosto.sharedMesh.subMeshCount; s++) if (!EhFlair(rosto.sharedMaterials.ElementAtOrDefault(s))) ordem.Add((rosto, s));
    foreach (var r in corpo) for (int s = 0; s < r.sharedMesh.subMeshCount; s++) ordem.Add((r, s));
    if (rosto) for (int s = 0; s < rosto.sharedMesh.subMeshCount; s++) if (EhFlair(rosto.sharedMaterials.ElementAtOrDefault(s))) ordem.Add((rosto, s));
    var mr = principal.transform.localToWorldMatrix; var mrInv = mr.inverse;
    var fontes = ordem.Select(o => o.r).Distinct().ToList();
    var ossos = new List<Transform>(); var bind = new List<Matrix4x4>(); var idxOsso = new Dictionary<Transform, int>();
    var inicioV = new Dictionary<SkinnedMeshRenderer, int>(); int total = 0;
    var V = new List<Vector3>(); var N = new List<Vector3>(); var T = new List<Vector4>(); var C = new List<Color32>();
    var uvs = Enumerable.Range(0, 8).Select(_ => new List<Vector4>()).ToArray(); var temUv = new bool[8];
    var bpv = new List<byte>(); var pesos = new List<BoneWeight1>();
    foreach (var r in fontes) for (int ch = 0; ch < 8; ch++) if (r.sharedMesh.HasVertexAttribute((UnityEngine.Rendering.VertexAttribute)((int)UnityEngine.Rendering.VertexAttribute.TexCoord0 + ch))) temUv[ch] = true;
    foreach (var r in fontes) {
      var m = r.sharedMesh; inicioV[r] = total; int n = m.vertexCount;
      var M = mrInv * r.transform.localToWorldMatrix;   // espaço desta malha -> espaço da principal
      var Mi = M.inverse;
      foreach (var v in m.vertices) V.Add(M.MultiplyPoint3x4(v));
      var nn = m.normals; for (int i = 0; i < n; i++) N.Add(nn.Length == n ? M.MultiplyVector(nn[i]).normalized : Vector3.up);
      var tt = m.tangents; for (int i = 0; i < n; i++) { if (tt.Length == n) { var d = M.MultiplyVector(tt[i]).normalized; T.Add(new Vector4(d.x, d.y, d.z, tt[i].w)); } else T.Add(new Vector4(1, 0, 0, 1)); }
      var cc = m.colors32; for (int i = 0; i < n; i++) C.Add(cc.Length == n ? cc[i] : new Color32(255, 255, 255, 255));
      for (int ch = 0; ch < 8; ch++) { if (!temUv[ch]) continue; var l = new List<Vector4>(); m.GetUVs(ch, l); for (int i = 0; i < n; i++) uvs[ch].Add(l.Count == n ? l[i] : Vector4.zero); }
      var bones = r.bones; var bp = m.bindposes; var mapa = new int[bones.Length];
      for (int b = 0; b < bones.Length; b++) {
        var tb = bones[b]; if (tb && idxOsso.TryGetValue(tb, out var ja)) { mapa[b] = ja; continue; }
        mapa[b] = ossos.Count; if (tb) idxOsso[tb] = ossos.Count; ossos.Add(tb); bind.Add(bp[b] * Mi);
      }
      var bpv0 = m.GetBonesPerVertex(); var w0 = m.GetAllBoneWeights(); int k = 0;
      for (int i = 0; i < n; i++) { bpv.Add(bpv0[i]); for (int j = 0; j < bpv0[i]; j++, k++) { var w = w0[k]; pesos.Add(new BoneWeight1 { boneIndex = mapa[w.boneIndex], weight = w.weight }); } }
      total += n;
    }
    var nova = new Mesh { name = "juntada", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
    nova.SetVertices(V); nova.SetNormals(N); nova.SetTangents(T); nova.SetColors(C);
    for (int ch = 0; ch < 8; ch++) if (temUv[ch]) nova.SetUVs(ch, uvs[ch]);
    var nb = new Unity.Collections.NativeArray<byte>(bpv.ToArray(), Unity.Collections.Allocator.Temp); var nw = new Unity.Collections.NativeArray<BoneWeight1>(pesos.ToArray(), Unity.Collections.Allocator.Temp);
    nova.SetBoneWeights(nb, nw); nb.Dispose(); nw.Dispose(); nova.bindposes = bind.ToArray();
    nova.subMeshCount = ordem.Count;
    for (int i = 0; i < ordem.Count; i++) { var (r, s) = ordem[i]; nova.SetTriangles(r.sharedMesh.GetTriangles(s).Select(x => x + inicioV[r]).ToArray(), i, false); }
    // blendshapes: união por nome (zero onde a malha não tem)
    var nomes = new List<string>(); foreach (var r in fontes) for (int s = 0; s < r.sharedMesh.blendShapeCount; s++) { var nm = r.sharedMesh.GetBlendShapeName(s); if (!nomes.Contains(nm)) nomes.Add(nm); }
    foreach (var nm in nomes) {
      int frames = fontes.Max(r => { int s = r.sharedMesh.GetBlendShapeIndex(nm); return s < 0 ? 0 : r.sharedMesh.GetBlendShapeFrameCount(s); });
      for (int f = 0; f < frames; f++) {
        var dv = new Vector3[total]; var dn = new Vector3[total]; var dt = new Vector3[total]; float peso = 100f;
        foreach (var r in fontes) {
          var m = r.sharedMesh; int s = m.GetBlendShapeIndex(nm); if (s < 0 || f >= m.GetBlendShapeFrameCount(s)) continue;
          var M = mrInv * r.transform.localToWorldMatrix; var a1 = new Vector3[m.vertexCount]; var a2 = new Vector3[m.vertexCount]; var a3 = new Vector3[m.vertexCount];
          m.GetBlendShapeFrameVertices(s, f, a1, a2, a3); peso = m.GetBlendShapeFrameWeight(s, f); int o = inicioV[r];
          for (int i = 0; i < a1.Length; i++) { dv[o + i] = M.MultiplyVector(a1[i]); dn[o + i] = M.MultiplyVector(a2[i]); dt[o + i] = M.MultiplyVector(a3[i]); }
        }
        nova.AddBlendShapeFrame(nm, peso, dv, dn, dt);
      }
    }
    nova.RecalculateBounds();
    return (nova, ordem.Select(o => o.r.sharedMaterials.ElementAtOrDefault(o.sub)).ToArray(), ossos.ToArray(), mr, principal.rootBone ? principal.rootBone.name : null);
  }
  // pesos atuais dos blendshapes de todas as malhas, por nome
  static Dictionary<string, float> PesosBlend(ManagedAvatar a) {
    var d = new Dictionary<string, float>();
    foreach (var r in Smrs(a)) for (int i = 0; i < r.sharedMesh.blendShapeCount; i++) { var nm = r.sharedMesh.GetBlendShapeName(i); if (!d.ContainsKey(nm)) d[nm] = r.GetBlendShapeWeight(i); }
    return d;
  }

  // ---------------- avatar de trabalho ----------------
  static SkinnedMeshRenderer Smr(ManagedAvatar a) => a?.Root == null ? null : a.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh).OrderByDescending(r => r.sharedMesh.vertexCount).FirstOrDefault();
  static async UniTask<ManagedAvatar> Carregar(string def, string nome, float x) {
    var a = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.ByDefinition { DefinitionToLoad = def, AvatarName = nome, TargetLods = new[] { AvatarLods.High } });
    a.Root.transform.position = new Vector3(x, -500, 0);
    float t = 0; while (TotalV(a) < 9000 && t < 60) { await UniTask.Yield(); t += Time.unscaledDeltaTime; }
    Congelar(a); await Assentar(a, 4f); Congelar(a);
    return a;
  }
  // assinatura completa do avatar: malhas + TODOS os valores de material (texturas, cores, números)
  static string AssinTudo(ManagedAvatar a) => string.Join("|", Smrs(a).Select(r => r.sharedMesh.GetInstanceID() + ":" + string.Join(",", r.sharedMaterials.Select(m => m ? m.GetInstanceID() + "/" + AssinaturaMat(m) : "-"))));
  // espera mudar (se "antes" foi dado, até "esperaMudar" s) e depois ficar parado "minimo" s; devolve se mudou
  static async UniTask<bool> Assentar(ManagedAvatar a, float minimo = 1.5f, float limite = 25f, string antes = null, float esperaMudar = 15f) {
    float t = 0; bool mudou = antes == null;
    while (!mudou && t < esperaMudar) { await UniTask.Yield(); t += Time.unscaledDeltaTime; if (AssinTudo(a) != antes) mudou = true; }
    float estavel = 0; string ultima = null; t = 0;
    while (t < limite) {
      await UniTask.Yield(); t += Time.unscaledDeltaTime;
      var assin = AssinTudo(a);
      if (assin != ultima) { ultima = assin; estavel = 0; continue; }
      estavel += Time.unscaledDeltaTime; if (estavel >= minimo) break;
    }
    return mudou;
  }
  static string AssinaturaMat(Material m) {
    var sb = new StringBuilder(); var sh = m.shader;
    for (int i = 0; i < sh.GetPropertyCount(); i++) {
      var n = sh.GetPropertyName(i);
      switch (sh.GetPropertyType(i)) {
        case UnityEngine.Rendering.ShaderPropertyType.Texture: { var tx = m.GetTexture(n); sb.Append(tx ? tx.GetInstanceID() : 0); break; }
        case UnityEngine.Rendering.ShaderPropertyType.Color: sb.Append(m.GetColor(n)); break;
        case UnityEngine.Rendering.ShaderPropertyType.Vector: sb.Append(m.GetVector(n)); break;
        case UnityEngine.Rendering.ShaderPropertyType.Int: sb.Append(m.GetInteger(n)); break;
        default: sb.Append(m.GetFloat(n).ToString("R")); break;
      }
      sb.Append(';');
    }
    return sb.ToString().GetHashCode().ToString();
  }
  // congela a animação do avatar de trabalho (senão os ossos e os blendshapes faciais mexem entre uma foto e outra)
  static void Congelar(ManagedAvatar a) { foreach (var an in a.Root.GetComponentsInChildren<Animator>(true)) an.enabled = false; }

  // ---------------- foto do avatar: materiais (todas as propriedades), malha, blendshapes, ossos ----------------
  class Prop { public string nome, tipo; public float[] v; public Texture tex; public string texNome; }
  class FotoMat { public string material, shader; public Dictionary<string, Prop> props = new Dictionary<string, Prop>(); }
  class Foto { public List<FotoMat> mats = new List<FotoMat>(); public Vector3[] verts; public Vector2[] uv; public int[] subInicio; public Dictionary<string, float> bs = new Dictionary<string, float>(); public Dictionary<string, (Vector3 p, Quaternion r, Vector3 s)> ossos = new Dictionary<string, (Vector3, Quaternion, Vector3)>(); public Mesh malha; public string def; }
  static Foto Tirar(ManagedAvatar a) {
    var (malha, mats, ossos, mr, raiz) = Juntar(a); var f = new Foto { malha = malha, def = SafeDef(a) };
    foreach (var m in mats) f.mats.Add(FotoMaterial(m));
    f.verts = malha.vertices; f.uv = malha.uv; f.bs = PesosBlend(a);
    foreach (var t in a.Root.GetComponentsInChildren<Transform>(true)) if (!f.ossos.ContainsKey(t.name)) f.ossos[t.name] = (t.localPosition, t.localRotation, t.localScale);
    return f;
  }
  static string SafeDef(ManagedAvatar a) { try { return a.GetDefinition(); } catch { return ""; } }
  static FotoMat FotoMaterial(Material m) {
    var fm = new FotoMat { material = m ? m.name : "-", shader = m ? m.shader.name : "-" }; if (!m) return fm;
    var sh = m.shader;
    for (int i = 0; i < sh.GetPropertyCount(); i++) {
      var nome = sh.GetPropertyName(i); var tipo = sh.GetPropertyType(i); var p = new Prop { nome = nome, tipo = tipo.ToString() };
      switch (tipo) {
        case UnityEngine.Rendering.ShaderPropertyType.Color: { var c = m.GetColor(nome); p.v = new[] { c.r, c.g, c.b, c.a }; break; }
        case UnityEngine.Rendering.ShaderPropertyType.Vector: { var c = m.GetVector(nome); p.v = new[] { c.x, c.y, c.z, c.w }; break; }
        case UnityEngine.Rendering.ShaderPropertyType.Float: case UnityEngine.Rendering.ShaderPropertyType.Range: p.v = new[] { m.GetFloat(nome) }; break;
        case UnityEngine.Rendering.ShaderPropertyType.Int: p.v = new[] { (float)m.GetInteger(nome) }; break;
        case UnityEngine.Rendering.ShaderPropertyType.Texture: p.tex = m.GetTexture(nome); p.texNome = p.tex ? p.tex.name + "#" + p.tex.GetInstanceID() : null; break;
      }
      fm.props[nome] = p;
    }
    return fm;
  }
  static bool Igual(Prop a, Prop b) {
    if (a.tipo == "Texture") return a.texNome == b.texNome;
    if (a.v == null || b.v == null) return a.v == b.v;
    for (int i = 0; i < a.v.Length; i++) if (Mathf.Abs(a.v[i] - b.v[i]) > 1e-5f) return false; return true;
  }
  // diferença de materiais (mesma posição/shader); textura nova é gravada como asset nosso
  static JArray DifMateriais(Foto antes, Foto depois, string prefixoTex) {
    var arr = new JArray();
    for (int i = 0; i < depois.mats.Count; i++) {
      var d = depois.mats[i]; var a = antes.mats.FirstOrDefault(x => x.shader == d.shader && x.material == d.material) ?? (i < antes.mats.Count && antes.mats[i].shader == d.shader ? antes.mats[i] : null);
      var mudou = new JObject();
      foreach (var kv in d.props) {
        if (a != null && a.props.TryGetValue(kv.Key, out var pa) && Igual(pa, kv.Value)) continue;
        mudou[kv.Key] = PropJson(kv.Value, prefixoTex);
      }
      if (mudou.Count > 0 || a == null) arr.Add(new JObject { ["parte"] = i, ["material"] = d.material, ["shader"] = d.shader, ["novo"] = a == null, ["props"] = a == null ? MatJson(d, prefixoTex) : mudou });
    }
    return arr;
  }
  static JObject MatJson(FotoMat m, string prefixoTex) { var o = new JObject(); foreach (var kv in m.props) o[kv.Key] = PropJson(kv.Value, prefixoTex); return o; }
  static JToken PropJson(Prop p, string prefixoTex) {
    if (p.tipo == "Texture") { if (!p.tex) return JValue.CreateNull(); var salvo = SalvarTextura(p.tex, prefixoTex); return new JObject { ["textura"] = salvo ?? ("FALTA:" + p.tex.name), ["largura"] = p.tex.width, ["altura"] = p.tex.height, ["tipoTextura"] = p.tex.GetType().Name }; }
    return new JArray(p.v.Select(x => (JToken)Math.Round(x, 6)));
  }

  // ---------------- texturas: arquivo KTX2 original do cache (sem perda); RenderTexture/sem arquivo = lida da GPU em PNG ----------------
  static Dictionary<string, List<string>> ktxTodos; static Dictionary<string, Texture2D> texSalvas = new Dictionary<string, Texture2D>();
  static void Indexar() {
    ktxTodos = new Dictionary<string, List<string>>();
    foreach (var f in Directory.GetFiles(Proj + "cache", "*.ktx2", SearchOption.AllDirectories)) {
      var nome = Path.GetFileName(f); nome = nome.Substring(0, nome.Length - 5); var p = nome.LastIndexOf('.'); if (p > 0) nome = nome.Substring(0, p);
      if (!ktxTodos.TryGetValue(nome, out var l)) ktxTodos[nome] = l = new List<string>(); l.Add(f);
    }
  }
  static int LarguraKtx(string f) { try { using var fs = File.OpenRead(f); var b = new byte[24]; fs.Read(b, 0, 24); return (int)BitConverter.ToUInt32(b, 20); } catch { return -1; } }
  static string SalvarTextura(Texture t, string prefixo) {
    var existente = AssetDatabase.GetAssetPath(t);
    if (!string.IsNullOrEmpty(existente)) {
      if (!existente.StartsWith("Packages/com.genies")) return existente;
      var dest = Dados + "/Texturas/Pacote/" + Path.GetFileName(existente);
      if (!AssetDatabase.LoadAssetAtPath<Texture>(dest)) { Pasta(Dados + "/Texturas/Pacote"); AssetDatabase.CopyAsset(existente, dest); }
      return dest;
    }
    var chave = t.name.EndsWith(".png") ? t.name.Substring(0, t.name.Length - 4) : t.name;
    if (string.IsNullOrEmpty(chave)) chave = prefixo + "_" + t.GetInstanceID();
    var arqNome = Limpo(chave); var caminho = Dados + "/Texturas/" + arqNome + ".asset";
    if (texSalvas.ContainsKey(arqNome) || AssetDatabase.LoadAssetAtPath<Texture>(caminho)) return caminho;
    if (!(t is RenderTexture)) {
      if (ktxTodos == null || !ktxTodos.ContainsKey(chave)) Indexar();
      if (ktxTodos.TryGetValue(chave, out var l)) {
        var arq = l.FirstOrDefault(f => LarguraKtx(f) == t.width) ?? l.OrderByDescending(LarguraKtx).First();
        var tex = LerKtx2(arq, t);
        if (tex) { tex.name = arqNome; AssetDatabase.CreateAsset(tex, caminho); texSalvas[arqNome] = tex; return caminho; }
      }
    }
    // sem arquivo no cache: lê da GPU (sem câmera nem RenderTexture) e grava PNG sem perda
    try {
      var png = Dados + "/Texturas/GPU/" + Limpo(prefixo + "_" + chave) + ".png"; Pasta(Dados + "/Texturas/GPU");
      if (t is RenderTexture rt && rt.dimension == UnityEngine.Rendering.TextureDimension.Tex2DArray) {
        for (int s = 0; s < rt.volumeDepth; s++) File.WriteAllBytes(Proj + png.Replace(".png", "_camada" + s + ".png"), LerGpu(t, s));
        L($"  textura em matriz {t.name} ({rt.volumeDepth} camadas) lida da GPU"); return png.Replace(".png", "_camada*.png");
      }
      File.WriteAllBytes(Proj + png, LerGpu(t, 0)); texSalvas[arqNome] = null; L($"  textura {t.name} lida da GPU → {png}"); return png;
    } catch (Exception e) { L($"  FALTA textura {t.name}: {e.Message}"); return null; }
  }
  // lê a textura direto da GPU SEM criar RenderTexture/câmera (lei do Eduardo): AsyncGPUReadback da camada pedida
  static byte[] LerGpu(Texture t, int camada) {
    var req = UnityEngine.Rendering.AsyncGPUReadback.Request(t, 0, 0, t.width, 0, t.height, camada, 1, TextureFormat.RGBA32, null);
    req.WaitForCompletion();
    if (req.hasError) throw new Exception("leitura da GPU falhou");
    var c = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false, true);
    c.SetPixelData(req.GetData<byte>(), 0); c.Apply(false, false);
    var b = c.EncodeToPNG(); UnityEngine.Object.Destroy(c); return b;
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
    tex.wrapMode = original ? original.wrapMode : TextureWrapMode.Clamp; tex.filterMode = original ? original.filterMode : FilterMode.Bilinear; tex.Apply(false, false);
    return tex;
  }

  // ---------------- arquivos brutos do CDN de um asset (todas as versões/LODs) ----------------
  static int CopiarBruto(string assetId) {
    if (string.IsNullOrEmpty(assetId)) return 0;
    var guid = assetId.Contains("/") ? assetId.Substring(assetId.LastIndexOf('/') + 1) : assetId; int n = 0;
    foreach (var d in Directory.GetDirectories(Proj + "cache", guid, SearchOption.AllDirectories)) {
      var rel = d.Replace('\\', '/').Substring((Proj + "cache/").Length);
      foreach (var f in Directory.GetFiles(d, "*", SearchOption.AllDirectories)) {
        var dest = Bruto + "cache/" + rel + "/" + f.Replace('\\', '/').Substring(d.Replace('\\', '/').Length + 1);
        Directory.CreateDirectory(Path.GetDirectoryName(dest)); if (!File.Exists(dest)) { File.Copy(f, dest); n++; }
      }
    }
    return n;
  }

  // ---------------- diferença de malha (rosto) ----------------
  static JObject DifMalha(Foto antes, Foto depois) {
    var o = new JObject();
    if (depois.verts.Length != antes.verts.Length) { o["erro"] = $"topologia mudou ({antes.verts.Length} → {depois.verts.Length} vértices)"; return o; }
    var desl = new JArray(); int n = 0; float max = 0;
    for (int i = 0; i < antes.verts.Length; i++) {
      var d = depois.verts[i] - antes.verts[i]; if (d.sqrMagnitude < 1e-12f) continue;
      var p = antes.verts[i]; desl.Add(new JArray(i, R(p.x), R(p.y), R(p.z), R(d.x), R(d.y), R(d.z))); n++; max = Mathf.Max(max, d.magnitude);
    }
    o["vertices"] = n; o["maiorDeslocamentoCm"] = Math.Round(max * 100, 3); o["deslocamentos"] = desl;   // [índice, posição base xyz, delta xyz]
    var bs = new JObject();
    foreach (var kv in depois.bs) if (!antes.bs.TryGetValue(kv.Key, out var w0) || Mathf.Abs(w0 - kv.Value) > 1e-4f) bs[kv.Key] = Math.Round(kv.Value, 4);
    var novos = depois.bs.Keys.Except(antes.bs.Keys).ToList();
    o["blendshapesMudados"] = bs; o["blendshapesNovos"] = new JArray(novos);
    if (novos.Count > 0) o["framesNovos"] = FramesBlend(depois.malha, novos);
    var ossos = new JObject();
    foreach (var kv in depois.ossos) {
      if (!antes.ossos.TryGetValue(kv.Key, out var a)) { ossos[kv.Key] = new JObject { ["novo"] = true }; continue; }
      var b = kv.Value; if ((a.p - b.p).sqrMagnitude < 1e-12f && Quaternion.Angle(a.r, b.r) < 0.01f && (a.s - b.s).sqrMagnitude < 1e-10f) continue;
      ossos[kv.Key] = new JObject { ["dPos"] = V(b.p - a.p), ["rot"] = new JArray(R(b.r.x), R(b.r.y), R(b.r.z), R(b.r.w)), ["rotBase"] = new JArray(R(a.r.x), R(a.r.y), R(a.r.z), R(a.r.w)), ["escala"] = V(b.s), ["escalaBase"] = V(a.s) };
    }
    o["ossos"] = ossos;
    return o;
  }
  static JObject FramesBlend(Mesh m, List<string> nomes) {
    var o = new JObject(); var dv = new Vector3[m.vertexCount]; var dn = new Vector3[m.vertexCount]; var dt = new Vector3[m.vertexCount];
    foreach (var nome in nomes) {
      int s = m.GetBlendShapeIndex(nome); if (s < 0) continue; var fr = new JArray();
      for (int f = 0; f < m.GetBlendShapeFrameCount(s); f++) {
        m.GetBlendShapeFrameVertices(s, f, dv, dn, dt); var lista = new JArray();
        for (int i = 0; i < dv.Length; i++) if (dv[i].sqrMagnitude > 1e-12f || dn[i].sqrMagnitude > 1e-12f) lista.Add(new JArray(i, R(dv[i].x), R(dv[i].y), R(dv[i].z), R(dn[i].x), R(dn[i].y), R(dn[i].z)));
        fr.Add(new JObject { ["peso"] = m.GetBlendShapeFrameWeight(s, f), ["vertices"] = lista });
      }
      o[nome] = fr;
    }
    return o;
  }
  static double R(float x) => Math.Round(x, 6);
  static JArray V(Vector3 v) => new JArray(R(v.x), R(v.y), R(v.z));

  static void Gravar(string tipo, string id, string nome, JObject dados) {
    Pasta(Extras + "/" + tipo);
    dados["id"] = id; dados["nome"] = nome; dados["tipo"] = tipo; dados["extraidoEm"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
    File.WriteAllText(Proj + Extras + "/" + tipo + "/" + Limpo((id ?? nome).Replace('/', '_')) + ".json", dados.ToString(Formatting.Indented));
  }
  static bool Existe(string tipo, string id) => File.Exists(Proj + Extras + "/" + tipo + "/" + Limpo(id.Replace('/', '_')) + ".json");

  // aplica, fotografa nos dois corpos, desfaz; devolve (F, M) já com a diferença
  static string ultimoAviso;
  static async UniTask<(Foto bF, Foto dF, Foto bM, Foto dM)> Aplicar(Func<ManagedAvatar, UniTask> aplicar, Func<ManagedAvatar, UniTask> desfazer) {
    var bF = Tirar(avF); var sF = AssinTudo(avF); await aplicar(avF); var mF = await Assentar(avF, 1.5f, 25f, sF); var dF = Tirar(avF);
    var bM = Tirar(avM); var sM = AssinTudo(avM); await aplicar(avM); var mM = await Assentar(avM, 1.5f, 25f, sM); var dM = Tirar(avM);
    ultimoAviso = (mF ? "" : " [feminino NÃO mudou]") + (mM ? "" : " [masculino NÃO mudou]");
    if (desfazer != null) { var a1 = AssinTudo(avF); var a2 = AssinTudo(avM); await desfazer(avF); await desfazer(avM); await Assentar(avF, 1f, 20f, a1, 8f); await Assentar(avM, 1f, 20f, a2, 8f); }
    return (bF, dF, bM, dM);
  }
  static async UniTask Recarregar() { try { avF?.Dispose(); } catch { } try { avM?.Dispose(); } catch { } avF = await Carregar(SementeF, "ExtrasF", 0); avM = await Carregar(SementeM, "ExtrasM", 3); }

  static async UniTaskVoid Rodar() {
    try {
      Pasta(Extras); Directory.CreateDirectory(Bruto);
      L("login: " + await PipaVerse.Avatares.AvatarJogador.Entrar());
      Indexar(); await Recarregar();
      if (TotalV(avF) != 9571 || TotalV(avM) != 9571) { L($"PARADO: base incompleta (F {TotalV(avF)}, M {TotalV(avM)}; o certo é 9571)"); return; }
      L($"avatares de trabalho prontos: F {TotalV(avF)} verts / M {TotalV(avM)} verts; modos: {string.Join(",", modos)}");
      // material base inteiro (referência para todas as diferenças)
      { var fF = Tirar(avF); var fM = Tirar(avM); Gravar("Base", "materiais_base_feminino", "Materiais do corpo base feminino", new JObject { ["materiais"] = new JArray(fF.mats.Select(m => new JObject { ["material"] = m.material, ["shader"] = m.shader, ["props"] = MatJson(m, "base") })), ["blendshapes"] = JObject.FromObject(fF.bs), ["definicao"] = fF.def }); Gravar("Base", "materiais_base_masculino", "Materiais do corpo base masculino", new JObject { ["materiais"] = new JArray(fM.mats.Select(m => new JObject { ["material"] = m.material, ["shader"] = m.shader, ["props"] = MatJson(m, "base") })), ["blendshapes"] = JObject.FromObject(fM.bs), ["definicao"] = fM.def }); }

      if (modos.Contains("cores")) await Cores();
      if (modos.Contains("olhos")) await Olhos();
      if (modos.Contains("maquiagem")) await Maquiagem();
      if (modos.Contains("tatuagens")) await Tatuagens();
      if (modos.Contains("rosto")) await Rosto();
      if (modos.Contains("flair")) await Flair();
      if (modos.Contains("inventario")) await Inventario();
      if (modos.Contains("bruto")) {
        int n = 0; foreach (var f in Directory.GetFiles(Proj + "cache", "*", SearchOption.AllDirectories)) { var rel = f.Replace('\\', '/').Substring((Proj + "cache/").Length); var dest = Bruto + "cache/" + rel; Directory.CreateDirectory(Path.GetDirectoryName(dest)); if (!File.Exists(dest)) { File.Copy(f, dest); n++; } }
        L($"== cópia bruta do cache inteiro: +{n} arquivos em {Bruto}cache");
      }
      AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
      L("FIM");
    } catch (Exception e) { L("ERRO GERAL " + e); }
    finally { try { avF?.Dispose(); } catch { } try { avM?.Dispose(); } catch { } avF = avM = null; rodando = false; }
  }

  // ---------------- cores ----------------
  static async UniTask Cores() {
    var o = new JObject();
    foreach (ColorType ct in Enum.GetValues(typeof(ColorType))) {
      if (ct == ColorType.All) continue;
      List<IAvatarColor> l = null; try { l = await AvatarSdk.GetDefaultColorsAsync(ct); } catch (Exception e) { L($"  cores {ct}: {e.Message}"); }
      o[ct.ToString()] = new JArray((l ?? new List<IAvatarColor>()).Select(c => new JObject { ["tipo"] = c.Kind.ToString(), ["assetId"] = c.AssetId, ["cores"] = new JArray((c.Hexes ?? new Color[0]).Select(h => new JArray(R(h.r), R(h.g), R(h.b), R(h.a)))) }));
      L($"== cores {ct}: {l?.Count ?? 0}");
    }
    foreach (UserColorType ut in Enum.GetValues(typeof(UserColorType))) {
      try { var l = await AvatarSdk.GetUserColorsAsync(ut); o["conta_" + ut] = new JArray(l.Select(c => new JObject { ["tipo"] = c.Kind.ToString(), ["assetId"] = c.AssetId, ["cores"] = new JArray(c.Hexes.Select(h => new JArray(R(h.r), R(h.g), R(h.b), R(h.a)))) })); } catch (Exception e) { L($"  cores da conta {ut}: {e.Message}"); }
    }
    Gravar("Cores", "paletas_genies", "Todas as paletas de cor do Genies", o);
  }

  // ---------------- olhos: material MegaEyes inteiro de cada cor ----------------
  static async UniTask Olhos() {
    var l = await AvatarSdk.GetDefaultColorsAsync(ColorType.Eyes) ?? new List<IAvatarColor>();
    L($"== olhos: {l.Count}");
    foreach (var c in l) {
      var id = string.IsNullOrEmpty(c.AssetId) ? "olho_" + l.IndexOf(c) : c.AssetId;
      if (Existe("Olhos", id)) continue;
      try {
        var (bF, dF, bM, dM) = await Aplicar(a => AvatarSdk.SetColorAsync(a, c).AsUniTask(), null);
        var olhos = dF.mats.Select((m, i) => (m, i)).Where(x => x.m.shader.Contains("MegaEyes")).Select(x => new JObject { ["parte"] = x.i, ["material"] = x.m.material, ["props"] = MatJson(x.m, "olho") });
        Gravar("Olhos", id, id, new JObject { ["cores"] = new JArray(c.Hexes.Select(h => new JArray(R(h.r), R(h.g), R(h.b), R(h.a)))), ["materiaisOlho"] = new JArray(olhos), ["diferencaFeminino"] = DifMateriais(bF, dF, "olho"), ["diferencaMasculino"] = DifMateriais(bM, dM, "olho"), ["arquivosBrutos"] = CopiarBruto(id) });
        L($"  olho {id}: ok{ultimoAviso}");
      } catch (Exception e) { L($"  ERRO olho {id}: {e.Message}"); await Recarregar(); }
    }
    // volta para o olho padrão
    try { await Recarregar(); } catch { }
  }

  // ---------------- maquiagem ----------------
  static async UniTask Maquiagem() {
    foreach (AvatarMakeupCategory cat in Enum.GetValues(typeof(AvatarMakeupCategory))) {
      if (cat == AvatarMakeupCategory.All) continue;
      List<AvatarMakeupInfo> l = null; try { l = await AvatarSdk.GetDefaultMakeupByCategoryAsync(cat); } catch (Exception e) { L($"  maquiagem {cat}: {e.Message}"); }
      l ??= new List<AvatarMakeupInfo>();
      L($"== maquiagem {cat}: {l.Count}");
      foreach (var mk in l) {
        if (Existe("Maquiagem", mk.AssetId)) continue;
        try {
          var (bF, dF, bM, dM) = await Aplicar(a => AvatarSdk.EquipMakeupAsync(a, mk), a => AvatarSdk.UnEquipMakeupAsync(a, mk));
          var difF = DifMateriais(bF, dF, "maq_" + cat); var difM = DifMateriais(bM, dM, "maq_" + cat);
          var icone = mk.Icon ? SalvarTextura(mk.Icon.texture, "icone_maq") : null;
          Gravar("Maquiagem", mk.AssetId, mk.AssetId, new JObject { ["categoria"] = cat.ToString(), ["icone"] = icone, ["diferencaFeminino"] = difF, ["diferencaMasculino"] = difM, ["definicaoComMaquiagem"] = dF.def, ["arquivosBrutos"] = CopiarBruto(mk.AssetId) });
          L($"  {cat} ({mk.AssetId}): {difF.Sum(x => ((JObject)x["props"]).Count)} propriedades mudaram{ultimoAviso}");
        } catch (Exception e) { L($"  ERRO maquiagem {mk.AssetId}: {e.Message}"); await Recarregar(); }
      }
      AssetDatabase.SaveAssets();
    }
  }

  // ---------------- tatuagens ----------------
  static async UniTask Tatuagens() {
    List<AvatarTattooInfo> l = null; try { l = await AvatarSdk.GetDefaultTattoosAsync(); } catch (Exception e) { L($"  tatuagens: {e.Message}"); }
    l ??= new List<AvatarTattooInfo>();
    L($"== tatuagens: {l.Count}");
    // posição/rotação/escala de cada lugar do corpo (as 32 propriedades _TattooN*) no material da pele
    var pele = Tirar(avF).mats.FirstOrDefault(m => m.shader.Contains("MegaSkin"));
    if (pele != null) Gravar("Tatuagens", "lugares_no_corpo", "Os 8 lugares de tatuagem", new JObject { ["lugares"] = new JArray(Enum.GetNames(typeof(MegaSkinTattooSlot))), ["props"] = new JObject(pele.props.Where(kv => kv.Key.StartsWith("_Tattoo")).Select(kv => new JProperty(kv.Key, PropJson(kv.Value, "tat")))) });
    foreach (var t in l) {
      if (Existe("Tatuagens", t.AssetId)) continue;
      try {
        var slot = MegaSkinTattooSlot.LeftTopForearm;
        var antes = Directory.GetFiles(Proj + "cache", "*", SearchOption.AllDirectories).ToHashSet();
        var (bF, dF, bM, dM) = await Aplicar(a => AvatarSdk.EquipTattooAsync(a, t, slot), a => AvatarSdk.UnEquipTattooAsync(a, slot).AsUniTask());
        var novos = Directory.GetFiles(Proj + "cache", "*", SearchOption.AllDirectories).Where(f => !antes.Contains(f)).Select(f => f.Replace('\\', '/').Substring((Proj + "cache/").Length)).ToList();
        var guid = t.AssetId.Contains("/") ? t.AssetId.Substring(t.AssetId.LastIndexOf('/') + 1) : t.AssetId;
        var texturas = new JArray();
        foreach (var f in Directory.GetFiles(Proj + "cache", "*.ktx2", SearchOption.AllDirectories).Where(f => f.Replace('\\', '/').Contains("/" + guid + "/"))) {
          var tx = LerKtx2(f, null); if (!tx) continue; var nome = Limpo("tatuagem_" + guid + "_" + Path.GetFileNameWithoutExtension(f)); var cam = Dados + "/Texturas/" + nome + ".asset";
          if (!AssetDatabase.LoadAssetAtPath<Texture2D>(cam)) { tx.name = nome; AssetDatabase.CreateAsset(tx, cam); }
          texturas.Add(new JObject { ["arquivo"] = f.Replace('\\', '/').Substring((Proj + "cache/").Length), ["textura"] = cam, ["largura"] = LarguraKtx(f) });
        }
        // se não veio arquivo do CDN, lê a camada da matriz _Tattoos da GPU
        string gpu = null;
        if (texturas.Count == 0) { var p = dF.mats.FirstOrDefault(m => m.shader.Contains("MegaSkin"))?.props.GetValueOrDefault("_Tattoos"); if (p?.tex) { var png = Dados + "/Texturas/GPU/tatuagem_" + Limpo(guid) + ".png"; Pasta(Dados + "/Texturas/GPU"); File.WriteAllBytes(Proj + png, LerGpu(p.tex, (int)slot)); gpu = png; } }
        var icone = t.Icon ? SalvarTextura(t.Icon.texture, "icone_tat") : null;
        Gravar("Tatuagens", t.AssetId, t.AssetId, new JObject { ["icone"] = icone, ["texturas"] = texturas, ["texturaGpu"] = gpu, ["arquivosNovosNoCache"] = new JArray(novos), ["diferencaFeminino"] = DifMateriais(bF, dF, "tat"), ["definicaoComTatuagem"] = dF.def, ["arquivosBrutos"] = CopiarBruto(t.AssetId) });
        L($"  tatuagem ({t.AssetId}): {texturas.Count} arquivo(s) de textura{(gpu != null ? ", lida da GPU" : "")}{ultimoAviso}");
      } catch (Exception e) { L($"  ERRO tatuagem {t.AssetId}: {e.Message}"); await Recarregar(); }
    }
  }

  // ---------------- formatos do rosto ----------------
  static async UniTask Rosto() {
    var vistos = new HashSet<string>();
    foreach (var cat in new[] { AvatarFeatureCategory.Lips, AvatarFeatureCategory.Jaw, AvatarFeatureCategory.Nose, AvatarFeatureCategory.Eyes, (AvatarFeatureCategory)5, AvatarFeatureCategory.All }) {
      List<AvatarFeaturesInfo> l = null; try { l = await AvatarSdk.GetDefaultAvatarFeaturesByCategory(cat); } catch (Exception e) { L($"  rosto {(int)cat}: {e.Message}"); }
      l ??= new List<AvatarFeaturesInfo>();
      var nomeCat = (int)cat == 5 ? "Brow" : cat.ToString();
      L($"== rosto {nomeCat}: {l.Count}");
      foreach (var ft in l) {
        if (!vistos.Add(ft.AssetId) || Existe("Rosto", ft.AssetId)) continue;
        try {
          await Recarregar();   // cada formato parte do rosto padrão (equipar troca o formato da mesma região)
          var (bF, dF, bM, dM) = await Aplicar(a => AvatarSdk.SetAvatarFeatureAsync(a, ft).AsUniTask(), null);
          var mF = DifMalha(bF, dF); var mM = DifMalha(bM, dM);
          var icone = ft.Icon ? SalvarTextura(ft.Icon.texture, "icone_rosto") : null;
          Gravar("Rosto", ft.AssetId, ft.AssetId, new JObject { ["categoria"] = nomeCat, ["subcategorias"] = new JArray(ft.SubCategories ?? new List<string>()), ["icone"] = icone, ["feminino"] = mF, ["masculino"] = mM, ["materiaisFeminino"] = DifMateriais(bF, dF, "rosto"), ["definicao"] = dF.def, ["arquivosBrutos"] = CopiarBruto(ft.AssetId) });
          L($"  {nomeCat} ({ft.AssetId}): F {mF["vertices"]} vértices (máx {mF["maiorDeslocamentoCm"]} cm), {((JObject)mF["ossos"])?.Count ?? 0} ossos, blendshapes {((JObject)mF["blendshapesMudados"])?.Count ?? 0}; M {mM["vertices"]} vértices {mM["erro"]}");
        } catch (Exception e) { L($"  ERRO rosto {ft.AssetId}: {e.Message}"); await Recarregar(); }
      }
    }
    await Recarregar();
  }

  // ---------------- sobrancelhas e cílios: o Genies troca só a textura/material MegaFlair (a malha é a mesma) ----------------
  static async UniTask Flair() {
    foreach (var ht in new[] { HairType.Eyebrows, HairType.Eyelashes }) {
      var l = await AvatarSdk.GetDefaultHairAssets(ht) ?? new List<WearableAssetInfo>();
      L($"== {ht}: {l.Count}");
      foreach (var w in l) {
        if (Existe("Flair", w.AssetId)) continue;
        try {
          var (bF, dF, bM, dM) = await Aplicar(a => AvatarSdk.EquipHairAsync(a, w), null);
          var difF = DifMateriais(bF, dF, "flair"); var difM = DifMateriais(bM, dM, "flair");
          var flair = dF.mats.Select((m, i) => (m, i)).Where(x => x.m.shader.Contains("MegaFlair")).Select(x => new JObject { ["parte"] = x.i, ["material"] = x.m.material, ["props"] = MatJson(x.m, "flair") });
          var icone = w.Icon ? SalvarTextura(w.Icon.texture, "icone_flair") : null;
          Gravar("Flair", w.AssetId, w.Name, new JObject { ["categoria"] = ht.ToString(), ["icone"] = icone, ["materiaisFlair"] = new JArray(flair), ["diferencaFeminino"] = difF, ["diferencaMasculino"] = difM, ["malhaFeminino"] = DifMalha(bF, dF), ["definicao"] = dF.def, ["arquivosBrutos"] = CopiarBruto(w.AssetId) });
          L($"  {ht} '{w.Name}' ({w.AssetId}): {difF.Sum(x => ((JObject)x["props"]).Count)} propriedades mudaram{ultimoAviso}");
        } catch (Exception e) { L($"  ERRO {ht} {w.Name}: {e.Message}"); await Recarregar(); }
      }
      await Recarregar();
    }
  }

  // ---------------- inventário interno (animações, decoração, modelos, imagens, roupas internas) ----------------
  static async UniTask Inventario() {
    var tipoServ = AppDomain.CurrentDomain.GetAssemblies().Select(a => { try { return a.GetType("Genies.Inventory.IDefaultInventoryService"); } catch { return null; } }).FirstOrDefault(t => t != null);
    var tipoSM = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new Type[0]; } }).FirstOrDefault(t => t.Name == "ServiceManager" && t.GetMethods(BindingFlags.Public | BindingFlags.Static).Any(m => m.Name == "GetService"));
    if (tipoServ == null || tipoSM == null) { L($"  inventário: serviço não encontrado ({tipoServ}, {tipoSM})"); return; }
    var get = tipoSM.GetMethods(BindingFlags.Public | BindingFlags.Static).First(m => m.Name == "GetService" && m.IsGenericMethodDefinition).MakeGenericMethod(tipoServ);
    var serv = get.Invoke(null, get.GetParameters().Select(p => p.HasDefaultValue ? p.DefaultValue : null).ToArray());
    if (serv == null) { L("  inventário: serviço nulo"); return; }
    var asTask = typeof(UniTaskExtensions).GetMethods().First(m => m.Name == "AsTask" && m.IsGenericMethodDefinition);
    var tudo = new JObject();
    foreach (var metodo in new[] { "GetDefaultAnimationLibrary", "GetDefaultDecor", "GetDefaultModelLibrary", "GetDefaultImageLibrary", "GetDefaultAvatarFlair", "GetDefaultAvatarMakeup", "GetDefaultAvatarEyes", "GetDefaultAvatarBaseData", "GetDefaultAvatar", "GetDefaultColorPresets", "GetDefaultWearables", "GetUserWearables" }) {
      try {
        var mi = tipoServ.GetMethods().FirstOrDefault(m => m.Name == metodo); if (mi == null) { L($"  {metodo}: não existe"); continue; }
        var r = mi.Invoke(serv, mi.GetParameters().Select(p => p.HasDefaultValue ? p.DefaultValue : null).ToArray());
        var task = (Task)asTask.MakeGenericMethod(r.GetType().GetGenericArguments()[0]).Invoke(null, new[] { r });
        await task; var lista = task.GetType().GetProperty("Result").GetValue(task);
        var arr = JArray.FromObject(lista, JsonSerializer.Create(Js));
        tudo[metodo] = arr; L($"== inventário {metodo}: {arr.Count}");
        int brutos = 0; foreach (var it in arr) { var id = (string)it["AssetId"] ?? (string)it["assetId"]; brutos += CopiarBruto(id); foreach (var c in it["ChildAssets"] ?? new JArray()) brutos += CopiarBruto((string)c["AssetId"]); }
        if (brutos > 0) L($"  {brutos} arquivos brutos copiados");
      } catch (Exception e) { L($"  {metodo}: {e.GetBaseException().Message}"); }
    }
    Gravar("Inventario", "inventario_genies_completo", "Inventário interno completo do Genies", tudo);
  }

  static string Limpo(string s) { foreach (var ch in Path.GetInvalidFileNameChars()) s = s.Replace(ch, '_'); return s.Replace(' ', '_'); }
  static void Pasta(string caminho) { var partes = caminho.Split('/'); var atual = partes[0]; for (int i = 1; i < partes.Length; i++) { var prox = atual + "/" + partes[i]; if (!AssetDatabase.IsValidFolder(prox)) AssetDatabase.CreateFolder(atual, partes[i]); atual = prox; } }
}
