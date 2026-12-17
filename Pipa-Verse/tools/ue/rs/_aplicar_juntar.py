import io
j = io.open('_juntar_trecho.txt', encoding='utf-8').read()

# ---------- extrator de peças ----------
p = 'catalogo_extrair2.cs'; s = io.open(p, encoding='utf-8').read()
s = s.replace('  // ---------- foto da malha do avatar num instante ----------', j + '  // ---------- foto da malha do avatar num instante ----------', 1)
a = s.index('  static Foto Tirar(ManagedAvatar a) {'); b = s.index('  static async UniTask<bool> EsperarNova(')
s = s[:a] + '''  static Foto Tirar(ManagedAvatar a) {
    var (malha, mats, ossos, mr, raiz) = Juntar(a);
    var f = new Foto { r = null, malha = malha, mats = mats, tr = ossos, mr = mr, raiz = raiz };
    f.sig = f.mats.Select(Sig).ToArray(); f.ossos = f.tr.Select(x => x ? x.name : null).ToArray(); f.bind = f.malha.bindposes;
    try { f.defIds = Newtonsoft.Json.Linq.JObject.Parse(a.GetDefinition())["equippedAssetIds"].Select(x => (string)x).ToList(); } catch { f.defIds = new List<string>(); }
    return f;
  }
''' + s[b:]
a = s.index('  static async UniTask<bool> EsperarNova('); b = s.index('  // ---------- chaves de tri')
s = s[:a] + '''  static async UniTask<bool> EsperarNova(ManagedAvatar a, string antes, float limite = 40f) {
    float t = 0, estavel = 0; string ultima = null;
    while (t < limite) {
      await UniTask.Yield(); t += Time.unscaledDeltaTime;
      var s = Assin(a);
      if (string.IsNullOrEmpty(s) || s == antes) { estavel = 0; continue; }
      if (s != ultima) { ultima = s; estavel = 0; continue; }
      estavel += Time.unscaledDeltaTime; if (estavel > 1.5f) return true;
    }
    return false;
  }

''' + s[b:]
rep = [
 ('while ((Smr(a) == null || Smr(a).sharedMesh.vertexCount < 50) && t < 60)', 'while (TotalV(a) < 9000 && t < 60)'),
 ('if (Smr(av).sharedMesh.vertexCount != 9571)', 'if (TotalV(av) != 9571)'), ('+ Smr(av).sharedMesh.vertexCount', '+ TotalV(av)'),
 ('if (Smr(avM).sharedMesh.vertexCount != 9571)', 'if (TotalV(avM) != 9571)'), ('+ Smr(avM).sharedMesh.vertexCount', '+ TotalV(avM)'),
 ('var antes = Smr(a).sharedMesh; await vestir(a);', 'var antes = Assin(a); await vestir(a);'),
 ('var m2 = Smr(a).sharedMesh; await tirar(a); await EsperarNova(a, m2, 15f);', 'var m2 = Assin(a); await tirar(a); await EsperarNova(a, m2, 15f);'),
 ('if (Smr(a).sharedMesh.vertexCount != baseF.malha.vertexCount)', 'if (TotalV(a) != baseF.malha.vertexCount)'),
]
for x, y in rep:
    n = s.count(x)
    if n == 0: print('NAO ACHOU:', x)
    s = s.replace(x, y)
io.open(p, 'w', encoding='utf-8').write(s)

# ---------- extrator de extras ----------
p = 'catalogo_extras.cs'; s = io.open(p, encoding='utf-8').read()
s = s.replace('  // ---------------- avatar de trabalho ----------------', j + '  // ---------------- avatar de trabalho ----------------', 1)
a = s.index('  static Foto Tirar(ManagedAvatar a) {'); b = s.index('  static string SafeDef(')
s = s[:a] + '''  static Foto Tirar(ManagedAvatar a) {
    var (malha, mats, ossos, mr, raiz) = Juntar(a); var f = new Foto { malha = malha, def = SafeDef(a) };
    foreach (var m in mats) f.mats.Add(FotoMaterial(m));
    f.verts = malha.vertices; f.uv = malha.uv; f.bs = PesosBlend(a);
    foreach (var t in a.Root.GetComponentsInChildren<Transform>(true)) if (!f.ossos.ContainsKey(t.name)) f.ossos[t.name] = (t.localPosition, t.localRotation, t.localScale);
    return f;
  }
''' + s[b:]
rep = [
 ('while ((Smr(a) == null || Smr(a).sharedMesh.vertexCount < 50) && t < 60)', 'while (TotalV(a) < 9000 && t < 60)'),
 ('var r = Smr(a); var assin = r ? r.sharedMesh.GetInstanceID() + ":" + string.Join(",", r.sharedMaterials.Select(m => m ? m.GetInstanceID() + "/" + AssinaturaMat(m) : "-")) : "";',
  'var assin = string.Join("|", Smrs(a).Select(r => r.sharedMesh.GetInstanceID() + ":" + string.Join(",", r.sharedMaterials.Select(m => m ? m.GetInstanceID() + "/" + AssinaturaMat(m) : "-"))));'),
 ('if (Smr(avF).sharedMesh.vertexCount != 9571 || Smr(avM).sharedMesh.vertexCount != 9571) { L($"PARADO: base incompleta (F {Smr(avF).sharedMesh.vertexCount}, M {Smr(avM).sharedMesh.vertexCount}; o certo é 9571)"); return; }',
  'if (TotalV(avF) != 9571 || TotalV(avM) != 9571) { L($"PARADO: base incompleta (F {TotalV(avF)}, M {TotalV(avM)}; o certo é 9571)"); return; }'),
 ('L($"avatares de trabalho prontos: F {Smr(avF).sharedMesh.vertexCount} verts / M {Smr(avM).sharedMesh.vertexCount} verts;', 'L($"avatares de trabalho prontos: F {TotalV(avF)} verts / M {TotalV(avM)} verts;'),
]
for x, y in rep:
    n = s.count(x)
    if n == 0: print('NAO ACHOU (extras):', x[:80])
    s = s.replace(x, y)
io.open(p, 'w', encoding='utf-8').write(s)
print('ok')
