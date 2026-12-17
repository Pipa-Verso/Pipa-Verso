// I08c (30/11/2026) — NENHUM poste de energia sem fio + recuo dos 8 postes de luz que estão dentro da pista (achados pelo i05).
// Eduardo: "Tu vai colocar mais postes onde dá pra colocar e fazer a fiação ... poste de energia elétrica e não poste de luz".
// Plano feito pela conta em i08c_plano.py -> i08c_plano_unity.txt (linhas):
//   P|RE|Poste_RE_0900|x|y_chao|z|bracoX|bracoZ|canteiro(0/1)|linhaX|linhaZ   poste de energia NOVO (RE: cópia de um Poste_RE da rede, variante
//                                                                lum ou canteiro; LN: cópia de um PosteEnergia_LN simples)
//   V|RE|Poste_RE_0001|Poste_RE_0900                             vão novo (RE: BT + 2 telecom como o i08; LN: 3 MT + BT + 2 telecom)
//   A|Poste_RE_0427|y_chao                                       poste sem fio ENTERRADO sobe até o topo da calçada (não tem cabo)
//   L|Poste_050|x|y_chao|z                                       poste de luz recuado para trás da guia (mesmo objeto, só a posição)
// Roda FORA do Play pelo tools/rs.sh, editor ABERTO, DEPOIS do i08_aplicar.cs e do i08b_aplicar.cs:
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i08_postes_fio/i08c_aplicar.cs" 900
// Modo: i08c_modo.txt ("medir" padrão / "aplicar"). "aplicar" exige tools/.trava_unity/dono.txt com "I08", ReeloCity sem mudança
// por gravar, todos os postes das listas achados, e a fórmula casando com os cabos de hoje (RE mediana ≤ 10 cm, LN 1º quartil ≤ 10 cm).
// Grava: Assets/PipaVerse/Cenario/RedeEletrica/I08c/*.asset + a cena fonte (cópia antes/ReeloCity_antes_I08c_<md5>.unity).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Linq; using System.Text; using System.Collections.Generic; using System.IO; using System.Text.RegularExpressions;
using System.Globalization;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i08_postes_fio/";
  const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string PASTA = "Assets/PipaVerse/Cenario/RedeEletrica/I08c";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  const float TOPO = 9.3f, Z_CRUZ = 9.0f, Z_BT = 7.3f, Z_TEL1 = 6.2f, Z_TEL2 = 5.9f;
  static readonly CultureInfo CI = CultureInfo.InvariantCulture;
  static float F(string s) => float.Parse(s, CI);
  static float Larg(float z) { float t = Mathf.Max(0f, z) / TOPO; return 0.16f + (0.07f - 0.16f) * t; }
  static string Md5(string p) { using (var m = System.Security.Cryptography.MD5.Create()) return string.Concat(m.ComputeHash(File.ReadAllBytes(p)).Select(b => b.ToString("x2"))); }
  static Vector3 Local(string qual, int k = 0) {
    switch (qual) {
      case "mt": return new Vector3(Larg(Z_CRUZ) + 0.05f, 0.85f * k, Z_CRUZ + 0.255f);
      case "bt": return new Vector3(-(Larg(Z_BT) + 0.07f), 0f, Z_BT + 0.1f);
      case "tel1": return new Vector3(-(Larg(Z_TEL1) + 0.07f), 0f, Z_TEL1);
      default: return new Vector3(-(Larg(Z_TEL2) + 0.07f), 0f, Z_TEL2);
    }
  }
  static bool EhRE(Transform p) => p.name.StartsWith("Poste_RE_");
  /// <summary>Ponto do gerador no poste: RE = nó glTF (-lx, lz, -ly); LN = malha do poste (lx, lz, ly).</summary>
  static Vector3 Fix(Transform p, string q, int k = 0) { var l = Local(q, k); return p.TransformPoint(EhRE(p) ? new Vector3(-l.x, l.z, -l.y) : new Vector3(l.x, l.z, l.y)); }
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

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    string modo = File.Exists(DIR + "i08c_modo.txt") ? File.ReadAllText(DIR + "i08c_modo.txt").Trim() : "medir";
    bool ap = modo == "aplicar";
    var sb = new StringBuilder($"I08c modo={modo} {System.DateTime.Now:dd/MM HH:mm:ss}\n");
    if (ap && (!File.Exists(TRAVA) || !File.ReadAllText(TRAVA).ToUpperInvariant().Contains("I08"))) return "RECUSADO: trava sem I08";
    if (!File.Exists(DIR + "i08c_plano_unity.txt")) return "ERRO: falta i08c_plano_unity.txt (rode i08c_plano.py)";
    var cena = SceneManager.GetActiveScene();
    if (cena.path != FONTE) {
      for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: há cena aberta com mudança por gravar (" + SceneManager.GetSceneAt(i).path + ")";
      cena = EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
    }
    if (ap && cena.isDirty) return "RECUSADO: a ReeloCity aberta tem mudança por gravar";
    var cidade = GameObject.Find("ReeloCityBairros"); var rede = GameObject.Find("ReeloCityBairros/RedeEletrica"); var ln = GameObject.Find("ReeloCityBairros/Bairro_LajeNova");
    if (cidade == null || rede == null || ln == null) return "ERRO: ReeloCityBairros / RedeEletrica / Bairro_LajeNova não achado";
    var fiacao = rede.transform.Find("RE_Fiacao"); var postesRE = rede.transform.Find("RE_Postes");
    if (fiacao == null || postesRE == null) return "ERRO: RE_Fiacao ou RE_Postes não achado";
    // índice de postes de energia e de vãos
    var postes = new Dictionary<string, List<Transform>>(); var vaos = new HashSet<string>();
    var rxP = new Regex(@"^(Poste_RE_\d{4})(\.\d+)?$"); var rxV = new Regex(@"^(Fios_RE_\d{4}_\d{4})(\.\d+)?$");
    foreach (var t in rede.GetComponentsInChildren<Transform>(true)) {
      var m = rxP.Match(t.name); if (m.Success) { if (!postes.TryGetValue(m.Groups[1].Value, out var l)) postes[m.Groups[1].Value] = l = new List<Transform>(); l.Add(t); continue; }
      m = rxV.Match(t.name); if (m.Success) vaos.Add(m.Groups[1].Value);
    }
    foreach (Transform t in ln.transform) {
      if (Regex.IsMatch(t.name, @"^PosteEnergia_LN_\d{3}$")) postes[t.name] = new List<Transform> { t };
      if (Regex.IsMatch(t.name, @"^Fios_LN_\d{3}_\d{3}$")) vaos.Add(t.name);
    }
    Transform P(string n) => postes.TryGetValue(n, out var l) && l.Count == 1 ? l[0] : null;
    // referências: poste RE de calçada (lum) e de canteiro, poste LN simples; cabo RE BT (+ _1 telecom) e Fios_LN de 3 materiais
    Transform refLum = null, refCant = null, refLN = null;
    foreach (var kv in postes) {
      var t = kv.Value[0]; var ms = MalhasDe(t);
      if (refLum == null && EhRE(t) && ms.Contains("PosteRE_simples_lum")) refLum = t;
      if (refCant == null && EhRE(t) && ms.Contains("PosteRE_simples_canteiro")) refCant = t;
      if (refLN == null && !EhRE(t) && ms.Split(',').Contains("LajeNova_v2_LN_Energia")) refLN = t;
    }
    MeshRenderer refBT = null, refTel = null, refFLN = null;
    var eRE = new List<float>(); var eLN = new List<float>();
    foreach (var t in rede.GetComponentsInChildren<Transform>(true).Concat(ln.transform.Cast<Transform>())) {
      var mV = rxV.Match(t.name); bool lnV = Regex.IsMatch(t.name, @"^Fios_LN_\d{3}_\d{3}$");
      if (!mV.Success && !lnV) continue;
      var mr = t.GetComponent<MeshRenderer>(); var mf = t.GetComponent<MeshFilter>(); if (mr == null || mf == null || mf.sharedMesh == null) continue;
      var c = t.name.Split('_'); Transform A, B;
      if (lnV) { A = P("PosteEnergia_LN_" + c[2]); B = P("PosteEnergia_LN_" + c[3]); if (mr.sharedMaterials.Length == 3 && refFLN == null && t.name == "Fios_LN_006_012") refFLN = mr; }
      else {
        if (mr.sharedMaterial == null || !mr.sharedMaterial.name.StartsWith("Cabo_BT")) continue;
        var f1 = t.Find(t.name + "_1"); var mr1 = f1 ? f1.GetComponent<MeshRenderer>() : null;
        if (mr1 == null || mr1.sharedMaterial == null || !mr1.sharedMaterial.name.StartsWith("Cabo_telecom")) continue;
        if (refBT == null) { refBT = mr; refTel = mr1; }
        A = P("Poste_RE_" + c[2]); B = P("Poste_RE_" + c[3]);
      }
      if (A == null || B == null || !mf.sharedMesh.isReadable) continue;
      var lista = lnV ? eLN : eRE; if (lista.Count >= 80) continue;
      var vs = mf.sharedMesh.vertices.Select(x => t.TransformPoint(x)).ToArray(); if (vs.Length == 0) continue;
      foreach (var p in new[] { Fix(A, "bt"), Fix(B, "bt") }) lista.Add(vs.Min(x => (x - p).magnitude));
    }
    if (refFLN == null) refFLN = ln.transform.Cast<Transform>().Where(t => t.name.StartsWith("Fios_LN_")).Select(t => t.GetComponent<MeshRenderer>()).FirstOrDefault(r => r != null && r.sharedMaterials.Length == 3);
    eRE.Sort(); eLN.Sort(); float medRE = eRE.Count > 0 ? eRE[eRE.Count / 2] : 99f, q1LN = eLN.Count > 0 ? eLN[eLN.Count / 4] : 99f;
    sb.Append($"referências: poste lum {(refLum ? refLum.name : "NENHUM")}, canteiro {(refCant ? refCant.name : "NENHUM")}, LN {(refLN ? refLN.name : "NENHUM")}; cabo RE {(refBT ? refBT.name : "NENHUM")}, LN {(refFLN ? refFLN.name : "NENHUM")}\n");
    sb.Append($"conferência da fórmula: RE mediana {medRE:F3} m ({eRE.Count} pontas), LN 1º quartil {q1LN:F3} m ({eLN.Count} pontas)\n");
    if (refLum == null || refCant == null || refLN == null || refBT == null || refFLN == null) return sb.Append("ERRO: falta referência\n").ToString();

    // ---- plano
    var linhas = File.ReadAllLines(DIR + "i08c_plano_unity.txt");
    var novos = new List<string[]>(); var vs2 = new List<string[]>(); var luz = new List<string[]>(); var ajn = new List<string[]>(); int prob = 0;
    foreach (var l in linhas) { var c = l.Split('|'); if (c[0] == "P") novos.Add(c); else if (c[0] == "V") vs2.Add(c); else if (c[0] == "L") luz.Add(c); else if (c[0] == "A") ajn.Add(c); }
    foreach (var c in ajn) {
      var t = P(c[1]); if (t == null) { prob++; sb.Append($"  poste a subir não achado: {c[1]}\n"); continue; }
      sb.Append($"  {(ap ? "sobe" : "subiria")} {c[1]} de y {t.position.y:F2} para {F(c[2]):F2} (enterrado)\n");
    }
    var nomesNovos = new HashSet<string>(novos.Select(c => c[2]));
    foreach (var c in novos) if (postes.ContainsKey(c[2])) { prob++; sb.Append($"  JÁ EXISTE poste {c[2]} (já aplicado?)\n"); }
    foreach (var c in vs2) {
      foreach (var n in new[] { c[2], c[3] }) if (!nomesNovos.Contains(n) && P(n) == null) { prob++; sb.Append($"  poste não achado: {n}\n"); }
      string nv0 = c[1] == "LN" ? "Fios_LN_" + c[2].Substring(16) + "_" + c[3].Substring(16) : (c[2].StartsWith("Poste_RE_") && c[3].StartsWith("Poste_RE_") ? "Fios_RE_" + c[2].Substring(9) + "_" + c[3].Substring(9) : "");
      if (nv0 != "" && vaos.Contains(nv0)) { prob++; sb.Append($"  JÁ EXISTE vão {nv0}\n"); }
      sb.Append($"  {(ap ? "liga" : "ligaria")} {c[1]} {c[2]} - {c[3]}\n");
    }
    var luzT = new List<(Transform t, Vector3 destino)>();
    foreach (var c in luz) {
      var achados = cidade.GetComponentsInChildren<Transform>(true).Where(t => t.name == c[1]).ToList();
      if (achados.Count != 1) { prob++; sb.Append($"  poste de luz {c[1]}: {achados.Count} objetos com o nome\n"); continue; }
      var d = new Vector3(F(c[2]), F(c[3]), F(c[4])); luzT.Add((achados[0], d));
      sb.Append($"  {(ap ? "move" : "moveria")} {Caminho(achados[0])} {achados[0].position} -> {d} ({(achados[0].position - d).magnitude:F2} m; ativo na cena: {achados[0].gameObject.activeSelf})\n");
    }
    sb.Append($"postes novos {novos.Count} (RE {novos.Count(c => c[1] == "RE")}, LN {novos.Count(c => c[1] == "LN")}), vãos novos {vs2.Count}, postes de luz a recuar {luzT.Count}, problemas {prob}\n");
    if (ap) {
      if (prob > 0) return sb.Append("RECUSADO: há problemas acima; nada gravado\n").ToString();
      if (medRE > 0.10f || q1LN > 0.10f) return sb.Append("RECUSADO: a fórmula não casa com os cabos de hoje; nada gravado\n").ToString();
      string dst = Path.GetFullPath(FONTE), m0 = Md5(dst); Directory.CreateDirectory(DIR + "antes");
      var copia = DIR + "antes/ReeloCity_antes_I08c_" + m0 + ".unity"; if (!File.Exists(copia)) File.Copy(dst, copia);
      if (Md5(copia) != m0) return "ERRO: cópia de antes com md5 diferente; nada gravado";
      File.WriteAllText(DIR + "antes/i08c_md5_antes.txt", m0 + "\n");
      if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/RedeEletrica", "I08c");
      // 0) postes sem fio enterrados sobem ao chão (antes de pendurar os cabos novos neles)
      foreach (var c in ajn) { var t = P(c[1]); Undo.RecordObject(t, "I08c"); var p = t.position; p.y = F(c[2]); t.position = p; }
      // 1) postes de energia novos (cópia do poste da rede)
      foreach (var c in novos) {
        bool re = c[1] == "RE"; var refP = re ? (c[8] == "1" ? refCant : refLum) : refLN;
        var go = Object.Instantiate(refP.gameObject, re ? postesRE : ln.transform); go.name = c[2]; Undo.RegisterCreatedObjectUndo(go, "I08c");
        var pos = new Vector3(F(c[3]), F(c[4]), F(c[5])); var braco = new Vector3(F(c[6]), 0f, F(c[7])).normalized;
        Quaternion rot;
        if (re) rot = Quaternion.LookRotation(-braco, Vector3.up);                       // braço da luminária (+Y Blender = -z local) para a rua
        else { var lin = new Vector3(F(c[9]), 0f, F(c[10])).normalized; rot = Quaternion.LookRotation(Vector3.Cross(lin, Vector3.up), Vector3.up); }   // x local = linha, cruzeta (z) na perpendicular
        go.transform.SetPositionAndRotation(pos, rot);
        postes[c[2]] = new List<Transform> { go.transform };
      }
      // 2) vãos novos
      var flBT = GameObjectUtility.GetStaticEditorFlags(refBT.gameObject); var flTel = GameObjectUtility.GetStaticEditorFlags(refTel.gameObject); var flLN = GameObjectUtility.GetStaticEditorFlags(refFLN.gameObject);
      int nv = 0;
      foreach (var c in vs2) {
        var A = P(c[2]); var B = P(c[3]); float L = (A.position - B.position).magnitude;
        if (c[1] == "RE") {
          // RE x RE: Fios_RE_aaaa_bbbb; ligação RE x LN (as duas redes já se ligam): Fios_RE_I08c_<poste>_<poste>
          string n = EhRE(A) && EhRE(B) ? "Fios_RE_" + c[2].Substring(9) + "_" + c[3].Substring(9) : "Fios_RE_I08c_" + c[2] + "_" + c[3];
          var go = new GameObject(n); Undo.RegisterCreatedObjectUndo(go, "I08c"); go.transform.SetParent(fiacao, false); go.layer = refBT.gameObject.layer;
          var f1 = new GameObject(n + "_1"); f1.transform.SetParent(go.transform, false); f1.layer = refTel.gameObject.layer;
          var b1 = new Buf(); Tubo(b1, 0, Catenaria(Fix(A, "bt"), Fix(B, "bt"), 0.025f * L), 0.018f, 8, go.transform);
          var b2 = new Buf(); Tubo(b2, 0, Catenaria(Fix(A, "tel1"), Fix(B, "tel1"), 0.02f * L), 0.011f, 6, f1.transform);
          Tubo(b2, 0, Catenaria(Fix(A, "tel2"), Fix(B, "tel2"), 0.02f * L), 0.009f, 6, f1.transform);
          var m1 = Malha(n + "_I08c", b1); var m2 = Malha(n + "_1_I08c", b2);
          AssetDatabase.CreateAsset(m1, PASTA + "/" + n + ".asset"); AssetDatabase.CreateAsset(m2, PASTA + "/" + n + "_1.asset");
          go.AddComponent<MeshFilter>().sharedMesh = m1; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = new[] { refBT.sharedMaterial }; r.shadowCastingMode = refBT.shadowCastingMode;
          f1.AddComponent<MeshFilter>().sharedMesh = m2; var r1 = f1.AddComponent<MeshRenderer>(); r1.sharedMaterials = new[] { refTel.sharedMaterial }; r1.shadowCastingMode = refTel.shadowCastingMode;
          GameObjectUtility.SetStaticEditorFlags(go, flBT); GameObjectUtility.SetStaticEditorFlags(f1, flTel);
        } else {
          string n = "Fios_LN_" + c[2].Substring(16) + "_" + c[3].Substring(16);
          var go = new GameObject(n); Undo.RegisterCreatedObjectUndo(go, "I08c"); go.transform.SetParent(ln.transform, false); go.layer = refFLN.gameObject.layer;
          go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
          int sinal = Vector3.Dot(A.TransformDirection(Vector3.forward), B.TransformDirection(Vector3.forward)) >= 0f ? 1 : -1;
          var b = new Buf();
          for (int k = -1; k <= 1; k++) Tubo(b, 0, Catenaria(Fix(A, "mt", k), Fix(B, "mt", k * sinal), 0.015f * L), 0.007f, 6, go.transform);
          Tubo(b, 1, Catenaria(Fix(A, "bt"), Fix(B, "bt"), 0.025f * L), 0.018f, 6, go.transform);
          Tubo(b, 2, Catenaria(Fix(A, "tel1"), Fix(B, "tel1"), 0.025f * L), 0.011f, 6, go.transform);
          Tubo(b, 2, Catenaria(Fix(A, "tel2"), Fix(B, "tel2"), 0.03f * L), 0.009f, 6, go.transform);
          var m = Malha(n + "_I08c", b); AssetDatabase.CreateAsset(m, PASTA + "/" + n + ".asset");
          go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = refFLN.sharedMaterials; r.shadowCastingMode = refFLN.shadowCastingMode;
          GameObjectUtility.SetStaticEditorFlags(go, flLN);
        }
        nv++;
      }
      // 3) postes de luz recuados (nenhum cabo chega neles: conferido nas pontas dos cabos, ver PROVA)
      foreach (var (t, d) in luzT) { Undo.RecordObject(t, "I08c"); t.position = d; }
      AssetDatabase.SaveAssets();
      EditorSceneManager.MarkSceneDirty(cena); bool gravou = EditorSceneManager.SaveScene(cena);
      sb.Append($"APLICADO: {novos.Count} postes de energia novos, {nv} vãos novos, {luzT.Count} postes de luz recuados; cena gravada {gravou}; md5 antes {m0} depois {Md5(dst)}; cópia {copia}\n");
      sb.Append("PRÓXIMO: regerar os setores do editor e Resources/obstaculos_pipa.bytes (ver PROVA.txt).\n");
    }
    File.WriteAllText(DIR + "i08c_" + modo + ".txt", sb.ToString());
    return sb.ToString();
  }
  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
}
