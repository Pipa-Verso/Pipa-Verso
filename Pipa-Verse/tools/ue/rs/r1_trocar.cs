// R1 (20/10/2026) — TROCA de todas as ruas/calçadas/guias/muros da Laje Nova pelo gerador único (tools/agentes_20-10/R1/py).
// Modo: "@ARG@" = SIMULAR (só confere e relata) ou APLICAR (faz tudo e salva a cena, numa chamada só). Só fora do Play.
//  1. confere: objetos, nº de vértices igual ao dump usado nos recortes/deltas, materiais
//  2. backup: cena .unity e rede_trafego.json em tools/agentes_20-10/R1/antes/
//  3. recortes (troca o conteúdo das malhas antigas pela versão sem nada dentro da pegada nova) e deltas (postes ornamentais, frente da laje)
//  4. apaga INTEIROS os objetos antigos de rua da Laje Nova (lista do manifesto) e os .asset deles que ninguém mais usa
//  5. cria MalhaViaria/LN_R1_Ruas/<quarteirão> com LODGroup (LOD0/1/2) + MeshCollider (LOD1 sem pintura) e o chão novo dos patamares
//  6. move postes/árvores para a faixa de serviço (fios e ramais acompanham), recua a Escada_Laje
//  7. copia rede_trafego.json; salva a cena; confere 0 blocos !u!115
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.Rendering;
using System.IO; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  const string R1 = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R1/";
  const string UB = R1 + "saida/unity/";
  const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1";
  class Sub { public string mat; public Vector3[] V, N; public Vector2[] UV; public int[] I; }
  static List<Sub> Ler(string arq) {
    var r = new List<Sub>();
    using (var b = new BinaryReader(File.OpenRead(arq))) {
      int ns = b.ReadInt32();
      for (int s = 0; s < ns; s++) {
        var sub = new Sub(); sub.mat = System.Text.Encoding.UTF8.GetString(b.ReadBytes(b.ReadInt32())); int nv = b.ReadInt32();
        sub.V = new Vector3[nv]; sub.N = new Vector3[nv]; sub.UV = new Vector2[nv];
        for (int i = 0; i < nv; i++) sub.V[i] = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle());
        for (int i = 0; i < nv; i++) sub.N[i] = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle());
        for (int i = 0; i < nv; i++) sub.UV[i] = new Vector2(b.ReadSingle(), b.ReadSingle());
        int ni = b.ReadInt32(); sub.I = new int[ni]; for (int i = 0; i < ni; i++) sub.I[i] = b.ReadInt32(); r.Add(sub); } }
    return r;
  }
  static Mesh Montar(string nome, List<Sub> subs, Transform t, bool semPintura = false) {
    var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var idx = new List<int[]>();
    foreach (var s in subs) {
      if (semPintura && (s.mat == "faixa_branca" || s.mat == "Faixa_amarela")) continue;
      int o = V.Count;
      for (int i = 0; i < s.V.Length; i++) { V.Add(t ? t.InverseTransformPoint(s.V[i]) : s.V[i]); N.Add(t ? t.InverseTransformDirection(s.N[i]).normalized : s.N[i]); U.Add(s.UV[i]); }
      idx.Add(s.I.Select(k => k + o).ToArray()); }
    var m = new Mesh { name = nome }; m.indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
    m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.subMeshCount = idx.Count;
    for (int s = 0; s < idx.Count; s++) m.SetTriangles(idx[s], s, false);
    m.RecalculateBounds(); m.RecalculateTangents(); return m;
  }
  static Mesh Salvar(Mesh m) {
    var cam = PASTA + "/" + m.name + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(cam)) AssetDatabase.DeleteAsset(cam);
    AssetDatabase.CreateAsset(m, cam); return m;
  }
  static Dictionary<string, Material> mats = new Dictionary<string, Material>();
  static Material Mat(string n) {
    if (mats.ContainsKey(n)) return mats[n];
    Material achado = null;
    foreach (var g in AssetDatabase.FindAssets("t:Material " + n)) { var p = AssetDatabase.GUIDToAssetPath(g); var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m && m.name == n) { achado = m; if (p.Contains("Ruas") || p.Contains("ReeloCity") || p.Contains("LajeNova")) break; } }
    mats[n] = achado; return achado;
  }
  static Material concreto;
  static Material Concreto() {   // concreto aparente (ambientCG grátis, mesmo do piso de concreto das ruas), UV em metros
    if (concreto) return concreto; var cam = PASTA + "/R1_Concreto_aparente.mat"; concreto = AssetDatabase.LoadAssetAtPath<Material>(cam);
    if (!concreto) { var b = Mat("Rua_Calcada") ?? Mat("Rua_Calcada_LajeNova"); concreto = new Material(b) { name = "R1_Concreto_aparente" };
      if (concreto.HasProperty("_BaseColor")) concreto.SetColor("_BaseColor", new Color(0.72f, 0.71f, 0.69f, 1));
      if (concreto.HasProperty("_Smoothness")) concreto.SetFloat("_Smoothness", 0.12f);
      AssetDatabase.CreateAsset(concreto, cam); }
    return concreto;
  }
  static Material MatR1(string n) => n == "LN_muro" ? Concreto() : Mat(n);
  static string Cam(Transform t) { string c = t.name; for (var p = t.parent; p; p = p.parent) c = p.name + "/" + c; return c; }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    bool aplicar = "@ARG@" == "APLICAR";
    var log = new System.Text.StringBuilder(); log.Append(aplicar ? "MODO APLICAR\n" : "MODO SIMULAR\n");
    var man = JObject.Parse(File.ReadAllText(UB + "manifesto.json"));
    var raiz = GameObject.Find("ReeloCityBairros").transform; var mv = raiz.Find("MalhaViaria"); var ln = raiz.Find("Bairro_LajeNova");
    // ---------- 1. conferências
    int erros = 0;
    var dump = (JObject)man["vert_dump"];
    foreach (var kv in dump) { var t = raiz.Find(kv.Key); if (!t) { log.Append($"FALTA {kv.Key}\n"); erros++; continue; }
      var msh = t.GetComponent<MeshFilter>().sharedMesh; if (msh.name.StartsWith("R1_")) continue;      // já trocada pelo R1: reaplica a partir do dump original
      int vv = msh.vertexCount; if (vv != (int)kv.Value) { log.Append($"MUDOU desde o dump: {kv.Key} {(int)kv.Value} -> {vv}\n"); erros++; } }
    int apagar_existem = 0; foreach (var a in man["apagar"]) if (raiz.Find((string)a)) apagar_existem++;
    log.Append($"apagar inteiros: {apagar_existem}/{man["apagar"].Count()} existem\n");
    int mov_ok = 0, mov_falta = 0; foreach (var m in man["mover"]) { if (GameObject.Find((string)m["obj"])) mov_ok++; else mov_falta++; }
    log.Append($"mover: {mov_ok} achados, {mov_falta} não achados\n");
    foreach (var n in new[] { "Rua_Asfalto_LajeNova", "Meio_fio.002", "Rua_Calcada_LajeNova", "LN_muro", "faixa_branca", "Faixa_amarela", "LN_piso" })
      if (!Mat(n)) { log.Append("SEM MATERIAL " + n + "\n"); erros++; }
    int nq = ((JObject)man["quarteiroes"]).Count; log.Append($"quarteirões novos: {nq}, chão: {man["chao"].Count()}, recortes: {((JObject)man["recortes"]).Count}\n");
    if (!aplicar || erros > 0) { if (erros > 0) log.Append($"ABORTADO: {erros} problema(s)\n"); File.WriteAllText(R1 + "saida/trocar_" + (aplicar ? "aplicar" : "simular") + ".log", log.ToString()); return log.ToString().Replace("\n", " | "); }
    // ---------- 2. backup
    var cena = mv.gameObject.scene; Directory.CreateDirectory(R1 + "antes");
    File.Copy(Path.GetFullPath(cena.path), R1 + "antes/ReeloCity_antes_R1.unity", true);
    File.Copy(Path.GetFullPath("Assets/PipaVerse/Resources/Trafego/rede_trafego.json"), R1 + "antes/rede_trafego_antes_R1.json", true);
    if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria", "LN_R1");
    // ---------- 3. recortes e deltas
    foreach (var kv in (JObject)man["recortes"]) {
      var t = raiz.Find(kv.Key); if (!t) { log.Append($"recorte {kv.Key}: objeto não existe mais (apagado) — pulado\n"); continue; } // 21/10 T26: Patio_Festival_Piso apagado
      var mf = t.GetComponent<MeshFilter>(); var velha = mf.sharedMesh; int nvVelha = velha.vertexCount; var subs = Ler(UB + (string)kv.Value);
      if (subs.Count != velha.subMeshCount && !velha.name.StartsWith("R1_")) { log.Append($"recorte {kv.Key}: nº de submalhas diferente ({subs.Count} x {velha.subMeshCount}) — pulado\n"); continue; }
      var m = Salvar(Montar("R1_" + kv.Key.Replace("/", "_"), subs, t)); mf.sharedMesh = m;
      var mc = t.GetComponent<MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = m; }
      if (kv.Key == "Bairro_LajeNova/Patamar_Medio" || kv.Key == "Bairro_LajeNova/Patamar_Alto") { var mrp = t.GetComponent<MeshRenderer>(); var ms = mrp.sharedMaterials; if (ms.Length > 1) { ms[1] = Concreto(); mrp.sharedMaterials = ms; } }
      log.Append($"recorte {kv.Key}: {nvVelha} -> {m.vertexCount} vért\n"); }
    if (man["deltas"] != null) foreach (var kv in (JObject)man["deltas"]) {
      var t = raiz.Find(kv.Key); var mf = t.GetComponent<MeshFilter>(); var m = Object.Instantiate(mf.sharedMesh); m.name = "R1_" + kv.Key.Replace("/", "_");
      var V = m.vertices; using (var b = new BinaryReader(File.OpenRead(UB + (string)kv.Value))) { int n = b.ReadInt32(); if (n != V.Length) { log.Append("delta com nº errado " + kv.Key + "\n"); continue; }
        for (int i = 0; i < n; i++) { var d = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle()); V[i] = t.InverseTransformPoint(d); } } // t35 12/11: DELTA_*.bin = POSIÇÃO FINAL no mundo (preparar_unity.grava_delta), não deslocamento; somar jogava a laje/postes/bandeirinhas a km (reaplicar não acumula)
      m.vertices = V; m.RecalculateBounds(); Salvar(m); mf.sharedMesh = m; var mc = t.GetComponent<MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = m; }
      log.Append($"delta {kv.Key}: ok\n"); }
    // ---------- 4. apagar inteiros (+ .asset sem outro uso)
    var uso = new Dictionary<Mesh, int>(); foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (f.sharedMesh) uso[f.sharedMesh] = uso.TryGetValue(f.sharedMesh, out var c) ? c + 1 : 1;
    foreach (var a in man["apagar"]) { var t = raiz.Find((string)a); if (!t) continue;
      var mf = t.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : null; var p = m ? AssetDatabase.GetAssetPath(m) : "";
      Object.DestroyImmediate(t.gameObject); log.Append($"apagado {(string)a}");
      if (m && p.StartsWith("Assets/PipaVerse/Cenario/ReeloCity/") && p.EndsWith(".asset") && uso.TryGetValue(m, out var u) && u == 1) { AssetDatabase.DeleteAsset(p); log.Append(" (+asset)"); }
      log.Append("\n"); }
    // ---------- 5. ruas novas por quarteirão com LOD
    var modelo = mv.Find("Asfalto"); var flags = GameObjectUtility.GetStaticEditorFlags(modelo.gameObject); int camada = modelo.gameObject.layer;
    var velhoPai = mv.Find("LN_R1_Ruas"); if (velhoPai) Object.DestroyImmediate(velhoPai.gameObject);
    var pai = new GameObject("LN_R1_Ruas").transform; pai.SetParent(mv, false);
    foreach (var kv in (JObject)man["quarteiroes"]) {
      var q = new GameObject(kv.Key); q.transform.SetParent(pai, false); q.layer = camada; GameObjectUtility.SetStaticEditorFlags(q, flags);
      var lods = new List<LOD>(); Mesh col = null;
      foreach (int k in kv.Value.Select(x => (int)x).OrderBy(x => x)) {
        var subs = Ler(UB + kv.Key + "_L" + k + ".bin"); var g = new GameObject(kv.Key + "_LOD" + k); g.transform.SetParent(q.transform, false); g.layer = camada; GameObjectUtility.SetStaticEditorFlags(g, flags);
        var m = Salvar(Montar(kv.Key + "_LOD" + k, subs, null)); g.AddComponent<MeshFilter>().sharedMesh = m; var mr = g.AddComponent<MeshRenderer>();
        mr.sharedMaterials = subs.Select(s => MatR1(s.mat)).ToArray(); mr.shadowCastingMode = k == 2 ? ShadowCastingMode.Off : ShadowCastingMode.On;
        lods.Add(new LOD(k == 0 ? 0.20f : k == 1 ? 0.06f : 0.005f, new Renderer[] { mr }));
        if (k == 1) col = Salvar(Montar(kv.Key + "_COL", subs, null, true)); }
      var lg = q.AddComponent<LODGroup>(); lg.SetLODs(lods.ToArray()); lg.RecalculateBounds();
      if (col) q.AddComponent<MeshCollider>().sharedMesh = col; }
    var mod2 = ln.Find("Patamar_Medio"); var flags2 = GameObjectUtility.GetStaticEditorFlags(mod2.gameObject);
    foreach (var c in man["chao"]) { var nome = (string)c; var velho = ln.Find(nome); if (velho) Object.DestroyImmediate(velho.gameObject);
      var g = new GameObject(nome); g.transform.SetParent(ln, true); g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.identity; g.layer = mod2.gameObject.layer; GameObjectUtility.SetStaticEditorFlags(g, flags2);
      var subs = Ler(UB + nome + ".bin"); var m = Salvar(Montar(nome, subs, g.transform)); g.AddComponent<MeshFilter>().sharedMesh = m;
      g.AddComponent<MeshRenderer>().sharedMaterials = subs.Select(s => Mat(s.mat)).ToArray(); g.AddComponent<MeshCollider>().sharedMesh = m; }
    log.Append($"criados {nq} quarteirões + {man["chao"].Count()} chãos\n");
    // ---------- 6. mover postes/árvores (+ fios e ramais), escada da laje
    var deltas = new List<(string id, Vector3 velho, Vector3 d)>();
    foreach (var mo in man["mover"]) { var go = GameObject.Find((string)mo["obj"]); if (!go) continue; var t = go.transform;
      if (mo["dz"] != null) { var rr = go.GetComponentInChildren<Renderer>(); if (rr && rr.bounds.min.z < 369.6f) { t.position += new Vector3(0, 0, (float)mo["dz"]); log.Append($"movido {t.name} dz {(float)mo["dz"]:F2}\n"); } continue; }
      if (mo["para"] == null || mo["para"].Type == JTokenType.Null) {
        if (((string)mo["obj"]).Contains("/CasasNovas/")) { log.Append($"REMOVIDA (sem recuo livre) {t.name}\n"); Object.DestroyImmediate(go); }
        else log.Append($"SEM LUGAR {t.name} (mantido)\n");
        continue; }
      var de = new Vector3((float)mo["de"][0], (float)mo["de"][1], (float)mo["de"][2]); var para = new Vector3((float)mo["para"][0], (float)mo["para"][1], (float)mo["para"][2]);
      var d = para - t.position; t.position = para; string id = t.name.Contains("Poste_RE_") ? "RE_" + t.name.Substring(t.name.LastIndexOf('_') + 1) : t.name.Contains("PosteEnergia_LN_") ? "LN_" + t.name.Substring(t.name.LastIndexOf('_') + 1) : null;
      if (id != null) deltas.Add((id, de, d)); }
    var posAtual = new Dictionary<string, Vector3>();
    foreach (Transform p in raiz.Find("RedeEletrica/RE_Postes")) posAtual["RE_" + p.name.Substring(p.name.LastIndexOf('_') + 1)] = p.position;
    foreach (Transform p in ln) if (p.name.StartsWith("PosteEnergia_LN_")) posAtual["LN_" + p.name.Substring(p.name.LastIndexOf('_') + 1)] = p.position;
    var dd = deltas.ToDictionary(x => x.id, x => x); int fios = 0;
    var cand = new List<MeshFilter>();
    foreach (var nome in new[] { "RedeEletrica/RE_Fiacao", "RedeEletrica/RE_Ramais", "Bairro_LajeNova" }) { var p = raiz.Find(nome); if (p) cand.AddRange(p.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name.StartsWith("Fios_") || f.name.StartsWith("Ramal_") || f.transform.parent.name.StartsWith("Fios_"))); }
    foreach (var f in cand) { if (!f.sharedMesh) continue; var nomeF = f.name.StartsWith("Fios_") ? f.name : f.transform.parent.name; var alvos = new List<(Vector3 a, Vector3 b, Vector3 d)>();
      var partes = nomeF.Split('_');
      if (nomeF.StartsWith("Fios_") && partes.Length >= 4) { string pre = partes[1]; string a = pre + "_" + partes[2].Split('.')[0], b = pre + "_" + partes[3].Split('.')[0];
        foreach (var (x, y) in new[] { (a, b), (b, a) }) if (dd.ContainsKey(x)) alvos.Add((dd[x].velho, dd.ContainsKey(y) ? dd[y].velho : (posAtual.ContainsKey(y) ? posAtual[y] : dd[x].velho + Vector3.right), dd[x].d)); }
      else { var V0 = f.sharedMesh.vertices.Select(v => f.transform.TransformPoint(v)).ToArray();
        foreach (var kv in dd) { var pv = kv.Value.velho; if (!V0.Any(v => new Vector2(v.x - pv.x, v.z - pv.z).magnitude < 1.5f)) continue;
          var longe = V0.OrderByDescending(v => new Vector2(v.x - pv.x, v.z - pv.z).magnitude).First(); alvos.Add((pv, longe, kv.Value.d)); } }
      if (alvos.Count == 0) continue;
      var m = Object.Instantiate(f.sharedMesh); m.name = "R1_" + Cam(f.transform).Replace("/", "_"); var V = m.vertices;
      for (int i = 0; i < V.Length; i++) { var w = f.transform.TransformPoint(V[i]);
        foreach (var (a, b, d) in alvos) { var ab = new Vector2(b.x - a.x, b.z - a.z); float tt = Mathf.Clamp01(Vector2.Dot(new Vector2(w.x - a.x, w.z - a.z), ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f)); w += d * (1 - tt); }
        V[i] = f.transform.InverseTransformPoint(w); }
      m.vertices = V; m.RecalculateBounds(); Salvar(m); f.sharedMesh = m; fios++; }
    log.Append($"postes movidos com fios: {deltas.Count}, fios/ramais ajustados: {fios}\n");
    // ---------- 7. tráfego + salvar
    File.Copy(UB + "rede_trafego.json", Path.GetFullPath("Assets/PipaVerse/Resources/Trafego/rede_trafego.json"), true);
    AssetDatabase.ImportAsset("Assets/PipaVerse/Resources/Trafego/rede_trafego.json", ImportAssetOptions.ForceUpdate);
    AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena);
    int n115 = File.ReadAllText(Path.GetFullPath(cena.path)).Split('\n').Count(l => l.StartsWith("--- !u!115"));
    log.Append($"cena salva={ok} blocos !u!115={n115}\n"); File.WriteAllText(R1 + "saida/trocar_aplicar.log", log.ToString());
    return log.ToString().Replace("\n", " | ");
  }
}
