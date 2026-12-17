// ITEM 02 (lote 01/12/2026, autorizado 02/12) — postes duplicados / circuito antigo da Laje Nova. UM circuito só: a rede RE.
// Eduardo: "remova o circuito antigo e os postes antigos, remova postes um do lado do outro ... não precisa de tudo isso".
// Faz (pela conta: ANALISE.md + correcao/plano_final.txt, becos_plano.txt, becos_ponte.txt):
//  A. apaga a rede ANTIGA LN: PosteEnergia_LN_* (menos os 5 dos becos/escadarias 039/041/043/044/045, que ficam e são ligados
//     à RE — lei fios-sempre-aéreos), todos os Fios_LN_*, Ramal_LN_* e os vãos Fios_RE_I08c_* que tocam a LN;
//  B. postes "um do lado do outro" (< 5 m): RE_0815 e RE_0428 (só tinham o vão I08c até o gêmeo RE_0908/RE_0912: fica o gêmeo);
//     RE_0493 (os vãos 0492/0494 passam para o RE_0906, 3,8 m adiante na mesma calçada; o religar 0770–0493 cruzaria a rua em
//     diagonal); RE_0419 juntado no RE_0433 (vão novo 0415–0433); RE_0423 (sem fio depois da LN, a 5,8 m do RE_0422);
//     16 postes de luz a < 5 m de poste RE (o RE já tem luminária LuzLED); 14 ornamentais da Laje Nova colados em RE (recorte da
//     malha fundida Postes_ornamentais);
//  C. apaga os postes DESLIGADOS (GameObject inativo) que sobraram (Centro, Poste_Rua_*, Praça, Arena) — postes de luz, não energia;
//  D. becos: vãos novos LN_039–RE_0431, LN_044–RE_0403, LN_045–RE_0411 e 2 postes de energia novos (cópia do Poste_RE de calçada)
//     Poste_RE_0914 (LN_041 -> RE_0397) e Poste_RE_0915 (LN_043 -> RE_0404). Vila: não mexe.
// Roda FORA do Play pelo tools/rs.sh (editor aberto):  bash tools/rs.sh "<este arquivo>" 900
// Modo: item02_modo.txt ("medir" padrão / "aplicar"). "aplicar" exige tools/.trava_unity/dono.txt com "item02", a ReeloCity sem
// mudança por gravar e zero problema no medir. Grava: Assets/PipaVerse/Cenario/RedeEletrica/I02/*.asset + a cena fonte
// (cópia antes em correcao/antes/ReeloCity_antes_item02_<md5>.unity).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Linq; using System.Text; using System.Collections.Generic; using System.IO; using System.Text.RegularExpressions;
using System.Globalization;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/02_postes_duplicados/correcao/";
  const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string PASTA = "Assets/PipaVerse/Cenario/RedeEletrica/I02";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  const float TOPO = 9.3f, Z_CRUZ = 9.0f, Z_BT = 7.3f, Z_TEL1 = 6.2f, Z_TEL2 = 5.9f;
  static readonly string[] BECOS = { "PosteEnergia_LN_039", "PosteEnergia_LN_041", "PosteEnergia_LN_043", "PosteEnergia_LN_044", "PosteEnergia_LN_045" };
  static readonly string[] RE_SAI = { "Poste_RE_0815", "Poste_RE_0428", "Poste_RE_0493", "Poste_RE_0419", "Poste_RE_0423" };
  static readonly string[][] VAOS_SAI = { new[] { "0815", "0908" }, new[] { "0428", "0912" }, new[] { "0906", "0493" }, new[] { "0415", "0419" }, new[] { "0419", "0433" } };
  static readonly string[] LUZ_SAI = {
    "Bairro_Centro/Poste_001", "Bairro_Centro/Poste_002", "Bairro_Centro/Poste_003", "Bairro_Centro/Poste_006", "Bairro_Centro/Poste_040", "Bairro_Centro/Poste_056",
    "Bairro_Arena/Mobiliario/Poste_25", "Bairro_Arena/Mobiliario/Poste_40", "Bairro_Arena/Mobiliario/Poste_42", "Bairro_Arena/Mobiliario/Poste_43",
    "Bairro_Arena/Mobiliario/Poste_52", "Bairro_Arena/Mobiliario/Poste_69", "Bairro_Arena/Mobiliario/Poste_73",
    "Bairro_Praca/Poste_rua_012", "Bairro_Praca/Poste_rua_030", "Bairro_Parque/Poste_rua_025.001" };
  static readonly CultureInfo CI = CultureInfo.InvariantCulture;
  static float F(string s) => float.Parse(s, CI);
  static float Larg(float z) { float t = Mathf.Max(0f, z) / TOPO; return 0.16f + (0.07f - 0.16f) * t; }
  static string Md5(string p) { using (var m = System.Security.Cryptography.MD5.Create()) return string.Concat(m.ComputeHash(File.ReadAllBytes(p)).Select(b => b.ToString("x2"))); }
  static Vector3 Local(string qual) {
    switch (qual) {
      case "bt": return new Vector3(-(Larg(Z_BT) + 0.07f), 0f, Z_BT + 0.1f);
      case "tel1": return new Vector3(-(Larg(Z_TEL1) + 0.07f), 0f, Z_TEL1);
      default: return new Vector3(-(Larg(Z_TEL2) + 0.07f), 0f, Z_TEL2);
    }
  }
  static bool EhRE(Transform p) => p.name.StartsWith("Poste_RE_");
  /// <summary>Ponto de fixação do cabo no poste (mesma fórmula do I08c): RE = nó glTF (-lx, lz, -ly); LN = malha (lx, lz, ly).</summary>
  static Vector3 Fix(Transform p, string q) { var l = Local(q); return p.TransformPoint(EhRE(p) ? new Vector3(-l.x, l.z, -l.y) : new Vector3(l.x, l.z, l.y)); }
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
  static bool VaoDe(string nome, string a, string b) => Regex.IsMatch(nome, $@"^Fios_RE_({a}_{b}|{b}_{a})(\.\d+)?$");

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    if (File.Exists("D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA")) return "RECUSADO: .PARAR_MEMORIA";
    string modo = File.Exists(DIR + "item02_modo.txt") ? File.ReadAllText(DIR + "item02_modo.txt").Trim() : "medir";
    bool ap = modo == "aplicar";
    var sb = new StringBuilder($"ITEM02 modo={modo} {System.DateTime.Now:dd/MM HH:mm:ss}\n");
    if (ap && (!File.Exists(TRAVA) || !File.ReadAllText(TRAVA).ToLowerInvariant().Contains("item02"))) return "RECUSADO: trava sem item02";
    var cena = SceneManager.GetActiveScene();
    if (cena.path != FONTE) {
      for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: cena aberta com mudança por gravar (" + SceneManager.GetSceneAt(i).path + ")";
      cena = EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
    }
    if (ap && cena.isDirty) return "RECUSADO: a ReeloCity aberta tem mudança por gravar";
    var cidade = GameObject.Find("ReeloCityBairros"); var rede = GameObject.Find("ReeloCityBairros/RedeEletrica"); var ln = GameObject.Find("ReeloCityBairros/Bairro_LajeNova");
    if (cidade == null || rede == null || ln == null) return "ERRO: ReeloCityBairros / RedeEletrica / Bairro_LajeNova não achado";
    var fiacao = rede.transform.Find("RE_Fiacao"); var postesRE = rede.transform.Find("RE_Postes");
    if (fiacao == null || postesRE == null) return "ERRO: RE_Fiacao ou RE_Postes não achado";
    int prob = 0; void Prob(string s) { prob++; sb.Append("  PROBLEMA: " + s + "\n"); }

    // ---- índice de postes
    var postes = new Dictionary<string, List<Transform>>();
    var rxP = new Regex(@"^(Poste_RE_\d{4})(\.\d+)?$");
    foreach (Transform t in postesRE) { var m = rxP.Match(t.name); if (m.Success) { if (!postes.TryGetValue(m.Groups[1].Value, out var l)) postes[m.Groups[1].Value] = l = new List<Transform>(); l.Add(t); } }
    foreach (Transform t in ln.transform) if (Regex.IsMatch(t.name, @"^PosteEnergia_LN_\d{3}$")) postes[t.name] = new List<Transform> { t };
    Transform P(string n) => postes.TryGetValue(n, out var l) && l.Count == 1 ? l[0] : null;
    var vaosFiacao = fiacao.Cast<Transform>().ToList();
    int lnAntes = ln.transform.Cast<Transform>().Count(t => t.name.StartsWith("PosteEnergia_LN_") && t.gameObject.activeSelf);
    int reAntes = postesRE.Cast<Transform>().Count(t => rxP.IsMatch(t.name) && t.gameObject.activeSelf);
    sb.Append($"ANTES: Poste_RE ativos {reAntes}, PosteEnergia_LN ativos {lnAntes}, vãos em RE_Fiacao {vaosFiacao.Count}\n");

    var apagar = new List<GameObject>(); var porque = new Dictionary<string, int>();
    void Ap(GameObject g, string k) { if (g == null || apagar.Contains(g)) return; apagar.Add(g); porque[k] = porque.TryGetValue(k, out var c) ? c + 1 : 1; }
    // A. rede antiga LN
    foreach (var b in BECOS) if (P(b) == null) Prob("poste do beco não achado: " + b);
    foreach (Transform t in ln.transform) {
      if (Regex.IsMatch(t.name, @"^PosteEnergia_LN_\d{3}$") && !BECOS.Contains(t.name)) Ap(t.gameObject, "A poste LN");
      else if (t.name.StartsWith("Fios_LN_")) Ap(t.gameObject, "A Fios_LN");
      else if (t.name.StartsWith("Ramal_LN_")) Ap(t.gameObject, "A Ramal_LN");
    }
    foreach (var t in vaosFiacao) if (t.name.StartsWith("Fios_RE_I08c_") && t.name.Contains("PosteEnergia_LN_")) Ap(t.gameObject, "A vão I08c RE×LN");
    // B. postes RE colados + vãos deles
    foreach (var n in RE_SAI) { var t = P(n); if (t == null) Prob("poste RE a apagar não achado (ou nome repetido): " + n); else Ap(t.gameObject, "B poste RE colado"); }
    foreach (var par in VAOS_SAI) {
      var achou = vaosFiacao.Where(t => VaoDe(t.name, par[0], par[1])).ToList();
      if (achou.Count == 0) Prob($"vão {par[0]}–{par[1]} não achado"); foreach (var t in achou) Ap(t.gameObject, "B vão do poste colado");
    }
    // B. postes de luz colados
    foreach (var c in LUZ_SAI) {
      var t = cidade.transform.Find(c);
      if (t == null) { Prob("poste de luz não achado: " + c); continue; }
      int irmaos = t.parent.Cast<Transform>().Count(x => x.name == t.name);
      if (irmaos != 1) { Prob($"poste de luz com nome repetido ({irmaos}): {c}"); continue; }
      if (!t.gameObject.activeInHierarchy) Prob("poste de luz já desligado: " + c);
      Ap(t.gameObject, "B poste de luz colado");
    }
    // C. postes desligados (GameObject inativo) — só poste de LUZ (malha conferida)
    var gruposDesl = new List<Transform> { cidade.transform.Find("Bairro_Centro"), cidade.transform.Find("Bairro_Praca"), cidade.transform.Find("Bairro_Arena/Mobiliario"), cidade.transform };
    var malhasDesl = new Dictionary<string, int>();
    foreach (var gpo in gruposDesl) {
      if (gpo == null) { Prob("grupo de desligados não achado"); continue; }
      foreach (Transform t in gpo) {
        if (!t.name.StartsWith("Poste") || t.gameObject.activeSelf) continue;
        if (gpo == cidade.transform && !t.name.StartsWith("Poste_Rua_")) continue;
        var ms = MalhasDe(t); if (Regex.IsMatch(ms, "Energia|PosteRE|LN_", RegexOptions.IgnoreCase)) { Prob($"desligado parece poste de ENERGIA ({ms}): {Caminho(t)}"); continue; }
        foreach (var m in ms.Split(',')) malhasDesl[m] = malhasDesl.TryGetValue(m, out var k) ? k + 1 : 1;
        Ap(t.gameObject, "C poste desligado");
      }
    }
    sb.Append("  malhas dos desligados: " + string.Join("; ", malhasDesl.Select(kv => kv.Key + "×" + kv.Value)) + "\n");
    // conferência: nenhum vão que fica pode tocar poste que sai (menos os 2 do RE_0493, que passam para o RE_0906)
    var saiNomes = new HashSet<string>(apagar.Where(g => g.name.StartsWith("Poste")).Select(g => g.name));
    var deform = new List<Transform>();
    foreach (var t in vaosFiacao) {
      if (apagar.Contains(t.gameObject)) continue;
      if (VaoDe(t.name, "0492", "0493") || VaoDe(t.name, "0493", "0494")) { deform.Add(t); continue; }
      foreach (var n in saiNomes) {
        string id = n.StartsWith("Poste_RE_") ? n.Substring(9) : n;
        if (Regex.IsMatch(t.name, $@"(^Fios_RE_{id}_|_{id}(\.\d+)?$)") || t.name.Contains(n)) Prob($"vão que fica toca poste que sai: {t.name} ({n})");
      }
    }
    if (deform.Count != 2) Prob($"vãos do RE_0493 a passar para o RE_0906: {deform.Count} (esperado 2)");

    // D. referências para postes/vãos novos
    Transform refLum = postesRE.Cast<Transform>().FirstOrDefault(t => rxP.IsMatch(t.name) && MalhasDe(t).Contains("PosteRE_simples_lum") && !RE_SAI.Contains(t.name));
    MeshRenderer refBT = null, refTel = null;
    foreach (var t in vaosFiacao) {
      if (!Regex.IsMatch(t.name, @"^Fios_RE_\d{4}_\d{4}(\.\d+)?$")) continue;
      var mr = t.GetComponent<MeshRenderer>(); if (mr == null || mr.sharedMaterial == null || !mr.sharedMaterial.name.StartsWith("Cabo_BT")) continue;
      var f1 = t.Find(t.name + "_1"); var mr1 = f1 ? f1.GetComponent<MeshRenderer>() : null;
      if (mr1 == null || mr1.sharedMaterial == null || !mr1.sharedMaterial.name.StartsWith("Cabo_telecom")) continue;
      refBT = mr; refTel = mr1; break;
    }
    if (refLum == null || refBT == null) Prob("referência de poste lum / cabo BT não achada");
    var plano = File.ReadAllLines(DIR + "plano_unity.txt").Where(l => l.Trim() != "").Select(l => l.Split('|')).ToList();
    var novosP = plano.Where(c => c[0] == "P").ToList(); var novosV = plano.Where(c => c[0] == "V").ToList();
    foreach (var c in novosP) if (postes.ContainsKey(c[1])) Prob("poste novo já existe: " + c[1]);
    var nomesNovos = new HashSet<string>(novosP.Select(c => c[1]));
    foreach (var c in novosV) foreach (var n in new[] { c[1], c[2] }) if (!nomesNovos.Contains(n) && P(n) == null) Prob("ponta de vão novo não achada: " + n);

    // E. ornamentais colados: componentes da malha fundida
    var orn = ln.transform.Find("Postes_ornamentais"); var mfO = orn ? orn.GetComponent<MeshFilter>() : null;
    var centros = File.ReadAllLines(DIR + "ornamentais_colados.txt").Where(l => l.Trim() != "").Select(l => l.Split(' ')).Select(c => new Vector2(F(c[0]), F(c[1]))).ToList();
    Mesh malhaNovaO = null; int vertTirados = 0;
    if (mfO == null || mfO.sharedMesh == null) Prob("Postes_ornamentais / malha não achado");
    else {
      var mo = mfO.sharedMesh; var V = mo.vertices; var W = V.Select(v => orn.TransformPoint(v)).ToArray();
      var pai = Enumerable.Range(0, V.Length).ToArray();
      int Raiz(int i) { while (pai[i] != i) { pai[i] = pai[pai[i]]; i = pai[i]; } return i; }
      void Une(int a, int b) { a = Raiz(a); b = Raiz(b); if (a != b) pai[a] = b; }
      var solda = new Dictionary<Vector3Int, int>();
      for (int i = 0; i < V.Length; i++) { var k = Vector3Int.RoundToInt(V[i] * 1000f); if (solda.TryGetValue(k, out var j)) Une(i, j); else solda[k] = i; }
      for (int s = 0; s < mo.subMeshCount; s++) { var T = mo.GetTriangles(s); for (int i = 0; i < T.Length; i += 3) { Une(T[i], T[i + 1]); Une(T[i], T[i + 2]); } }
      var comp = new Dictionary<int, (Vector2 mn, Vector2 mx, int n)>();
      for (int i = 0; i < V.Length; i++) {
        int r = Raiz(i); var p = new Vector2(W[i].x, W[i].z);
        comp[r] = comp.TryGetValue(r, out var c) ? (Vector2.Min(c.mn, p), Vector2.Max(c.mx, p), c.n + 1) : (p, p, 1);
      }
      var tirar = new HashSet<int>(); var porCentro = new int[centros.Count];
      foreach (var kv in comp) {
        var cen = (kv.Value.mn + kv.Value.mx) * 0.5f; var ext = kv.Value.mx - kv.Value.mn; if (Mathf.Max(ext.x, ext.y) > 3f) continue;
        for (int j = 0; j < centros.Count; j++) if ((cen - centros[j]).magnitude < 2f) { tirar.Add(kv.Key); porCentro[j]++; vertTirados += kv.Value.n; break; }
      }
      sb.Append($"  ornamentais: malha {mo.name} v{V.Length}, {comp.Count} pedaços, tirados {tirar.Count} pedaços / {vertTirados} vértices; por coluna: {string.Join(",", porCentro)}\n");
      for (int j = 0; j < centros.Count; j++) if (porCentro[j] == 0) Prob($"ornamental colado em ({centros[j].x}; {centros[j].y}) sem pedaço achado");
      malhaNovaO = Object.Instantiate(mo); malhaNovaO.name = "Postes_ornamentais_I02";
      for (int s = 0; s < mo.subMeshCount; s++) {
        var T = mo.GetTriangles(s); var nt = new List<int>(T.Length);
        for (int i = 0; i < T.Length; i += 3) if (!tirar.Contains(Raiz(T[i]))) { nt.Add(T[i]); nt.Add(T[i + 1]); nt.Add(T[i + 2]); }
        malhaNovaO.SetTriangles(nt, s);
      }
      malhaNovaO.RecalculateBounds();
    }
    foreach (var kv in porque.OrderBy(k => k.Key)) sb.Append($"  apagar {kv.Key}: {kv.Value}\n");
    sb.Append($"  vãos do RE_0493 que passam para o RE_0906: {string.Join(", ", deform.Select(t => t.name))}\n");
    sb.Append($"  postes novos {novosP.Count}: {string.Join(", ", novosP.Select(c => c[1]))}; vãos novos {novosV.Count}: {string.Join(", ", novosV.Select(c => c[1] + "–" + c[2]))}\n");
    sb.Append($"problemas {prob}\n");
    if (!ap || prob > 0) {
      if (ap) sb.Append("RECUSADO: há problemas; nada gravado\n");
      File.WriteAllText(DIR + "item02_" + modo + ".txt", sb.ToString()); return sb.ToString();
    }

    // ================= APLICAR
    string dst = Path.GetFullPath(FONTE), m0 = Md5(dst); Directory.CreateDirectory(DIR + "antes");
    var copia = DIR + "antes/ReeloCity_antes_item02_" + m0 + ".unity"; if (!File.Exists(copia)) File.Copy(dst, copia);
    if (Md5(copia) != m0) return "ERRO: cópia de antes com md5 diferente; nada gravado";
    var ornAsset = mfO ? AssetDatabase.GetAssetPath(mfO.sharedMesh) : "";
    if (ornAsset.EndsWith(".asset")) File.Copy(Path.GetFullPath(ornAsset), DIR + "antes/" + Path.GetFileName(ornAsset), true);
    if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/RedeEletrica", "I02");
    try {
      // 1) vãos do RE_0493 passam para o RE_0906 (mesma calçada, 3,8 m): desloca a ponta do 0493, peso linear ao longo do vão (como o T12)
      var p493 = P("Poste_RE_0493"); var p906 = P("Poste_RE_0906"); var dlt = p906.position - p493.position;
      var fix493 = Fix(p493, "bt"); var fix906 = Fix(p906, "bt");
      foreach (var t in deform) {
        string outro = Regex.Match(t.name, @"^Fios_RE_(\d{4})_(\d{4})").Groups.Cast<Group>().Skip(1).Select(g => g.Value).First(v => v != "0493");
        var A = P("Poste_RE_" + outro).position; var B = p493.position; var ab = new Vector2(B.x - A.x, B.z - A.z); float L2 = Mathf.Max(ab.sqrMagnitude, 1e-4f);
        float antes = float.MaxValue, depois = float.MaxValue; int k = 0;
        foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true)) {
          var m = Object.Instantiate(mf.sharedMesh); var Vv = m.vertices; var M = mf.transform.localToWorldMatrix; var Wi = mf.transform.worldToLocalMatrix;
          for (int i = 0; i < Vv.Length; i++) {
            var w = M.MultiplyPoint3x4(Vv[i]); float u = Mathf.Clamp01(Vector2.Dot(new Vector2(w.x - A.x, w.z - A.z), ab) / L2);
            antes = Mathf.Min(antes, (w - fix493).magnitude);
            var w2 = w + dlt * u; Vv[i] = Wi.MultiplyPoint3x4(w2);
            depois = Mathf.Min(depois, (w2 - fix906).magnitude);
          }
          m.vertices = Vv; m.RecalculateBounds(); m.name = "I02_" + t.name + "_" + (k++);
          AssetDatabase.CreateAsset(m, PASTA + "/" + m.name + ".asset"); mf.sharedMesh = m;
        }
        string novoNome = "Fios_RE_" + (string.CompareOrdinal(outro, "0906") < 0 ? outro + "_0906" : "0906_" + outro);
        sb.Append($"  vão {t.name} -> {novoNome}: ponta BT a {antes:F3} m do RE_0493 antes, a {depois:F3} m do RE_0906 depois\n");
        // 02/12 (agente unity lote0112): a ponta já ficava a ~1,87 m do Fix "bt" do RE_0493 (antes); o guarda absoluto de 0,25 m nunca
        // passaria. Exige agora que a ponta fique no RE_0906 como estava no RE_0493 (mesma distância ao poste, folga 0,25 m).
        if (Mathf.Abs(depois - antes) > 0.25f) throw new System.Exception($"ponta do vão {t.name} mudou de lugar em relação ao poste ({antes:F2} -> {depois:F2} m)");
        var f1 = t.Find(t.name + "_1"); if (f1) f1.name = novoNome + "_1"; t.name = novoNome;
      }
      // 2) apagar
      int ok = 0; foreach (var g in apagar) { Object.DestroyImmediate(g); ok++; }
      // 3) postes novos dos becos (cópia do Poste_RE de calçada com luminária)
      foreach (var c in novosP) {
        var go = Object.Instantiate(refLum.gameObject, postesRE); go.name = c[1];
        var pos = new Vector3(F(c[2]), F(c[3]), F(c[4])); var braco = new Vector3(F(c[5]), 0f, F(c[6])).normalized;
        go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(-braco, Vector3.up));
        postes[c[1]] = new List<Transform> { go.transform };
      }
      // 4) vãos novos (BT + 2 telecom, como o I08c)
      var flBT = GameObjectUtility.GetStaticEditorFlags(refBT.gameObject); var flTel = GameObjectUtility.GetStaticEditorFlags(refTel.gameObject);
      foreach (var c in novosV) {
        var A = P(c[1]); var B = P(c[2]); float L = (A.position - B.position).magnitude;
        string n = EhRE(A) && EhRE(B) ? "Fios_RE_" + c[1].Substring(9) + "_" + c[2].Substring(9) : "Fios_RE_I02_" + c[1] + "_" + c[2];
        var go = new GameObject(n); go.transform.SetParent(fiacao, false); go.layer = refBT.gameObject.layer;
        var f1 = new GameObject(n + "_1"); f1.transform.SetParent(go.transform, false); f1.layer = refTel.gameObject.layer;
        var b1 = new Buf(); Tubo(b1, 0, Catenaria(Fix(A, "bt"), Fix(B, "bt"), 0.025f * L), 0.018f, 8, go.transform);
        var b2 = new Buf(); Tubo(b2, 0, Catenaria(Fix(A, "tel1"), Fix(B, "tel1"), 0.02f * L), 0.011f, 6, f1.transform);
        Tubo(b2, 0, Catenaria(Fix(A, "tel2"), Fix(B, "tel2"), 0.02f * L), 0.009f, 6, f1.transform);
        var m1 = Malha(n + "_I02", b1); var m2 = Malha(n + "_1_I02", b2);
        AssetDatabase.CreateAsset(m1, PASTA + "/" + n + ".asset"); AssetDatabase.CreateAsset(m2, PASTA + "/" + n + "_1.asset");
        go.AddComponent<MeshFilter>().sharedMesh = m1; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = new[] { refBT.sharedMaterial }; r.shadowCastingMode = refBT.shadowCastingMode;
        f1.AddComponent<MeshFilter>().sharedMesh = m2; var r1 = f1.AddComponent<MeshRenderer>(); r1.sharedMaterials = new[] { refTel.sharedMaterial }; r1.shadowCastingMode = refTel.shadowCastingMode;
        GameObjectUtility.SetStaticEditorFlags(go, flBT); GameObjectUtility.SetStaticEditorFlags(f1, flTel);
        sb.Append($"  vão novo {n} L {L:F1} m\n");
      }
      // 5) ornamentais: malha recortada
      AssetDatabase.CreateAsset(malhaNovaO, PASTA + "/Postes_ornamentais_I02.asset"); var velha = mfO.sharedMesh; mfO.sharedMesh = malhaNovaO;
      foreach (var mc in orn.GetComponents<MeshCollider>()) if (mc.sharedMesh == velha) mc.sharedMesh = malhaNovaO;
      AssetDatabase.SaveAssets();
      int lnDepois = ln.transform.Cast<Transform>().Count(t => t.name.StartsWith("PosteEnergia_LN_") && t.gameObject.activeSelf);
      int reDepois = postesRE.Cast<Transform>().Count(t => rxP.IsMatch(t.name) && t.gameObject.activeSelf);
      EditorSceneManager.MarkSceneDirty(cena); bool gravou = EditorSceneManager.SaveScene(cena);
      sb.Append($"DEPOIS: Poste_RE ativos {reDepois}, PosteEnergia_LN ativos {lnDepois}, vãos em RE_Fiacao {fiacao.childCount}\n");
      sb.Append($"APLICADO: {ok} objetos apagados, {novosP.Count} postes novos, {novosV.Count} vãos novos, ornamentais −{vertTirados} vértices; cena gravada {gravou}; md5 antes {m0} depois {Md5(dst)}; cópia {copia}\n");
    } catch (System.Exception e) {
      EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);   // descarta tudo o que não foi gravado
      sb.Append("FALHOU, cena NÃO gravada (reaberta do disco): " + e.Message + "\n");
    }
    File.WriteAllText(DIR + "item02_" + modo + ".txt", sb.ToString());
    return sb.ToString();
  }
}
