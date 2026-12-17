// ITEM 11 (lote 02/12/2026) — Eduardo: "os poste tem um no meio da calçada, e tbm tao sem os fios".
// Aprovado: poste no meio da calçada vai para a beira (0,8 m da guia, braço da luminária virado para a rua, como os outros da fileira)
// e todo poste de ENERGIA sem fio do mesmo modelo (PosteGLB / LIB_Poste_rua / Postes: cruzeta + luminária, o modelo da rede da Vila)
// ganha fio aéreo ligado na rede (lei fios-sempre-aéreos; regra dos vãos do T12/I08c/item 02 do lote 01/12).
// Plano pela conta (tools/pedidos_2026-12-02/11_poste_calcada/plano11.py -> plano11_unity.txt):
//   M|caminho|x|y|z|ruaX|ruaZ   mover o poste e virar o braço para a rua
//   P|Poste_RE_09NN|x|y|z|bx|bz  poste de energia novo (cópia do Poste_RE de calçada com luminária), braço para (bx, bz)
//   V|A|B|L                       vão novo (BT + 2 telecom, como o I02/I08c) entre A e B (caminho na cena ou Poste_RE_NNNN)
// Roda FORA do Play pelo tools/rs.sh:  bash tools/rs.sh "<este arquivo>" 900
// Modo: item11_modo.txt ("medir" padrão / "aplicar"). "aplicar" exige tools/.trava_unity/dono.txt com "item11", a ReeloCity sem
// mudança por gravar e zero problema no medir. Grava Assets/PipaVerse/Cenario/RedeEletrica/I11/*.asset + a cena fonte
// (cópia antes em antes/ReeloCity_antes_item11_<md5>.unity).
// Conferência no medir (no editor, colisores reais): cada cabo (reta entre as pontas, em 8 trechos da catenária) não pode bater em
// colisor que não seja poste/fio/chão/rua/vegetação; ponto de fixação do PosteGLB achado pela malha (cruzeta = face plana mais baixa
// acima de 5 m que se espalha ≥ 1,5 m, como o cruzeta.py do P05).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Linq; using System.Text; using System.Collections.Generic; using System.IO; using System.Text.RegularExpressions;
using System.Globalization;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-02/11_poste_calcada/";
  const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string PASTA = "Assets/PipaVerse/Cenario/RedeEletrica/I11";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  const float TOPO = 9.3f, Z_BT = 7.3f, Z_TEL1 = 6.2f, Z_TEL2 = 5.9f;
  static readonly CultureInfo CI = CultureInfo.InvariantCulture;
  static float F(string s) => float.Parse(s, CI);
  static float Larg(float z) { float t = Mathf.Max(0f, z) / TOPO; return 0.16f + (0.07f - 0.16f) * t; }
  static string Md5(string p) { using (var m = System.Security.Cryptography.MD5.Create()) return string.Concat(m.ComputeHash(File.ReadAllBytes(p)).Select(b => b.ToString("x2"))); }
  static Vector3 LocalRE(string q) {
    switch (q) {
      case "bt": return new Vector3(-(Larg(Z_BT) + 0.07f), 0f, Z_BT + 0.1f);
      case "tel1": return new Vector3(-(Larg(Z_TEL1) + 0.07f), 0f, Z_TEL1);
      default: return new Vector3(-(Larg(Z_TEL2) + 0.07f), 0f, Z_TEL2);
    }
  }
  static bool EhRE(Transform p) => p.name.StartsWith("Poste_RE_");
  static bool EhLN(Transform p) => p.name.StartsWith("PosteEnergia_LN_");

  // ---- PosteGLB: cruzeta e fuste pela malha (no espaço local do poste)
  class Glb { public Vector3 cruz; public Vector2 fuste; public float raio; public float topo; public Vector2 braco; }
  static readonly Dictionary<Transform, Glb> cacheGlb = new Dictionary<Transform, Glb>();
  static Glb GlbDe(Transform p) {
    if (cacheGlb.TryGetValue(p, out var g)) return g;
    var W = new List<Vector3>();
    foreach (var mf in p.GetComponentsInChildren<MeshFilter>(true)) {
      if (mf.sharedMesh == null || mf.name.EndsWith("_colisor")) continue;
      var M = p.worldToLocalMatrix * mf.transform.localToWorldMatrix;
      foreach (var v in mf.sharedMesh.vertices) W.Add(M.MultiplyPoint3x4(v));
    }
    if (W.Count == 0) { cacheGlb[p] = null; return null; }
    var fu = W.Where(v => v.y > 3f && v.y < 6.8f).ToList();
    var c = fu.Count > 0 ? new Vector2(Med(fu.Select(v => v.x)), Med(fu.Select(v => v.z))) : Vector2.zero;
    float r = fu.Count > 0 ? Med(fu.Select(v => new Vector2(v.x - c.x, v.z - c.y).magnitude)) : 0.12f;
    var niveis = new List<float>();
    foreach (var y in W.Where(v => v.y > 5f).Select(v => Mathf.Round(v.y * 100f) / 100f).Distinct().OrderBy(y => y)) {
      var m = W.Where(v => Mathf.Abs(v.y - y) <= 0.01f).ToList();
      if (m.Count < 4) continue;
      float sx = m.Max(v => v.x) - m.Min(v => v.x), sz = m.Max(v => v.z) - m.Min(v => v.z);
      if (Mathf.Max(sx, sz) >= 1.5f) niveis.Add(y);
    }
    if (niveis.Count == 0) { cacheGlb[p] = null; return null; }
    float yc = niveis.Min(), topo = niveis.Where(y => y <= yc + 0.15f).Max();
    var C = W.Where(v => Mathf.Abs(v.y - topo) <= 0.01f).ToList();
    var bb = new Bounds(W[0], Vector3.zero); foreach (var v in W) bb.Encapsulate(v);
    g = new Glb { cruz = new Vector3(C.Average(v => v.x), topo, C.Average(v => v.z)), fuste = c, raio = r, topo = topo,
                  braco = new Vector2(Mathf.Sign(bb.center.x - c.x), 0f) };   // lado do braço da luminária no eixo X local
    cacheGlb[p] = g; return g;
  }
  static float Med(IEnumerable<float> s) { var a = s.OrderBy(x => x).ToArray(); return a.Length == 0 ? 0f : a[a.Length / 2]; }
  /// <summary>Ponto de fixação: RE = nó glTF (fórmula do I08c/I02); LN = malha; PosteGLB = topo da cruzeta (BT) e fuste do lado do
  /// outro poste (telecom 6,2/5,9 m), para o cabo não atravessar o poste.</summary>
  static Vector3 Fix(Transform p, string q, Vector3 outro) {
    if (EhRE(p)) { var l = LocalRE(q); return p.TransformPoint(new Vector3(-l.x, l.z, -l.y)); }
    if (EhLN(p)) { var l = LocalRE(q); return p.TransformPoint(new Vector3(l.x, l.z, l.y)); }
    var g = GlbDe(p); if (g == null) return p.position + Vector3.up * 7f;
    if (q == "bt") return p.TransformPoint(g.cruz + Vector3.up * 0.06f);
    var lo = p.InverseTransformPoint(outro); var d = new Vector2(lo.x - g.fuste.x, lo.z - g.fuste.y).normalized;
    float y = q == "tel1" ? Z_TEL1 : Z_TEL2;
    return p.TransformPoint(new Vector3(g.fuste.x + d.x * (g.raio + 0.03f), y, g.fuste.y + d.y * (g.raio + 0.03f)));
  }
  static List<Vector3> Catenaria(Vector3 a, Vector3 b, float flecha, int seg = 16) {
    var l = new List<Vector3>();
    for (int k = 0; k <= seg; k++) { float t = k / (float)seg; l.Add(Vector3.Lerp(a, b, t) - Vector3.up * (4f * flecha * t * (1f - t))); }
    return l;
  }
  class Buf { public List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public List<Vector2> UV = new List<Vector2>(); public List<List<int>> T = new List<List<int>>(); }
  static void Tubo(Buf b, int sub, List<Vector3> pts, float raio, int lados, Transform dono) {
    while (b.T.Count <= sub) b.T.Add(new List<int>());
    int v0 = b.V.Count; var aneis = new List<Vector3[]>(); var nrm = new List<Vector3[]>();
    for (int k = 0; k < pts.Count; k++) {
      var d = (pts[Mathf.Min(k + 1, pts.Count - 1)] - pts[Mathf.Max(k - 1, 0)]).normalized;
      var u = Vector3.Cross(d, Vector3.up); if (u.magnitude < 1e-4f) u = Vector3.right; u.Normalize();
      var v = Vector3.Cross(d, u).normalized; var r = new Vector3[lados]; var n = new Vector3[lados];
      for (int q = 0; q < lados; q++) { float an = 2f * Mathf.PI * q / lados; n[q] = (u * Mathf.Cos(an) + v * Mathf.Sin(an)).normalized; r[q] = pts[k] + n[q] * raio; }
      aneis.Add(r); nrm.Add(n);
    }
    var a0 = aneis[0][0]; var b0 = aneis[0][1]; var c0 = aneis[1][1];
    bool inv = Vector3.Dot(Vector3.Cross(b0 - a0, c0 - a0), nrm[0][0] + nrm[0][1]) < 0f;
    for (int k = 0; k < aneis.Count; k++) for (int q = 0; q < lados; q++) { b.V.Add(dono.InverseTransformPoint(aneis[k][q])); b.N.Add(dono.InverseTransformDirection(nrm[k][q]).normalized); b.UV.Add(new Vector2(q / (float)lados, k / (float)(aneis.Count - 1))); }
    var T = b.T[sub];
    for (int k = 0; k < aneis.Count - 1; k++) for (int q = 0; q < lados; q++) {
      int a = v0 + k * lados + q, bb = v0 + k * lados + (q + 1) % lados, c = v0 + (k + 1) * lados + (q + 1) % lados, e = v0 + (k + 1) * lados + q;
      if (!inv) { T.Add(a); T.Add(bb); T.Add(c); T.Add(a); T.Add(c); T.Add(e); } else { T.Add(a); T.Add(c); T.Add(bb); T.Add(a); T.Add(e); T.Add(c); }
    }
  }
  static Mesh Malha(string nome, Buf b) {
    var m = new Mesh { name = nome }; m.SetVertices(b.V); m.SetNormals(b.N); m.SetUVs(0, b.UV);
    m.subMeshCount = b.T.Count; for (int i = 0; i < b.T.Count; i++) m.SetTriangles(b.T[i], i);
    m.RecalculateBounds(); m.RecalculateTangents(); return m;
  }
  static string MalhasDe(Transform t) => string.Join(",", t.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).Select(f => f.sharedMesh.name));
  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
  static string Curto(string n) => n.Contains("/") ? n.Substring(n.LastIndexOf('/') + 1) : n;
  static readonly Regex NAO_BATE = new Regex(@"(?i)poste|fio|cabo|ramal|chao|terreno|grama|calcada|asfalto|rua|piso|guia|meio_fio|arvore|tree|folha|copa|veg|LuzLED|lumin");

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    // regra 02/12 16:5x (REGRAS_AGENTES.md): com .PARAR_MEMORIA o editor JÁ aberto pode ser usado se a RAM livre for ≥ 5 GB
    // (conferido no bash antes de cada rodada: ram_livre_gb.txt escrito por quem chama).
    if (File.Exists("D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA")) {
      float livre = File.Exists(DIR + "ram_livre_gb.txt") ? F(File.ReadAllText(DIR + "ram_livre_gb.txt").Trim().Replace(',', '.')) : 0f;
      if (livre < 5f) return "RECUSADO: .PARAR_MEMORIA e RAM livre < 5 GB";
    }
    string modo = File.Exists(DIR + "item11_modo.txt") ? File.ReadAllText(DIR + "item11_modo.txt").Trim() : "medir";
    bool ap = modo == "aplicar";
    var sb = new StringBuilder($"ITEM11 modo={modo} {System.DateTime.Now:dd/MM HH:mm:ss}\n");
    if (ap && (!File.Exists(TRAVA) || !File.ReadAllText(TRAVA).ToLowerInvariant().Contains("item11"))) return "RECUSADO: trava sem item11";
    var cena = SceneManager.GetActiveScene();
    if (cena.path != FONTE) {
      for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: cena aberta com mudança por gravar (" + SceneManager.GetSceneAt(i).path + ")";
      cena = EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
    }
    if (ap && cena.isDirty) return "RECUSADO: a ReeloCity aberta tem mudança por gravar";
    var rede = GameObject.Find("ReeloCityBairros/RedeEletrica");
    if (rede == null) return "ERRO: ReeloCityBairros/RedeEletrica não achado";
    var fiacao = rede.transform.Find("RE_Fiacao"); var postesRE = rede.transform.Find("RE_Postes");
    if (fiacao == null || postesRE == null) return "ERRO: RE_Fiacao ou RE_Postes não achado";
    int prob = 0; void Prob(string s) { prob++; sb.Append("  PROBLEMA: " + s + "\n"); }

    // ---- índice: Poste_RE_NNNN (único) e caminhos da cena (únicos)
    var re = new Dictionary<string, List<Transform>>(); var rxP = new Regex(@"^(Poste_RE_\d{4})(\.\d+)?$");
    foreach (Transform t in postesRE) { var m = rxP.Match(t.name); if (m.Success) { if (!re.TryGetValue(m.Groups[1].Value, out var l)) re[m.Groups[1].Value] = l = new List<Transform>(); l.Add(t); } }
    var porCaminho = new Dictionary<string, List<Transform>>();
    Transform Achar(string n) {
      if (n.StartsWith("Poste_RE_")) return re.TryGetValue(n, out var l) && l.Count == 1 ? l[0] : null;
      if (!porCaminho.TryGetValue(n, out var lc)) {
        lc = new List<Transform>(); int k = n.LastIndexOf('/');
        var pai = GameObject.Find(n.Substring(0, k));
        if (pai != null) foreach (Transform f in pai.transform) if (f.name == n.Substring(k + 1)) lc.Add(f);
        porCaminho[n] = lc;
      }
      return lc.Count == 1 ? lc[0] : null;
    }
    // fase B (02/12, reprovação do CQ): item11_fase.txt = "b" -> plano11b_unity.txt; linha R|A|B = refazer o vão Fios_RE_I11_A_B
    // (o poste A ou B foi movido): o vão velho é apagado (objeto e malhas) e criado de novo com as pontas novas.
    // fase C: item11_fase.txt = "c" -> plano11c_unity.txt (mesma mecânica da B)
    string fase = File.Exists(DIR + "item11_fase.txt") ? File.ReadAllText(DIR + "item11_fase.txt").Trim() : "";
    bool faseB = fase == "b" || fase == "c" || fase == "d";
    string sufixo = faseB ? "_" + fase : "";
    var plano = File.ReadAllLines(DIR + (faseB ? "plano11" + fase + "_unity.txt" : "plano11_unity.txt")).Where(l => l.Trim() != "").Select(l => l.Split('|')).ToList();
    var mov = plano.Where(c => c[0] == "M").ToList(); var novosP = plano.Where(c => c[0] == "P").ToList(); var novosV = plano.Where(c => c[0] == "V" || c[0] == "R").ToList();
    var refazer = new List<GameObject>();
    foreach (var c in plano.Where(c => c[0] == "R" || c[0] == "D")) {   // D = o vão sai (não passa mais na regra) e não volta
      var t = fiacao.Find("Fios_RE_I11_" + Curto(c[1]) + "_" + Curto(c[2]));
      if (t == null) Prob("vão a refazer não achado: " + c[1] + " – " + c[2]); else refazer.Add(t.gameObject);
    }
    sb.Append($"PLANO: mover {mov.Count}, postes novos {novosP.Count}, vãos novos {novosV.Count}; vãos em RE_Fiacao antes {fiacao.childCount}\n");
    foreach (var c in mov) { var t = Achar(c[1]); if (t == null) Prob("poste a mover não achado (ou nome repetido): " + c[1]); else if (GlbDe(t) == null) Prob("cruzeta não achada na malha: " + c[1]); }
    foreach (var c in novosP) if (re.ContainsKey(c[1])) Prob("poste novo já existe: " + c[1]);
    var nomesNovos = new HashSet<string>(novosP.Select(c => c[1]));
    foreach (var c in novosV) foreach (var n in new[] { c[1], c[2] }) {
      if (nomesNovos.Contains(n)) continue;
      var t = Achar(n); if (t == null) { Prob("ponta de vão não achada: " + n); continue; }
      if (!EhRE(t) && !EhLN(t) && GlbDe(t) == null) Prob("cruzeta não achada na malha: " + n);
    }
    if (!faseB) foreach (Transform t in fiacao) if (t.name.StartsWith("Fios_RE_I11_")) Prob("já aplicado antes: " + t.name);
    foreach (var c in plano.Where(c => c[0] == "V")) if (fiacao.Find("Fios_RE_I11_" + Curto(c[1]) + "_" + Curto(c[2])) != null) Prob("vão já existe: " + c[1] + " – " + c[2]);
    Transform refLum = postesRE.Cast<Transform>().FirstOrDefault(t => rxP.IsMatch(t.name) && MalhasDe(t).Contains("PosteRE_simples_lum"));
    MeshRenderer refBT = null, refTel = null;
    foreach (Transform t in fiacao) {
      if (!Regex.IsMatch(t.name, @"^Fios_RE_\d{4}_\d{4}(\.\d+)?$")) continue;
      var mr = t.GetComponent<MeshRenderer>(); if (mr == null || mr.sharedMaterial == null || !mr.sharedMaterial.name.StartsWith("Cabo_BT")) continue;
      var f1 = t.Find(t.name + "_1"); var mr1 = f1 ? f1.GetComponent<MeshRenderer>() : null;
      if (mr1 == null || mr1.sharedMaterial == null || !mr1.sharedMaterial.name.StartsWith("Cabo_telecom")) continue;
      refBT = mr; refTel = mr1; break;
    }
    if (refBT == null || (novosP.Count > 0 && refLum == null)) Prob("referência de cabo BT / poste com luminária não achada");
    if (prob > 0 && ap) { sb.Append($"problemas {prob} — nada aplicado\n"); File.WriteAllText(DIR + "item11_aplicar" + sufixo + ".txt", sb.ToString()); return sb.ToString(); }

    // ---- simulação na própria cena (desfeita no fim do medir): move, cria postes, confere cabos contra colisores
    var antesPos = new Dictionary<Transform, (Vector3, Quaternion)>();
    var criados = new List<GameObject>();
    string dst = Path.GetFullPath(FONTE), m0 = Md5(dst);
    if (ap) {
      Directory.CreateDirectory(DIR + "antes");
      var copia = DIR + "antes/ReeloCity_antes_item11_" + m0 + ".unity"; if (!File.Exists(copia)) File.Copy(dst, copia);
      if (Md5(copia) != m0) return "ERRO: cópia de antes com md5 diferente; nada gravado";
      sb.Append("cópia antes: " + copia + "\n");
      if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/RedeEletrica", "I11");
    }
    try {
      // 0) fase B: vãos a refazer saem (objeto e malhas I11) — recriados no passo 3
      if (ap) foreach (var g in refazer) {
        foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true)) { var pth = AssetDatabase.GetAssetPath(mf.sharedMesh); if (pth.StartsWith(PASTA + "/")) AssetDatabase.DeleteAsset(pth); }
        sb.Append("  refeito (sai o velho): " + g.name + "\n"); Object.DestroyImmediate(g);
      }
      // 1) mover para a beira e virar o braço da luminária para a rua
      foreach (var c in mov) {
        var t = Achar(c[1]); var g = GlbDe(t); antesPos[t] = (t.position, t.rotation);
        var rua = new Vector3(F(c[5]), 0f, F(c[6])).normalized;
        // eixo local do braço (±X) passa a apontar para a rua: rotação só em Y
        var eixo = new Vector3(g.braco.x, 0f, 0f);
        // Euler Y θ leva +X a (cos θ, 0, −sin θ): +X na rua -> θ = atan2(−rua.z, rua.x); braço em −X -> +180°
        var rot = Quaternion.Euler(0f, Mathf.Atan2(-rua.z, rua.x) * Mathf.Rad2Deg + (g.braco.x < 0 ? 180f : 0f), 0f);
        var de = t.position; t.SetPositionAndRotation(new Vector3(F(c[2]), F(c[3]), F(c[4])), rot);
        sb.Append($"  mover {Curto(c[1])}: ({de.x:F2}, {de.y:F2}, {de.z:F2}) -> ({t.position.x:F2}, {t.position.y:F2}, {t.position.z:F2}); braço·rua {Vector3.Dot(t.TransformDirection(eixo), rua):F2}\n");
        if (Vector3.Dot(t.TransformDirection(eixo), rua) < 0.95f) Prob("braço não ficou virado para a rua: " + c[1]);
      }
      // 2) postes novos
      foreach (var c in novosP) {
        var go = Object.Instantiate(refLum.gameObject, postesRE); go.name = c[1]; criados.Add(go);
        var braco = new Vector3(F(c[5]), 0f, F(c[6])).normalized;
        go.transform.SetPositionAndRotation(new Vector3(F(c[2]), F(c[3]), F(c[4])), Quaternion.LookRotation(-braco, Vector3.up));
        re[c[1]] = new List<Transform> { go.transform };
      }
      Physics.SyncTransforms();
      // 3) vãos: conferência dos cabos + criação
      var flBT = GameObjectUtility.GetStaticEditorFlags(refBT.gameObject); var flTel = GameObjectUtility.GetStaticEditorFlags(refTel.gameObject);
      int nv = 0;
      foreach (var c in novosV) {
        var A = Achar(c[1]); var B = Achar(c[2]); float L = Vector3.Distance(A.position, B.position);
        var cabos = new[] { ("bt", 0.025f), ("tel1", 0.02f), ("tel2", 0.02f) };
        var pts = new Dictionary<string, List<Vector3>>();
        foreach (var (q, fl) in cabos) pts[q] = Catenaria(Fix(A, q, B.position), Fix(B, q, A.position), fl * L);
        // cabo contra colisores reais (prédio, muro, arquibancada...) e altura mínima de 4,5 m do telecom sobre o chão de baixo
        foreach (var (q, fl) in cabos) {
          var l = pts[q];
          for (int k = 0; k < l.Count - 1; k++) {
            foreach (var h in Physics.RaycastAll(l[k], (l[k + 1] - l[k]).normalized, (l[k + 1] - l[k]).magnitude, ~0, QueryTriggerInteraction.Ignore)) {
              var cam = Caminho(h.collider.transform);
              if (h.collider.transform.IsChildOf(A) || h.collider.transform.IsChildOf(B) || NAO_BATE.IsMatch(cam)) continue;
              Prob($"cabo {q} do vão {Curto(c[1])}–{Curto(c[2])} bate em {cam} ({h.point.x:F1}, {h.point.y:F1}, {h.point.z:F1})"); break;
            }
          }
        }
        var tl = pts["tel2"]; float folga = 99f;
        for (int k = 1; k < tl.Count - 1; k++) {
          foreach (var hc in Physics.RaycastAll(tl[k], Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) {
            if (Regex.IsMatch(Caminho(hc.collider.transform), @"(?i)fio|cabo|ramal|poste|arvore|tree|folha|copa|veg|LuzLED")) continue;
            folga = Mathf.Min(folga, hc.distance); break;
          }
        }
        if (folga < 4.5f) Prob($"telecom do vão {Curto(c[1])}–{Curto(c[2])} a {folga:F2} m do que está embaixo");
        sb.Append($"  vão {Curto(c[1])}–{Curto(c[2])} L {L:F1} m, telecom a {folga:F2} m do chão\n");
        if (!ap) continue;
        string n = "Fios_RE_I11_" + Curto(c[1]) + "_" + Curto(c[2]);
        var go = new GameObject(n); go.transform.SetParent(fiacao, false); go.layer = refBT.gameObject.layer;
        var f1 = new GameObject(n + "_1"); f1.transform.SetParent(go.transform, false); f1.layer = refTel.gameObject.layer;
        var b1 = new Buf(); Tubo(b1, 0, pts["bt"], 0.018f, 8, go.transform);
        var b2 = new Buf(); Tubo(b2, 0, pts["tel1"], 0.011f, 6, f1.transform); Tubo(b2, 0, pts["tel2"], 0.009f, 6, f1.transform);
        var m1 = Malha(n, b1); var m2 = Malha(n + "_1", b2);
        AssetDatabase.CreateAsset(m1, PASTA + "/" + n + ".asset"); AssetDatabase.CreateAsset(m2, PASTA + "/" + n + "_1.asset");
        go.AddComponent<MeshFilter>().sharedMesh = m1; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = new[] { refBT.sharedMaterial }; r.shadowCastingMode = refBT.shadowCastingMode;
        f1.AddComponent<MeshFilter>().sharedMesh = m2; var r1 = f1.AddComponent<MeshRenderer>(); r1.sharedMaterials = new[] { refTel.sharedMaterial }; r1.shadowCastingMode = refTel.shadowCastingMode;
        GameObjectUtility.SetStaticEditorFlags(go, flBT); GameObjectUtility.SetStaticEditorFlags(f1, flTel);
        nv++;
      }
      sb.Append($"problemas {prob}\n");
      if (!ap) {
        foreach (var kv in antesPos) kv.Key.SetPositionAndRotation(kv.Value.Item1, kv.Value.Item2);
        foreach (var g in criados) Object.DestroyImmediate(g);
        EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);   // medir não deixa nada na cena
      } else {
        if (prob > 0) throw new System.Exception($"{prob} problemas na conferência");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(cena); bool gravou = EditorSceneManager.SaveScene(cena);
        sb.Append($"APLICADO: {mov.Count} postes para a beira, {novosP.Count} postes novos, {nv} vãos novos; vãos em RE_Fiacao depois {fiacao.childCount}; cena gravada {gravou}; md5 antes {m0} depois {Md5(dst)}\n");
      }
    } catch (System.Exception e) {
      EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);   // descarta tudo o que não foi gravado
      sb.Append("FALHOU, cena NÃO gravada (reaberta do disco): " + e.Message + "\n");
    }
    File.WriteAllText(DIR + "item11_" + modo + sufixo + ".txt", sb.ToString());
    return sb.ToString();
  }
}
