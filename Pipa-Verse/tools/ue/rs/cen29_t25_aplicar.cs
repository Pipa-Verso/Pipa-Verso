// T25 rodada 2 (21/10/2026): aplica a saída do GERADOR R1 (gerar_r1.py, regra "gores entre níveis") nos quarteirões LN_R1 que mudaram.
// Edita os .asset das malhas NO LUGAR (mesmo GUID): LOD0/1/2 + colisor (LOD1 sem pintura), materiais por nome; confere ANTES que cada
// malha atual tem exatamente os vértices do pacote DE (ninguém mexeu). Depois move (só em Y) os objetos apoiados na calçada/asfalto
// que mudou de cota. Tudo numa chamada, com SaveScene no fim. Arquivo de controle: tools/agentes_21-10/T25_rampa/aplicar_29-10.txt
//   Q;<quarteirão>;<pasta DE>;<pasta PARA>      (pastas com <quarteirão>_L0/1/2.bin)
//   Y;<caminho do objeto>;<dy>
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.Rendering;
using System.IO; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string CTRL = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T25_rampa/aplicar_29-10.txt";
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
  static bool Pintura(Sub s) => s.mat == "faixa_branca" || s.mat == "Faixa_amarela";
  static void Encher(Mesh m, List<Sub> subs, bool semPintura) {
    var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var idx = new List<int[]>();
    foreach (var s in subs) { if (semPintura && Pintura(s)) continue;
      int o = V.Count; V.AddRange(s.V); N.AddRange(s.N); U.AddRange(s.UV); idx.Add(s.I.Select(k => k + o).ToArray()); }
    m.Clear(); m.indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
    m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.subMeshCount = idx.Count;
    for (int s = 0; s < idx.Count; s++) m.SetTriangles(idx[s], s, false);
    m.RecalculateBounds(); m.RecalculateTangents(); EditorUtility.SetDirty(m);
  }
  static int Conta(List<Sub> subs, bool semPintura) => subs.Where(s => !(semPintura && Pintura(s))).Sum(s => s.V.Length);
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play — nada feito";
    var log = new System.Text.StringBuilder(); var tarefas = new List<System.Action>(); UnityEngine.SceneManagement.Scene cena = default;
    var pai = GameObject.Find("MalhaViaria/LN_R1_Ruas"); if (!pai) return "ERRO: LN_R1_Ruas não achado — nada feito";
    cena = pai.scene;
    var linhas = File.ReadAllLines(CTRL).Where(l => l.Trim() != "" && !l.StartsWith("#")).ToList();
    // mapa nome do material (bin) -> Material (pelos quarteirões atuais: a ordem das submalhas é a do pacote DE)
    var mapa = new Dictionary<string, Material>();
    var pend = new List<(MeshFilter mf, MeshRenderer mr, List<Sub> para, string Q, int k)>(); var cols = new List<(MeshCollider mc, List<Sub> para, string Q, LODGroup lg)>();
    foreach (var l in linhas.Where(l => l.StartsWith("Q;"))) {
      var p = l.Split(';'); string Q = p[1], DE = p[2], PARA = p[3];
      var q = pai.transform.Find(Q); if (!q) return "ERRO: " + Q + " não achado — nada feito";
      List<Sub> de1 = null, para1 = null;
      for (int k = 0; k < 3; k++) {
        var t = q.Find(Q + "_LOD" + k); if (!t) return "ERRO: falta " + Q + "_LOD" + k + " — nada feito";
        var mf = t.GetComponent<MeshFilter>(); var mr = t.GetComponent<MeshRenderer>();
        var de = Ler(Path.Combine(DE, Q + "_L" + k + ".bin")); var para = Ler(Path.Combine(PARA, Q + "_L" + k + ".bin"));
        if (mf.sharedMesh.vertexCount != Conta(de, false)) return $"ERRO: {Q} LOD{k} tem {mf.sharedMesh.vertexCount} vértices, esperado {Conta(de, false)} (alguém mexeu?) — nada feito";
        if (mr.sharedMaterials.Length != de.Count) return $"ERRO: {Q} LOD{k} materiais {mr.sharedMaterials.Length} != {de.Count} — nada feito";
        for (int i = 0; i < de.Count; i++) if (!mapa.ContainsKey(de[i].mat) && mr.sharedMaterials[i]) mapa[de[i].mat] = mr.sharedMaterials[i];
        pend.Add((mf, mr, para, Q, k)); if (k == 1) { de1 = de; para1 = para; }
      }
      var mc = q.GetComponent<MeshCollider>(); if (!mc || !mc.sharedMesh) return "ERRO: " + Q + " sem colisor — nada feito";
      if (mc.sharedMesh.vertexCount != Conta(de1, true)) return $"ERRO: colisor de {Q} tem {mc.sharedMesh.vertexCount}, esperado {Conta(de1, true)} — nada feito";
      cols.Add((mc, para1, Q, q.GetComponent<LODGroup>()));
    }
    foreach (var x in pend) foreach (var s in x.para) if (!mapa.ContainsKey(s.mat)) return "ERRO: material sem mapa " + s.mat + " — nada feito";
    var mover = new List<(Transform t, float dy)>();
    foreach (var l in linhas.Where(l => l.StartsWith("Y;"))) {
      var p = l.Split(';'); var go = GameObject.Find(p[1]); if (!go) return "ERRO: objeto não achado " + p[1] + " — nada feito";
      mover.Add((go.transform, float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture)));
    }
    // ---- aplica (tudo conferido)
    foreach (var x in pend) { int a = x.mf.sharedMesh.vertexCount; Encher(x.mf.sharedMesh, x.para, false); x.mr.sharedMaterials = x.para.Select(s => mapa[s.mat]).ToArray();
      log.Append($"{x.Q} LOD{x.k}: {a}->{x.mf.sharedMesh.vertexCount}; "); }
    foreach (var c in cols) { var m = c.mc.sharedMesh; int a = m.vertexCount; Encher(m, c.para, true); c.mc.sharedMesh = null; c.mc.sharedMesh = m;
      if (c.lg) c.lg.RecalculateBounds(); log.Append($"{c.Q} COL {a}->{m.vertexCount}; "); }
    // postes que descem: fios e ramais presos neles acompanham (mesma regra do r1_trocar.cs: deslocamento d·(1 - t) ao longo do vão)
    var dd = new Dictionary<string, (Vector3 velho, Vector3 d)>();
    foreach (var (t, dy) in mover) { string id = t.name.Contains("Poste_RE_") ? "RE_" + t.name.Substring(t.name.LastIndexOf('_') + 1) : t.name.Contains("PosteEnergia_LN_") ? "LN_" + t.name.Substring(t.name.LastIndexOf('_') + 1) : null;
      if (id != null) dd[id] = (t.position, new Vector3(0, dy, 0)); }
    foreach (var (t, dy) in mover) { Undo.RecordObject(t, "t25"); t.position += new Vector3(0, dy, 0); EditorUtility.SetDirty(t); log.Append($"Y {t.name} {dy:+0.000;-0.000}; "); }
    int fios = 0; var raiz = GameObject.Find("ReeloCityBairros");
    if (dd.Count > 0 && raiz) {
      var posAtual = new Dictionary<string, Vector3>(); var rp = raiz.transform.Find("RedeEletrica/RE_Postes");
      if (rp) foreach (Transform p in rp) posAtual["RE_" + p.name.Substring(p.name.LastIndexOf('_') + 1)] = p.position;
      var cand = new List<MeshFilter>();
      foreach (var nome in new[] { "RedeEletrica/RE_Fiacao", "RedeEletrica/RE_Ramais", "Bairro_LajeNova" }) { var p = raiz.transform.Find(nome); if (p) cand.AddRange(p.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name.StartsWith("Fios_") || f.name.StartsWith("Ramal_") || (f.transform.parent && f.transform.parent.name.StartsWith("Fios_")))); }
      foreach (var f in cand) { if (!f.sharedMesh) continue; var nomeF = f.name.StartsWith("Fios_") ? f.name : f.transform.parent.name; var alvos = new List<(Vector3 a, Vector3 b, Vector3 d)>(); var partes = nomeF.Split('_');
        if (nomeF.StartsWith("Fios_") && partes.Length >= 4) { string pre = partes[1]; string a = pre + "_" + partes[2].Split('.')[0], b = pre + "_" + partes[3].Split('.')[0];
          foreach (var (x, y) in new[] { (a, b), (b, a) }) if (dd.ContainsKey(x)) alvos.Add((dd[x].velho, dd.ContainsKey(y) ? dd[y].velho : (posAtual.ContainsKey(y) ? posAtual[y] : dd[x].velho + Vector3.right), dd[x].d)); }
        else { var V0 = f.sharedMesh.vertices.Select(v => f.transform.TransformPoint(v)).ToArray();
          foreach (var kv in dd) { var pv = kv.Value.velho; if (!V0.Any(v => new Vector2(v.x - pv.x, v.z - pv.z).magnitude < 1.5f)) continue;
            var longe = V0.OrderByDescending(v => new Vector2(v.x - pv.x, v.z - pv.z).magnitude).First(); alvos.Add((pv, longe, kv.Value.d)); } }
        if (alvos.Count == 0) continue;
        var m = Object.Instantiate(f.sharedMesh); var cam = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/T25_" + f.GetInstanceID().ToString("X") + "_" + f.name.Replace("/", "_").Replace(".", "_") + ".asset";
        m.name = Path.GetFileNameWithoutExtension(cam); var V = m.vertices;
        for (int i = 0; i < V.Length; i++) { var w = f.transform.TransformPoint(V[i]);
          foreach (var (a, b, d) in alvos) { var ab = new Vector2(b.x - a.x, b.z - a.z); float tt = Mathf.Clamp01(Vector2.Dot(new Vector2(w.x - a.x, w.z - a.z), ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f)); w += d * (1 - tt); }
          V[i] = f.transform.InverseTransformPoint(w); }
        m.vertices = V; m.RecalculateBounds(); AssetDatabase.CreateAsset(m, cam); f.sharedMesh = m; EditorUtility.SetDirty(f); fios++; log.Append($"fio {f.name}; "); } }
    log.Append($"| fios/ramais ajustados {fios} ");
    AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena);
    int n115 = File.ReadAllText(Path.GetFullPath(cena.path)).Split('\n').Count(l => l.StartsWith("--- !u!115"));
    log.Append($"| quarteirões {cols.Count}, objetos movidos {mover.Count}, cena salva={ok}, blocos !u!115={n115}");
    return log.ToString();
  }
}
