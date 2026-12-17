// I08 (29/11/2026) — postes SEM FIO na avenida da praia (Av_Anel_Vila / Perimetral sul) e nas outras avenidas com canteiro.
// Eduardo: "Ainda aqui tem um monte de postes sem fio nessa região." (imagens/item08_postes_sem_fio.png)
// CAUSA (PROVA.txt): tools/energia/cidade/gerar_rede_blender.py:275-282 — vão BT entre dois postes de CANTEIRO (so_mt = True) não
// desenha nada: o MT só sai se tipo == "MT" e o BT/telecom só sai se not so_mt. Resultado: 50 nós Fios_RE_a_b VAZIOS (sem malha)
// no RE_Fiacao.glb; 4 deles já saíram pelo T12 (diagonal / por dentro da rua) -> 46 ficam na cena como objeto vazio.
// CONSERTO: o MESMO cabo que o gerador faz para um vão BT (BT multiplexado Ø36 mm flecha 0,025·L + 2 telecom Ø22/Ø18 mm
// flecha 0,02·L, 16 segmentos, tubo de 8/6 lados), pendurado nos postes de HOJE (Poste_RE_NNNN da instância RE_Postes, com as
// mudanças do P05), nos pontos do modelo do poste (armação BT a 7,3 m, telecom 6,2 e 5,9 m, na face -X local do Blender).
// Estrutura igual à dos outros vãos BT da cena: pai Fios_RE_a_b = BT (material Cabo_BT_*), filho Fios_RE_a_b_1 = telecom.
// Roda FORA do Play pelo tools/rs.sh, editor ABERTO:
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i08_postes_fio/i08_aplicar.cs" 600
// Modo: arquivo i08_modo.txt nesta pasta ("medir" padrão = confere tudo e grava i08_medir.txt sem mexer; "aplicar" = grava).
// "aplicar" exige tools/.trava_unity/dono.txt com "I08" e a ReeloCity sem mudança por gravar; recusa se a conferência da
// fórmula contra os cabos BT que já existem der erro mediano > 10 cm.
// Grava: Assets/PipaVerse/Cenario/RedeEletrica/I08/*.asset (92 malhas) + a cena fonte (cópia antes em antes/).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Linq; using System.Text; using System.Collections.Generic; using System.IO; using System.Text.RegularExpressions;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i08_postes_fio/";
  const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string PASTA = "Assets/PipaVerse/Cenario/RedeEletrica/I08";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  // gerar_rede_blender.py: TOPO, Z_BT, Z_TEL1, Z_TEL2 e larg(z)
  const float TOPO = 9.3f, Z_BT = 7.3f, Z_TEL1 = 6.2f, Z_TEL2 = 5.9f;
  static float Larg(float z) { float t = Mathf.Max(0f, z) / TOPO; return 0.16f + (0.07f - 0.16f) * t; }
  static readonly string[] ALVO = {
    "Fios_RE_0065_0066","Fios_RE_0093_0094","Fios_RE_0094_0095","Fios_RE_0095_0096","Fios_RE_0096_0097","Fios_RE_0097_0098","Fios_RE_0098_0099",
    "Fios_RE_0199_0200","Fios_RE_0200_0201","Fios_RE_0208_0209","Fios_RE_0209_0210","Fios_RE_0222_0223","Fios_RE_0223_0224","Fios_RE_0224_0225",
    "Fios_RE_0225_0226","Fios_RE_0226_0227","Fios_RE_0227_0228","Fios_RE_0272_0273","Fios_RE_0273_0274","Fios_RE_0274_0275","Fios_RE_0275_0276",
    "Fios_RE_0286_0287","Fios_RE_0287_0288","Fios_RE_0288_0289","Fios_RE_0289_0290","Fios_RE_0312_0313","Fios_RE_0313_0314","Fios_RE_0314_0315",
    "Fios_RE_0315_0316","Fios_RE_0316_0317","Fios_RE_0317_0318","Fios_RE_0356_0357","Fios_RE_0358_0359","Fios_RE_0360_0361","Fios_RE_0362_0363",
    "Fios_RE_0363_0364","Fios_RE_0364_0365","Fios_RE_0365_0366","Fios_RE_0366_0367","Fios_RE_0367_0368","Fios_RE_0368_0369","Fios_RE_0369_0370",
    "Fios_RE_0516_0517","Fios_RE_0517_0518","Fios_RE_0520_0521","Fios_RE_0521_0522" };
  static string Md5(string p) { using (var m = System.Security.Cryptography.MD5.Create()) return string.Concat(m.ComputeHash(File.ReadAllBytes(p)).Select(b => b.ToString("x2"))); }

  /// <summary>Ponto de fixação no poste: (lx, ly, lz) no eixo LOCAL do Blender (X = linha, Z = alto) -> Unity local do nó do glTF
  /// (glTF (x, z, -y), glTFast nega x => (-lx, lz, -ly)); confere com P05 fixacoes_unity_local.json (BT = (0,159; 7,4; 0)).</summary>
  static Vector3 Fix(Transform poste, float z, float dz) {
    float lx = -(Larg(z) + 0.07f);
    return poste.TransformPoint(new Vector3(-lx, z + dz, 0f));
  }
  static List<Vector3> Catenaria(Vector3 a, Vector3 b, float flecha, int seg = 16) {
    var l = new List<Vector3>();
    for (int k = 0; k <= seg; k++) { float t = k / (float)seg; l.Add(Vector3.Lerp(a, b, t) - Vector3.up * (4f * flecha * t * (1f - t))); }
    return l;
  }

  /// <summary>Tubo igual ao tubo() do gerador (anéis perpendiculares ao cabo), com normal radial (o FiosLod engrossa pela normal)
  /// e a face da frente para fora (confere o sentido no 1º triângulo).</summary>
  static void Tubo(List<Vector3> pts, float raio, int lados, Transform dono, List<Vector3> V, List<Vector3> N, List<Vector2> UV, List<int> T) {
    int v0 = V.Count; var aneis = new List<Vector3[]>(); var nrm = new List<Vector3[]>();
    for (int k = 0; k < pts.Count; k++) {
      var d = (pts[Mathf.Min(k + 1, pts.Count - 1)] - pts[Mathf.Max(k - 1, 0)]).normalized;
      var u = Vector3.Cross(d, Vector3.up); if (u.magnitude < 1e-4f) u = Vector3.right; u.Normalize();
      var v = Vector3.Cross(d, u).normalized;
      var r = new Vector3[lados]; var n = new Vector3[lados];
      for (int q = 0; q < lados; q++) { float an = 2f * Mathf.PI * q / lados; n[q] = (u * Mathf.Cos(an) + v * Mathf.Sin(an)).normalized; r[q] = pts[k] + n[q] * raio; }
      aneis.Add(r); nrm.Add(n);
    }
    // sentido: triângulo (a, b, c) com normal Cross(b-a, c-a) para fora
    var a0 = aneis[0][0]; var b0 = aneis[0][1 % lados]; var c0 = aneis[1][1 % lados];
    bool inv = Vector3.Dot(Vector3.Cross(b0 - a0, c0 - a0), nrm[0][0] + nrm[0][1 % lados]) < 0f;
    for (int k = 0; k < aneis.Count; k++)
      for (int q = 0; q < lados; q++) { V.Add(dono.InverseTransformPoint(aneis[k][q])); N.Add(dono.InverseTransformDirection(nrm[k][q]).normalized); UV.Add(new Vector2(q / (float)lados, k / (float)(aneis.Count - 1))); }
    for (int k = 0; k < aneis.Count - 1; k++)
      for (int q = 0; q < lados; q++) {
        int a = v0 + k * lados + q, b = v0 + k * lados + (q + 1) % lados, c = v0 + (k + 1) * lados + (q + 1) % lados, e = v0 + (k + 1) * lados + q;
        if (!inv) { T.Add(a); T.Add(b); T.Add(c); T.Add(a); T.Add(c); T.Add(e); } else { T.Add(a); T.Add(c); T.Add(b); T.Add(a); T.Add(e); T.Add(c); }
      }
  }
  static Mesh Malha(string nome, System.Action<List<Vector3>, List<Vector3>, List<Vector2>, List<int>> f) {
    var V = new List<Vector3>(); var N = new List<Vector3>(); var UV = new List<Vector2>(); var T = new List<int>();
    f(V, N, UV, T);
    var m = new Mesh { name = nome }; m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, UV); m.SetTriangles(T, 0); m.RecalculateBounds(); m.RecalculateTangents();
    return m;
  }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    string modo = File.Exists(DIR + "i08_modo.txt") ? File.ReadAllText(DIR + "i08_modo.txt").Trim() : "medir";
    bool ap = modo == "aplicar";
    var sb = new StringBuilder($"I08 modo={modo} {System.DateTime.Now:dd/MM HH:mm:ss}\n");
    if (ap && (!File.Exists(TRAVA) || !File.ReadAllText(TRAVA).ToUpperInvariant().Contains("I08"))) return "RECUSADO: trava sem I08";
    var cena = SceneManager.GetActiveScene();
    if (cena.path != FONTE) {
      for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "RECUSADO: há cena aberta com mudança por gravar (" + SceneManager.GetSceneAt(i).path + ")";
      cena = EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
    }
    if (ap && cena.isDirty) return "RECUSADO: a ReeloCity aberta tem mudança por gravar";
    var rede = GameObject.Find("ReeloCityBairros/RedeEletrica");
    if (rede == null) return "ERRO: ReeloCityBairros/RedeEletrica não achado";
    var postes = new Dictionary<int, List<Transform>>(); var vaos = new Dictionary<string, List<Transform>>();
    var rxP = new Regex(@"^Poste_RE_(\d{4})(\.\d+)?$"); var rxV = new Regex(@"^(Fios_RE_\d{4}_\d{4})(\.\d+)?$");
    foreach (var t in rede.GetComponentsInChildren<Transform>(true)) {
      var m = rxP.Match(t.name); if (m.Success) { int i = int.Parse(m.Groups[1].Value); if (!postes.TryGetValue(i, out var l)) postes[i] = l = new List<Transform>(); l.Add(t); continue; }
      m = rxV.Match(t.name); if (m.Success) { if (!vaos.TryGetValue(m.Groups[1].Value, out var l)) vaos[m.Groups[1].Value] = l = new List<Transform>(); l.Add(t); }
    }
    sb.Append($"postes RE achados {postes.Count}, vãos RE achados {vaos.Count}\n");
    Transform P(int i) => postes.TryGetValue(i, out var l) && l.Count == 1 ? l[0] : null;

    // ---- referência: vão BT que já existe (pai com Cabo_BT_*, filho _1 com Cabo_telecom_*) -> materiais, flags, camada, sombra;
    //      e conferência da fórmula: ponta calculada x vértice mais perto da malha real do cabo BT (mundo)
    MeshRenderer refBT = null, refTel = null; var erros = new List<float>();
    foreach (var kv in vaos) {
      if (kv.Value.Count != 1) continue; var t = kv.Value[0];
      var mr = t.GetComponent<MeshRenderer>(); var mf = t.GetComponent<MeshFilter>();
      if (mr == null || mf == null || mf.sharedMesh == null || mr.sharedMaterial == null || !mr.sharedMaterial.name.StartsWith("Cabo_BT")) continue;
      var f1 = t.Find(t.name + "_1"); var mr1 = f1 ? f1.GetComponent<MeshRenderer>() : null;
      if (mr1 == null || mr1.sharedMaterial == null || !mr1.sharedMaterial.name.StartsWith("Cabo_telecom")) continue;
      if (refBT == null) { refBT = mr; refTel = mr1; }
      if (erros.Count >= 40 || !mf.sharedMesh.isReadable) continue;
      var c = kv.Key.Split('_'); var A = P(int.Parse(c[2])); var B = P(int.Parse(c[3])); if (A == null || B == null) continue;
      var vs = mf.sharedMesh.vertices.Select(x => t.TransformPoint(x)).ToArray(); if (vs.Length == 0) continue;
      foreach (var p in new[] { Fix(A, Z_BT, 0.1f), Fix(B, Z_BT, 0.1f) }) erros.Add(vs.Min(x => (x - p).magnitude));
    }
    if (refBT == null) return sb.Append("ERRO: nenhum vão BT de referência (pai Cabo_BT + filho _1 Cabo_telecom) achado\n").ToString();
    erros.Sort(); float med = erros.Count > 0 ? erros[erros.Count / 2] : 99f;
    sb.Append($"referência: {Caminho(refBT.transform)} [{refBT.sharedMaterial.name}] + {refTel.name} [{refTel.sharedMaterial.name}]\n");
    sb.Append($"conferência da fórmula (ponta BT calculada x malha real, {erros.Count} pontas): mediana {med:F3} m, máx {(erros.Count > 0 ? erros[erros.Count - 1] : 0):F3} m (tubo Ø36 mm => ~0,018 m é o esperado)\n");

    // ---- alvo
    var fazer = new List<(Transform t, Transform A, Transform B)>(); int jaTem = 0, falta = 0;
    foreach (var n in ALVO) {
      if (!vaos.TryGetValue(n, out var l)) { falta++; sb.Append($"  não achado: {n}\n"); continue; }
      if (l.Count != 1) { falta++; sb.Append($"  {l.Count} objetos com o nome {n}: pulo\n"); continue; }
      var t = l[0]; var mf = t.GetComponent<MeshFilter>();
      if ((mf != null && mf.sharedMesh != null) || t.GetComponent<MeshRenderer>() != null || t.childCount > 0) { jaTem++; sb.Append($"  já tem malha/filho: {n} (já aplicado?)\n"); continue; }
      var c = n.Split('_'); var A = P(int.Parse(c[2])); var B = P(int.Parse(c[3]));
      if (A == null || B == null) { falta++; sb.Append($"  poste não achado (ou repetido) para {n}\n"); continue; }
      float L = (A.position - B.position).magnitude;
      // menor altura do telecom de baixo sobre a base mais alta (regra R4 do T12: ≥ 4,5 m)
      float baixo = Z_TEL2 - 0.02f * L - Mathf.Abs(A.position.y - B.position.y) * 0.5f;
      sb.Append($"  {(ap ? "liga" : "ligaria")} {n}: L {L:F1} m, bases y {A.position.y:F2}/{B.position.y:F2}, telecom mais baixo ≈ {baixo:F2} m sobre a base\n");
      if (L < 2f || L > 45f || baixo < 4.5f) { falta++; sb.Append($"    RECUSADO {n}: fora da regra (L 2–45 m, telecom ≥ 4,5 m)\n"); continue; }
      fazer.Add((t, A, B));
    }
    sb.Append($"alvo {ALVO.Length}: a ligar {fazer.Count}, já tinham {jaTem}, problemas {falta}\n");
    if (ap) {
      if (med > 0.10f) return sb.Append("RECUSADO: a fórmula não casa com os cabos de hoje (mediana > 10 cm); nada gravado\n").ToString();
      if (fazer.Count == 0) return sb.Append("nada a ligar (já aplicado?)\n").ToString();
      string dst = Path.GetFullPath(FONTE), m0 = Md5(dst); Directory.CreateDirectory(DIR + "antes");
      var copia = DIR + "antes/ReeloCity_antes_I08_" + m0 + ".unity"; if (!File.Exists(copia)) File.Copy(dst, copia);
      if (Md5(copia) != m0) return "ERRO: cópia de antes com md5 diferente; nada gravado";
      File.WriteAllText(DIR + "antes/i08_md5_antes.txt", m0 + "\n");
      if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/RedeEletrica", "I08");
      var flags = GameObjectUtility.GetStaticEditorFlags(refBT.gameObject); var flags1 = GameObjectUtility.GetStaticEditorFlags(refTel.gameObject);
      int ok = 0;
      foreach (var (t, A, B) in fazer) {
        float L = (A.position - B.position).magnitude;
        var mBT = Malha(t.name + "_I08", (V, N, UV, T) => Tubo(Catenaria(Fix(A, Z_BT, 0.1f), Fix(B, Z_BT, 0.1f), 0.025f * L), 0.018f, 8, t, V, N, UV, T));
        var filho = new GameObject(t.name + "_1"); Undo.RegisterCreatedObjectUndo(filho, "I08");
        filho.transform.SetParent(t, false); filho.layer = refTel.gameObject.layer;
        var mTel = Malha(t.name + "_1_I08", (V, N, UV, T) => {
          Tubo(Catenaria(Fix(A, Z_TEL1, 0f), Fix(B, Z_TEL1, 0f), 0.02f * L), 0.011f, 6, filho.transform, V, N, UV, T);
          Tubo(Catenaria(Fix(A, Z_TEL2, 0f), Fix(B, Z_TEL2, 0f), 0.02f * L), 0.009f, 6, filho.transform, V, N, UV, T); });
        AssetDatabase.CreateAsset(mBT, PASTA + "/" + t.name + ".asset"); AssetDatabase.CreateAsset(mTel, PASTA + "/" + t.name + "_1.asset");
        Undo.AddComponent<MeshFilter>(t.gameObject).sharedMesh = mBT; var r = Undo.AddComponent<MeshRenderer>(t.gameObject);
        r.sharedMaterials = new[] { refBT.sharedMaterial }; r.shadowCastingMode = refBT.shadowCastingMode; r.receiveShadows = refBT.receiveShadows;
        filho.AddComponent<MeshFilter>().sharedMesh = mTel; var r1 = filho.AddComponent<MeshRenderer>();
        r1.sharedMaterials = new[] { refTel.sharedMaterial }; r1.shadowCastingMode = refTel.shadowCastingMode; r1.receiveShadows = refTel.receiveShadows;
        GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags); GameObjectUtility.SetStaticEditorFlags(filho, flags1);
        ok++;
      }
      AssetDatabase.SaveAssets();
      EditorSceneManager.MarkSceneDirty(cena); bool gravou = EditorSceneManager.SaveScene(cena);
      sb.Append($"APLICADO: {ok} vãos ligados ({2 * ok} malhas em {PASTA}); cena gravada {gravou}; md5 antes {m0} depois {Md5(dst)}; cópia {copia}\n");
      sb.Append("PRÓXIMO: regerar os setores do editor (o12f_gerar_cidade.cs) e Resources/obstaculos_pipa.bytes (pipa_obstaculos_gerar.cs) — ver PROVA.txt.\n");
    }
    File.WriteAllText(DIR + "i08_" + modo + ".txt", sb.ToString());
    return sb.ToString();
  }
  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
}
