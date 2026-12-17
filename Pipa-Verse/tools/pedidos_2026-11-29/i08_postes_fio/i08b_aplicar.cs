// I08b (30/11/2026) — postes que o T12/T12b deixou SEM NENHUM fio: vãos NOVOS que passam na regra aprovada do T12.
// Listas de candidatos.py (rede nova RE) e candidatos_ln.py (Laje Nova), regra = t12_regra.motivo_vao (sem asfalto por dentro /
// diagonal / esquina, mesmo nível ou rampa ≤ 12 %, telecom ≥ 4,5 m) + não passa por prédio (predios.py) + não passa a < 0,6 m de
// outro poste + nunca um par que o T12/T12b apagou. Rodar DEPOIS do i08_aplicar.cs (independentes; a ordem inversa também serve).
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i08_postes_fio/i08b_aplicar.cs" 600
// Modo: i08b_modo.txt ("medir" padrão / "aplicar"); "aplicar" exige tools/.trava_unity/dono.txt com "I08", ReeloCity sem mudança
// por gravar, e a conferência da fórmula contra os cabos de hoje (mediana ≤ 10 cm, RE e LN).
// RE: vão BT igual ao do gerador (gerar_rede_blender.py etapa_fios, tipo BT): objeto novo Fios_RE_a_b (BT, Cabo_BT_*) + filho
//     Fios_RE_a_b_1 (2 telecom, Cabo_telecom_*), filho da instância RE_Fiacao (o obstáculo da pipa lê todos os filhos dela).
// LN: vão igual ao do gerador da Laje Nova (tools/energia/gerar_energia_ln.py:274-280): 3 MT (flecha 1,5 %), BT (2,5 %), telecom
//     (2,5 % e 3 %), tubos de 6 lados, 1 objeto Fios_LN_aaa_bbb com 3 submalhas/3 materiais (os do Fios_LN de referência), filho
//     direto de ReeloCityBairros/Bairro_LajeNova.
// Pontos no poste: RE nó do glTF local (-lx, lz, -ly); LN malha do poste local (lx, lz, ly) — conferidos contra os cabos de hoje.
// Grava: Assets/PipaVerse/Cenario/RedeEletrica/I08b/*.asset + a cena fonte (cópia antes em antes/ReeloCity_antes_I08b_<md5>.unity).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Linq; using System.Text; using System.Collections.Generic; using System.IO; using System.Text.RegularExpressions;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i08_postes_fio/";
  const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string PASTA = "Assets/PipaVerse/Cenario/RedeEletrica/I08b";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  const float TOPO = 9.3f, Z_CRUZ = 9.0f, Z_BT = 7.3f, Z_TEL1 = 6.2f, Z_TEL2 = 5.9f;
  static float Larg(float z) { float t = Mathf.Max(0f, z) / TOPO; return 0.16f + (0.07f - 0.16f) * t; }
  static readonly string[] NOVOS_RE = { "Fios_RE_0402_0403","Fios_RE_0420_0421","Fios_RE_0421_0422","Fios_RE_0793_0794","Fios_RE_0796_0797",
                                        "Fios_RE_0808_0809","Fios_RE_0401_0403","Fios_RE_0439_0809" };
  static readonly string[] NOVOS_LN = { "Fios_LN_004_005","Fios_LN_015_017","Fios_LN_022_043" };
  static string Md5(string p) { using (var m = System.Security.Cryptography.MD5.Create()) return string.Concat(m.ComputeHash(File.ReadAllBytes(p)).Select(b => b.ToString("x2"))); }

  // ponto(qual) do gerador no eixo local do Blender (X linha, Y cruzeta, Z alto)
  static Vector3 Local(string qual, int k = 0) {
    switch (qual) {
      case "mt": return new Vector3(Larg(Z_CRUZ) + 0.05f, 0.85f * k, Z_CRUZ + 0.255f);
      case "bt": return new Vector3(-(Larg(Z_BT) + 0.07f), 0f, Z_BT + 0.1f);
      case "tel1": return new Vector3(-(Larg(Z_TEL1) + 0.07f), 0f, Z_TEL1);
      default: return new Vector3(-(Larg(Z_TEL2) + 0.07f), 0f, Z_TEL2);
    }
  }
  static Vector3 FixRE(Transform p, string q, int k = 0) { var l = Local(q, k); return p.TransformPoint(new Vector3(-l.x, l.z, -l.y)); }
  static Vector3 FixLN(Transform p, string q, int k = 0) { var l = Local(q, k); return p.TransformPoint(new Vector3(l.x, l.z, l.y)); }
  static List<Vector3> Catenaria(Vector3 a, Vector3 b, float flecha, int seg = 16) {
    var l = new List<Vector3>();
    for (int k = 0; k <= seg; k++) { float t = k / (float)seg; l.Add(Vector3.Lerp(a, b, t) - Vector3.up * (4f * flecha * t * (1f - t))); }
    return l;
  }
  class Buf { public List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public List<Vector2> UV = new List<Vector2>(); public List<List<int>> T = new List<List<int>>(); }
  /// <summary>tubo() do gerador, normal radial, face da frente para fora; triângulos na submalha sub.</summary>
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
  static float ErroMediano(IEnumerable<(Mesh m, Transform t, Vector3[] pts)> casos, int max = 40) {
    var e = new List<float>();
    foreach (var (m, t, pts) in casos) {
      if (e.Count >= max * 2) break; if (m == null || !m.isReadable) continue;
      var vs = m.vertices.Select(x => t.TransformPoint(x)).ToArray(); if (vs.Length == 0) continue;
      foreach (var p in pts) e.Add(vs.Min(x => (x - p).magnitude));
    }
    if (e.Count == 0) return 99f; e.Sort(); return e[e.Count / 2];
  }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    string modo = File.Exists(DIR + "i08b_modo.txt") ? File.ReadAllText(DIR + "i08b_modo.txt").Trim() : "medir";
    bool ap = modo == "aplicar";
    var sb = new StringBuilder($"I08b modo={modo} {System.DateTime.Now:dd/MM HH:mm:ss}\n");
    if (ap && (!File.Exists(TRAVA) || !File.ReadAllText(TRAVA).ToUpperInvariant().Contains("I08"))) return "RECUSADO: trava sem I08";
    var cena = SceneManager.GetActiveScene();
    if (cena.path != FONTE) {
      for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: há cena aberta com mudança por gravar (" + SceneManager.GetSceneAt(i).path + ")";
      cena = EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
    }
    if (ap && cena.isDirty) return "RECUSADO: a ReeloCity aberta tem mudança por gravar";
    var rede = GameObject.Find("ReeloCityBairros/RedeEletrica"); var ln = GameObject.Find("ReeloCityBairros/Bairro_LajeNova");
    if (rede == null || ln == null) return "ERRO: RedeEletrica ou Bairro_LajeNova não achado";
    var fiacao = rede.transform.Find("RE_Fiacao"); if (fiacao == null) return "ERRO: RedeEletrica/RE_Fiacao não achado";
    // índices
    var pRE = new Dictionary<int, List<Transform>>(); var vRE = new Dictionary<string, Transform>();
    var rxP = new Regex(@"^Poste_RE_(\d{4})(\.\d+)?$"); var rxV = new Regex(@"^(Fios_RE_\d{4}_\d{4})(\.\d+)?$");
    foreach (var t in rede.GetComponentsInChildren<Transform>(true)) {
      var m = rxP.Match(t.name); if (m.Success) { int i = int.Parse(m.Groups[1].Value); if (!pRE.TryGetValue(i, out var l)) pRE[i] = l = new List<Transform>(); l.Add(t); continue; }
      m = rxV.Match(t.name); if (m.Success) vRE[m.Groups[1].Value] = t;
    }
    var pLN = new Dictionary<int, Transform>(); var vLN = new Dictionary<string, Transform>();
    foreach (Transform t in ln.transform) {
      var m = Regex.Match(t.name, @"^PosteEnergia_LN_(\d{3})$"); if (m.Success) { pLN[int.Parse(m.Groups[1].Value)] = t; continue; }
      if (Regex.IsMatch(t.name, @"^Fios_LN_\d{3}_\d{3}$")) vLN[t.name] = t;
    }
    Transform PR(int i) => pRE.TryGetValue(i, out var l) && l.Count == 1 ? l[0] : null;
    Transform PL(int i) => pLN.TryGetValue(i, out var t) ? t : null;
    // referências e conferência da fórmula
    MeshRenderer refBT = null, refTel = null, refLN = null;
    var casosRE = new List<(Mesh, Transform, Vector3[])>(); var casosLN = new List<(Mesh, Transform, Vector3[])>();
    foreach (var kv in vRE) {
      var t = kv.Value; var mr = t.GetComponent<MeshRenderer>(); var mf = t.GetComponent<MeshFilter>();
      if (mr == null || mf == null || mf.sharedMesh == null || mr.sharedMaterial == null || !mr.sharedMaterial.name.StartsWith("Cabo_BT")) continue;
      var f1 = t.Find(t.name + "_1"); var mr1 = f1 ? f1.GetComponent<MeshRenderer>() : null;
      if (mr1 == null || mr1.sharedMaterial == null || !mr1.sharedMaterial.name.StartsWith("Cabo_telecom")) continue;
      if (refBT == null) { refBT = mr; refTel = mr1; }
      var c = kv.Key.Split('_'); var A = PR(int.Parse(c[2])); var B = PR(int.Parse(c[3])); if (A == null || B == null) continue;
      casosRE.Add((mf.sharedMesh, t, new[] { FixRE(A, "bt"), FixRE(B, "bt") }));
    }
    foreach (var kv in vLN) {
      var t = kv.Value; var mr = t.GetComponent<MeshRenderer>(); var mf = t.GetComponent<MeshFilter>();
      if (mr == null || mf == null || mf.sharedMesh == null || mr.sharedMaterials.Length != 3) continue;
      var c = kv.Key.Split('_'); var A = PL(int.Parse(c[2])); var B = PL(int.Parse(c[3])); if (A == null || B == null) continue;
      if (refLN == null && kv.Key == "Fios_LN_006_012") refLN = mr;
      casosLN.Add((mf.sharedMesh, t, new[] { FixLN(A, "bt"), FixLN(B, "bt") }));
    }
    if (refLN == null) refLN = vLN.Values.Select(t => t.GetComponent<MeshRenderer>()).FirstOrDefault(r => r != null && r.sharedMaterials.Length == 3);
    if (refBT == null || refLN == null) return sb.Append("ERRO: sem cabo de referência (RE BT ou LN)\n").ToString();
    // RE: os cabos de hoje batem na fórmula (P05 pôs as pontas no isolador). LN: metade dos Fios_LN de hoje tem a ponta fora do poste
    // (0,2–2,6 m, defeito antigo, ver PROVA); por isso o LN confere pelo MENOR quartil (os que estão certos batem em ~1 cm).
    float medRE = ErroMediano(casosRE);
    var eLN = new List<float>();
    foreach (var (m, t, pts) in casosLN) { if (m == null || !m.isReadable) continue; var vs = m.vertices.Select(x => t.TransformPoint(x)).ToArray(); foreach (var p in pts) eLN.Add(vs.Min(x => (x - p).magnitude)); }
    eLN.Sort(); float q1LN = eLN.Count > 0 ? eLN[eLN.Count / 4] : 99f;
    sb.Append($"referências: RE {refBT.name}/{refTel.name} [{refBT.sharedMaterial.name}, {refTel.sharedMaterial.name}]; LN {refLN.name} [{string.Join(", ", refLN.sharedMaterials.Select(x => x ? x.name : "null"))}]\n");
    sb.Append($"conferência da fórmula: RE mediana {medRE:F3} m ({casosRE.Count} cabos); LN 1º quartil {q1LN:F3} m ({eLN.Count} pontas)\n");
    // planos
    var fazRE = new List<(string n, Transform A, Transform B)>(); var fazLN = new List<(string n, Transform A, Transform B)>(); int prob = 0;
    foreach (var n in NOVOS_RE) {
      var c = n.Split('_'); var A = PR(int.Parse(c[2])); var B = PR(int.Parse(c[3]));
      if (vRE.ContainsKey(n)) { sb.Append($"  já existe: {n}\n"); continue; }
      if (A == null || B == null) { prob++; sb.Append($"  poste não achado: {n}\n"); continue; }
      float L = (A.position - B.position).magnitude, dz = Mathf.Abs(A.position.y - B.position.y);
      float baixo = Z_TEL2 - 0.02f * L - 0.5f * dz;
      bool ok = L >= 2f && L <= 41f && (dz <= 1.5f || dz / L <= 0.12f) && baixo >= 4.5f;
      sb.Append($"  {(ap && ok ? "liga" : ok ? "ligaria" : "RECUSADO")} {n}: L {L:F1} m, Δy {dz:F2} m, telecom ≥ {baixo:F2} m\n");
      if (ok) fazRE.Add((n, A, B)); else prob++;
    }
    foreach (var n in NOVOS_LN) {
      var c = n.Split('_'); var A = PL(int.Parse(c[2])); var B = PL(int.Parse(c[3]));
      if (vLN.ContainsKey(n)) { sb.Append($"  já existe: {n}\n"); continue; }
      if (A == null || B == null) { prob++; sb.Append($"  poste não achado: {n}\n"); continue; }
      float L = (A.position - B.position).magnitude, dz = Mathf.Abs(A.position.y - B.position.y);
      float baixo = Z_TEL2 - 0.03f * L - 0.5f * dz;
      bool ok = L >= 2f && L <= 41f && (dz <= 1.5f || dz / L <= 0.12f) && baixo >= 4.5f;
      sb.Append($"  {(ap && ok ? "liga" : ok ? "ligaria" : "RECUSADO")} {n}: L {L:F1} m, Δy {dz:F2} m, telecom ≥ {baixo:F2} m\n");
      if (ok) fazLN.Add((n, A, B)); else prob++;
    }
    sb.Append($"RE {fazRE.Count}/{NOVOS_RE.Length}, LN {fazLN.Count}/{NOVOS_LN.Length}, problemas {prob}\n");
    if (ap) {
      if (medRE > 0.10f || q1LN > 0.10f) return sb.Append("RECUSADO: a fórmula não casa com os cabos de hoje; nada gravado\n").ToString();
      if (fazRE.Count + fazLN.Count == 0) return sb.Append("nada a ligar (já aplicado?)\n").ToString();
      string dst = Path.GetFullPath(FONTE), m0 = Md5(dst); Directory.CreateDirectory(DIR + "antes");
      var copia = DIR + "antes/ReeloCity_antes_I08b_" + m0 + ".unity"; if (!File.Exists(copia)) File.Copy(dst, copia);
      if (Md5(copia) != m0) return "ERRO: cópia de antes com md5 diferente; nada gravado";
      File.WriteAllText(DIR + "antes/i08b_md5_antes.txt", m0 + "\n");
      if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/RedeEletrica", "I08b");
      var flBT = GameObjectUtility.GetStaticEditorFlags(refBT.gameObject); var flTel = GameObjectUtility.GetStaticEditorFlags(refTel.gameObject); var flLN = GameObjectUtility.GetStaticEditorFlags(refLN.gameObject);
      foreach (var (n, A, B) in fazRE) {
        float L = (A.position - B.position).magnitude;
        var go = new GameObject(n); Undo.RegisterCreatedObjectUndo(go, "I08b"); go.transform.SetParent(fiacao, false); go.layer = refBT.gameObject.layer;
        var f1 = new GameObject(n + "_1"); f1.transform.SetParent(go.transform, false); f1.layer = refTel.gameObject.layer;
        var b1 = new Buf(); Tubo(b1, 0, Catenaria(FixRE(A, "bt"), FixRE(B, "bt"), 0.025f * L), 0.018f, 8, go.transform);
        var b2 = new Buf(); Tubo(b2, 0, Catenaria(FixRE(A, "tel1"), FixRE(B, "tel1"), 0.02f * L), 0.011f, 6, f1.transform);
        Tubo(b2, 0, Catenaria(FixRE(A, "tel2"), FixRE(B, "tel2"), 0.02f * L), 0.009f, 6, f1.transform);
        var m1 = Malha(n + "_I08b", b1); var m2 = Malha(n + "_1_I08b", b2);
        AssetDatabase.CreateAsset(m1, PASTA + "/" + n + ".asset"); AssetDatabase.CreateAsset(m2, PASTA + "/" + n + "_1.asset");
        go.AddComponent<MeshFilter>().sharedMesh = m1; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = new[] { refBT.sharedMaterial }; r.shadowCastingMode = refBT.shadowCastingMode; r.receiveShadows = refBT.receiveShadows;
        f1.AddComponent<MeshFilter>().sharedMesh = m2; var r1 = f1.AddComponent<MeshRenderer>(); r1.sharedMaterials = new[] { refTel.sharedMaterial }; r1.shadowCastingMode = refTel.shadowCastingMode; r1.receiveShadows = refTel.receiveShadows;
        GameObjectUtility.SetStaticEditorFlags(go, flBT); GameObjectUtility.SetStaticEditorFlags(f1, flTel);
      }
      foreach (var (n, A, B) in fazLN) {
        float L = (A.position - B.position).magnitude;
        var go = new GameObject(n); Undo.RegisterCreatedObjectUndo(go, "I08b"); go.transform.SetParent(ln.transform, false); go.layer = refLN.gameObject.layer;
        go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity;
        int sinal = Vector3.Dot(A.TransformDirection(Vector3.forward), B.TransformDirection(Vector3.forward)) >= 0f ? 1 : -1;
        var b = new Buf();
        for (int k = -1; k <= 1; k++) Tubo(b, 0, Catenaria(FixLN(A, "mt", k), FixLN(B, "mt", k * sinal), 0.015f * L), 0.007f, 6, go.transform);
        Tubo(b, 1, Catenaria(FixLN(A, "bt"), FixLN(B, "bt"), 0.025f * L), 0.018f, 6, go.transform);
        Tubo(b, 2, Catenaria(FixLN(A, "tel1"), FixLN(B, "tel1"), 0.025f * L), 0.011f, 6, go.transform);
        Tubo(b, 2, Catenaria(FixLN(A, "tel2"), FixLN(B, "tel2"), 0.03f * L), 0.009f, 6, go.transform);
        var m = Malha(n + "_I08b", b); AssetDatabase.CreateAsset(m, PASTA + "/" + n + ".asset");
        go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = refLN.sharedMaterials; r.shadowCastingMode = refLN.shadowCastingMode; r.receiveShadows = refLN.receiveShadows;
        GameObjectUtility.SetStaticEditorFlags(go, flLN);
      }
      AssetDatabase.SaveAssets();
      EditorSceneManager.MarkSceneDirty(cena); bool gravou = EditorSceneManager.SaveScene(cena);
      sb.Append($"APLICADO: RE {fazRE.Count} + LN {fazLN.Count} vãos novos ({PASTA}); cena gravada {gravou}; md5 antes {m0} depois {Md5(dst)}; cópia {copia}\n");
      sb.Append("PRÓXIMO: regerar os setores do editor e Resources/obstaculos_pipa.bytes (ver PROVA.txt).\n");
    }
    File.WriteAllText(DIR + "i08b_" + modo + ".txt", sb.ToString());
    return sb.ToString();
  }
}
