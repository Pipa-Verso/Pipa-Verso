// 13/10/2026 — Etapa 1 do Genies offline: pega o avatar do JOGADOR montado pelo Genies (em Play) e salva tudo como assets
// nossos (malha, ossos, blendshapes, materiais, texturas originais KTX2 lidas do cache, Avatar humanoide) num prefab que
// não depende do SDK nem da internet. Coloca uma cópia do prefab ao lado do jogador para comparar.
using UnityEngine; using UnityEditor; using System; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string Projeto = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/";
  const string Base = "Assets/PipaVerse/AvataresOffline";
  static StringBuilder log;
  static Dictionary<string, string> indiceKtx;            // "hash.nome" -> caminho do .ktx2 (melhor lod)
  static Dictionary<Texture, Texture> texturas = new Dictionary<Texture, Texture>();

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    log = new StringBuilder(); texturas.Clear();
    var av = UnityEngine.Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None)
      .FirstOrDefault(a => a.Raiz != null && a.GetComponent<PipaVerse.Jogo>() != null);
    if (av == null) return "jogador Genies não está pronto";
    string nome = "Jogador", pasta = Base + "/" + nome;
    if (AssetDatabase.IsValidFolder(pasta)) AssetDatabase.DeleteAsset(pasta);
    Pasta(pasta + "/Texturas"); Pasta(pasta + "/Materiais"); Pasta(pasta + "/Malhas");
    Indexar();
    var orig = av.Raiz;
    LerOriginaisTingir(orig);
    // 1) hierarquia limpa (só Transforms), mesma pose de agora
    var mapa = new Dictionary<Transform, Transform>();
    var copia = Copiar(orig, null, mapa);
    copia.name = "Genies_" + nome;
    // 2) renderers
    int nSmr = 0;
    foreach (var r in orig.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
      if (!r.sharedMesh || r.sharedMesh.vertexCount < 50) continue;
      if (!mapa.ContainsKey(r.transform)) continue;
      var malha = UnityEngine.Object.Instantiate(r.sharedMesh); malha.name = nome + "_" + r.name;
      AssetDatabase.CreateAsset(malha, pasta + "/Malhas/" + malha.name + ".asset");
      var mats = new Material[r.sharedMaterials.Length];
      for (int i = 0; i < mats.Length; i++) mats[i] = CopiarMaterial(Original(r.sharedMaterials[i]), pasta, nome + "_" + i);
      var dst = mapa[r.transform].gameObject.AddComponent<SkinnedMeshRenderer>();
      dst.sharedMesh = malha; dst.sharedMaterials = mats;
      dst.bones = r.bones.Select(b => b != null && mapa.ContainsKey(b) ? mapa[b] : null).ToArray();
      dst.rootBone = r.rootBone != null && mapa.ContainsKey(r.rootBone) ? mapa[r.rootBone] : null;
      dst.localBounds = r.localBounds; dst.updateWhenOffscreen = false;
      dst.shadowCastingMode = r.shadowCastingMode; dst.receiveShadows = r.receiveShadows;
      for (int i = 0; i < malha.blendShapeCount; i++) dst.SetBlendShapeWeight(i, r.GetBlendShapeWeight(i));
      int nulos = dst.bones.Count(b => b == null); if (nulos > 0) log.Append($"AVISO {r.name}: {nulos} ossos sem par\n");
      nSmr++;
      log.Append($"malha {malha.name}: {malha.vertexCount} verts, {malha.subMeshCount} partes, {malha.blendShapeCount} blendshapes, {dst.bones.Length} ossos\n");
    }
    // 3) Animator + Avatar humanoide reconstruído na cópia
    var an = orig.GetComponentsInChildren<Animator>(true).FirstOrDefault(a => a.avatar != null && a.avatar.isHuman);
    if (an != null && mapa.ContainsKey(an.transform)) {
      var alvo = mapa[an.transform].gameObject;
      var avatar = AvatarBuilder.BuildHumanAvatar(alvo, an.avatar.humanDescription);
      avatar.name = nome + "_Avatar";
      log.Append($"avatar humanoide: valido={avatar.isValid} humano={avatar.isHuman}\n");
      AssetDatabase.CreateAsset(avatar, pasta + "/" + nome + "_Avatar.asset");
      var a2 = alvo.AddComponent<Animator>(); a2.avatar = avatar; a2.applyRootMotion = false; a2.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    } else log.Append("AVISO: sem Animator humanoide\n");
    // 4) prefab
    var caminhoPrefab = pasta + "/Genies_" + nome + ".prefab";
    PrefabUtility.SaveAsPrefabAsset(copia.gameObject, caminhoPrefab);
    UnityEngine.Object.Destroy(copia.gameObject);
    AssetDatabase.SaveAssets();
    // 5) cópia ao lado do jogador para comparar
    var velho = GameObject.Find("Comparar_Genies_Offline"); if (velho) UnityEngine.Object.Destroy(velho);
    var pf = AssetDatabase.LoadAssetAtPath<GameObject>(caminhoPrefab);
    var inst = UnityEngine.Object.Instantiate(pf, orig.position + orig.right * 1.0f, orig.rotation);
    inst.name = "Comparar_Genies_Offline";
    log.Insert(0, $"OK prefab {caminhoPrefab} smr={nSmr} texturas={texturas.Count}\n");
    File.WriteAllText(Projeto + "../tools/ue/genies_extrair.txt", log.ToString());
    return log.ToString();
  }

  // o TingirRoupas (nosso) troca pele/cabelo por cópias foscas e roupas por cópias com tecido: o prefab guarda o ORIGINAL do
  // Genies, e o TingirRoupas refaz o acabamento em tempo de jogo, como hoje
  static Dictionary<Material, Material> originais = new Dictionary<Material, Material>();
  static void LerOriginaisTingir(Transform raiz) {
    originais.Clear();
    var tg = raiz.GetComponent<PipaVerse.Avatares.TingirRoupas>(); if (tg == null) { log.Append("sem TingirRoupas\n"); return; }
    var fl = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
    if (tg.GetType().GetField("foscos", fl)?.GetValue(tg) is Dictionary<Material, Material> foscos) foreach (var kv in foscos) originais[kv.Key] = kv.Value;
    if (tg.GetType().GetField("pecas", fl)?.GetValue(tg) is System.Collections.IDictionary pecas)
      foreach (System.Collections.DictionaryEntry kv in pecas) { var o = kv.Value.GetType().GetField("orig", fl | System.Reflection.BindingFlags.Public)?.GetValue(kv.Value) as Material; if (o != null) originais[(Material)kv.Key] = o; }
    log.Append($"originais do TingirRoupas: {originais.Count}\n");
  }
  static Material Original(Material m) => m != null && originais.TryGetValue(m, out var o) && o != null ? o : m;

  static Transform Copiar(Transform o, Transform pai, Dictionary<Transform, Transform> mapa) {
    var go = new GameObject(o.name); var t = go.transform;
    t.SetParent(pai, false);
    t.localPosition = o.localPosition; t.localRotation = o.localRotation; t.localScale = o.localScale;
    go.SetActive(o.gameObject.activeSelf); go.layer = o.gameObject.layer;
    mapa[o] = t;
    foreach (Transform c in o) Copiar(c, t, mapa);
    return t;
  }

  static Material CopiarMaterial(Material m, string pasta, string nome) {
    if (m == null) return null;
    var c = new Material(m); c.name = nome + "_" + Limpo(m.name);
    foreach (var p in m.GetTexturePropertyNames()) {
      var t = m.GetTexture(p); if (t == null) continue;
      c.SetTexture(p, Textura(t, pasta));
    }
    var caminho = AssetDatabase.GenerateUniqueAssetPath(pasta + "/Materiais/" + c.name + ".mat");
    AssetDatabase.CreateAsset(c, caminho);
    return c;
  }

  static Texture Textura(Texture t, string pasta) {
    if (texturas.TryGetValue(t, out var pronto)) return pronto;
    Texture res = null;
    if (!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(t))) res = t;            // já é asset local (pacote): mantém
    else if (t is RenderTexture) { res = null; log.Append($"rendertexture {t.name} -> vazio\n"); }
    else {
      var chave = t.name.EndsWith(".png") ? t.name.Substring(0, t.name.Length - 4) : t.name;
      if (indiceKtx.TryGetValue(chave, out var arq)) {
        var tex = LerKtx2(arq, t);
        if (tex != null) {
          tex.name = Limpo(chave);
          AssetDatabase.CreateAsset(tex, AssetDatabase.GenerateUniqueAssetPath(pasta + "/Texturas/" + tex.name + ".asset"));
          res = tex;
        }
      } else log.Append($"FALTA no cache: {t.name} ({t.width}x{t.height})\n");
    }
    texturas[t] = res;
    return res;
  }

  static Texture2D LerKtx2(string arq, Texture original) {
    var b = File.ReadAllBytes(arq);
    uint vk = BitConverter.ToUInt32(b, 12); int w = (int)BitConverter.ToUInt32(b, 20), h = (int)BitConverter.ToUInt32(b, 24);
    int niveis = Math.Max(1, (int)BitConverter.ToUInt32(b, 40)); uint super = BitConverter.ToUInt32(b, 44);
    if (super != 0) { log.Append($"KTX2 supercomprimido ({super}) não suportado: {arq}\n"); return null; }
    TextureFormat fmt; bool linear;
    switch (vk) {
      case 145: fmt = TextureFormat.BC7; linear = true; break;
      case 146: fmt = TextureFormat.BC7; linear = false; break;
      case 141: case 142: fmt = TextureFormat.BC5; linear = true; break;
      case 131: case 133: fmt = TextureFormat.DXT1; linear = true; break;
      case 132: case 134: fmt = TextureFormat.DXT1; linear = false; break;
      case 137: fmt = TextureFormat.DXT5; linear = true; break;
      case 138: fmt = TextureFormat.DXT5; linear = false; break;
      case 37: fmt = TextureFormat.RGBA32; linear = true; break;
      case 43: fmt = TextureFormat.RGBA32; linear = false; break;
      default: log.Append($"vkFormat {vk} desconhecido: {arq}\n"); return null;
    }
    using var ms = new MemoryStream();
    for (int i = 0; i < niveis; i++) {
      long off = (long)BitConverter.ToUInt64(b, 80 + i * 24), len = (long)BitConverter.ToUInt64(b, 88 + i * 24);
      ms.Write(b, (int)off, (int)len);
    }
    var tex = new Texture2D(w, h, fmt, niveis, linear);
    tex.LoadRawTextureData(ms.ToArray());
    tex.wrapMode = original.wrapMode; tex.filterMode = original.filterMode; tex.anisoLevel = Math.Max(1, original.anisoLevel);
    tex.Apply(false, false);
    return tex;
  }

  static void Indexar() {
    indiceKtx = new Dictionary<string, string>();
    var raiz = Projeto + "cache";
    foreach (var f in Directory.GetFiles(raiz, "*.ktx2", SearchOption.AllDirectories)) {
      var n = Path.GetFileName(f); n = n.Substring(0, n.Length - 5);              // tira .ktx2
      var p = n.LastIndexOf('.'); if (p > 0) n = n.Substring(0, p);              // tira .bc7/.bc5
      var lod = f.Replace('\\', '/').Contains("/lod0/") ? 0 : f.Replace('\\', '/').Contains("/lod1/") ? 1 : 2;
      if (!indiceKtx.TryGetValue(n, out var atual) || Lod(atual) > lod) indiceKtx[n] = f;
    }
  }
  static int Lod(string f) { f = f.Replace('\\', '/'); return f.Contains("/lod0/") ? 0 : f.Contains("/lod1/") ? 1 : 2; }
  static string Limpo(string s) { foreach (var ch in Path.GetInvalidFileNameChars()) s = s.Replace(ch, '_'); return s.Replace(' ', '_').Replace('/', '_'); }
  static void Pasta(string caminho) {
    var partes = caminho.Split('/'); var atual = partes[0];
    for (int i = 1; i < partes.Length; i++) { var prox = atual + "/" + partes[i]; if (!AssetDatabase.IsValidFolder(prox)) AssetDatabase.CreateFolder(atual, partes[i]); atual = prox; }
  }
}
