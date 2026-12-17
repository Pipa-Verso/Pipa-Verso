using UnityEngine; using System.Collections.Generic; using System.Reflection; using System.Linq;
// T21 (21/10/2026, 3ª) — SÓ LEITURA: monta o avatar do Eduardo (save) fora do Play, lê o corpo vestido nos 120 quadros da pose
// sentada com o MESMO código do jogo (CapaBarbeiroGravada.LerCorpoNasPoses) e grava em disco para o ajuste ser medido fora do Unity.
// Nada é salvo na cena; tudo temporário é apagado.
public static class Script {
  const string P = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T21_barbearia_quadro_toalha/trabalho/dump/";
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
  static readonly System.Type TC = typeof(PipaVerse.Demo.CapaBarbeiroGravada);
  [System.Serializable] class DadosPose { public int quadros; public string[] ossos; public float[] rot; public float[] quadril; }

  static Transform raizAv, pescoco, sala, cena, jogadorT; static PipaVerse.AvatarProprio.AvatarMontado montado;
  static Vector3 o; static Quaternion rot; static DadosPose pose; static Transform[] alvo; static Quaternion[] rep;
  static Camera cam; static System.Text.StringBuilder log = new System.Text.StringBuilder();
  static readonly List<Object> lixo = new List<Object>();

  public static string Run() {
    string modo = "dump";
    bool salaAtiva = true, interioresAtivo = true; GameObject interiores = null;
    try {
      System.IO.Directory.CreateDirectory(P);
      foreach (var g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) if (g.name == "Interiores") interiores = g;
      if (interiores == null) return "sem Interiores";
      sala = interiores.transform.Find("Interior_barbearia"); if (sala == null) return "sem Interior_barbearia";
      cena = sala.Find("cena"); var entrada = sala.Find("entrada");
      interioresAtivo = interiores.activeSelf; salaAtiva = sala.gameObject.activeSelf;
      interiores.SetActive(true); sala.gameObject.SetActive(true);
      var f = cena.forward; f.y = 0f; f.Normalize(); o = cena.position; rot = Quaternion.LookRotation(f, Vector3.up);
      log.AppendLine($"cadeira (cena) {o} frente {f}; entrada {(entrada ? entrada.position.ToString() : "-")}; sala ativa antes={salaAtiva} Interiores ativo antes={interioresAtivo}");
      // ---- avatar do Eduardo
      var save = System.IO.File.ReadAllText(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile) + "/AppData/LocalLow/Pipa Verse/Pipa Verse/save/jogador.json");
      var ficha = Newtonsoft.Json.Linq.JObject.Parse(save)["avatarGenies"].ToString();
      var jf = Newtonsoft.Json.Linq.JObject.Parse(ficha);
      foreach (var k in new[] { "gear-hairBase", "gear-hairR", "gear-hairG", "gear-hairB" })
        jf["colors"][k] = Newtonsoft.Json.Linq.JObject.FromObject(new { r = 0.85f, g = 0.42f, b = 0.12f, a = 1f });   // laranja do print
      var av = PipaVerse.AvatarProprio.MontadorAvatar.Montar(jf.ToString(), "t21_avatar_tmp");
      raizAv = av.transform; lixo.Add(av);
      foreach (var t in av.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = PipaVerse.Tri.CamadaJogador;
      montado = av.GetComponent<PipaVerse.AvatarProprio.AvatarMontado>();
      var an = av.GetComponentInChildren<Animator>(true);
      pescoco = an.GetBoneTransform(HumanBodyBones.Neck);
      log.AppendLine("peças: " + string.Join(", ", montado.pecas));
      // o jogador fica a 0,62 m da cadeira (SentarCalculado); a raiz do avatar segue o transform do jogador
      var jg = new GameObject("t21_jogador_tmp"); jg.hideFlags = HideFlags.HideAndDontSave; lixo.Add(jg); jogadorT = jg.transform;
      jogadorT.SetPositionAndRotation(o + f * 0.62f, rot); raizAv.SetPositionAndRotation(jogadorT.position, rot);
      // pose sentada (mesma conta do jogo)
      pose = JsonUtility.FromJson<DadosPose>(Resources.Load<TextAsset>("pose_cadeira_sentado").text);
      var repouso = (Dictionary<Transform, Quaternion>)TC.GetMethod("MedirRepouso", BF).Invoke(null, new object[] { raizAv });
      var mRep = TC.GetMethod("Repouso", BF);
      var porNome = new Dictionary<string, Transform>();
      foreach (var t in raizAv.GetComponentsInChildren<Transform>(true)) if (!porNome.ContainsKey(t.name)) porNome[t.name] = t;
      alvo = new Transform[pose.ossos.Length]; rep = new Quaternion[pose.ossos.Length];
      for (int i = 0; i < alvo.Length; i++) {
        porNome.TryGetValue(pose.ossos[i], out alvo[i]);
        if (alvo[i] != null) { var args = new object[] { raizAv, repouso, alvo[i], null }; if ((bool)mRep.Invoke(null, args)) rep[i] = (Quaternion)args[3]; else alvo[i] = null; }
      }
      // câmera da prévia (CriacaoGenies, modo barbearia) e luz de estúdio do jogo (LuzEstudio, sombra suave na principal)
      var cg = new GameObject("t21_cam_tmp"); cg.hideFlags = HideFlags.HideAndDontSave; lixo.Add(cg); cam = cg.AddComponent<Camera>();
      cam.fieldOfView = 35f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f; cam.cullingMask = ~(1 << PipaVerse.Tri.CamadaPipa);
      var ud = cg.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); ud.renderPostProcessing = true;
      var lgo = new GameObject("t21_luz_tmp"); lgo.hideFlags = HideFlags.HideAndDontSave; lixo.Add(lgo);
      var luz = lgo.AddComponent<PipaVerse.GTA4.LuzEstudio>(); luz.Ligar(jogadorT);
      foreach (var l in lgo.GetComponentsInChildren<Light>(true)) l.gameObject.hideFlags = HideFlags.HideAndDontSave;
      Posar(0f);
      Dump();
    } catch (System.Exception e) { log.AppendLine("ERRO: " + e); }
    finally {
      for (int i = lixo.Count - 1; i >= 0; i--) if (lixo[i] != null) Object.DestroyImmediate(lixo[i]);
      foreach (var g in Object.FindObjectsByType<PipaVerse.Demo.CapaBarbeiroGravada>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.DestroyImmediate(g.gameObject);
      if (sala != null) sala.gameObject.SetActive(salaAtiva);
      if (interiores != null) interiores.SetActive(interioresAtivo);
      System.IO.File.WriteAllText(P + "log_" + modo + ".txt", log.ToString());
    }
    return log.ToString();
  }

  // pose do quadro q (contínuo) = mesma conta de CapaBarbeiroGravada.LerCorpoNasPoses, com mistura entre os dois quadros
  static void Posar(float q) {
    int n = pose.quadros; q = Mathf.Repeat(q, n); int a = Mathf.FloorToInt(q) % n, b = (a + 1) % n; float w = q - Mathf.Floor(q); int nOs = pose.ossos.Length;
    var qa = new Vector3(pose.quadril[3 * a], pose.quadril[3 * a + 1], pose.quadril[3 * a + 2]); var qb = new Vector3(pose.quadril[3 * b], pose.quadril[3 * b + 1], pose.quadril[3 * b + 2]);
    alvo[0].position = o + rot * Vector3.Lerp(qa, qb, w);
    for (int i = 0; i < nOs; i++) {
      if (alvo[i] == null) continue;
      int ia = 4 * (a * nOs + i), ib = 4 * (b * nOs + i);
      var ra = new Quaternion(pose.rot[ia], pose.rot[ia + 1], pose.rot[ia + 2], pose.rot[ia + 3]); var rb = new Quaternion(pose.rot[ib], pose.rot[ib + 1], pose.rot[ib + 2], pose.rot[ib + 3]);
      alvo[i].rotation = rot * Quaternion.Slerp(ra, rb, w) * rep[i];
    }
  }

  static void Dump() {
    montado.TirarCima(true);
    try {
      var go = new GameObject("t21_capa_dump"); go.hideFlags = HideFlags.HideAndDontSave; lixo.Add(go);
      var c = go.AddComponent<PipaVerse.Demo.CapaBarbeiroGravada>();
      TC.GetField("origem", BF).SetValue(c, o); TC.GetField("rot", BF).SetValue(c, rot); TC.GetField("pescocoAvatar", BF).SetValue(c, pescoco);
      if (!(bool)TC.GetMethod("LerArquivo", BF).Invoke(c, null)) throw new System.Exception("LerArquivo");
      var fora = new[] { "cabelo", "boca", "olhoD", "olhoE", "cilios", "sobrancelha", "barba" };
      var rends = new List<SkinnedMeshRenderer>();
      foreach (var smr in raizAv.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
        if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
        string papel = null; montado.papeis.TryGetValue(smr, out papel);
        if (papel != null && System.Array.IndexOf(fora, papel) >= 0) continue;
        if (papel == null && (smr.name.IndexOf("hair", System.StringComparison.OrdinalIgnoreCase) >= 0 || smr.name.IndexOf("cabelo", System.StringComparison.OrdinalIgnoreCase) >= 0)) continue;
        rends.Add(smr); log.AppendLine("malha: " + smr.name + " " + smr.sharedMesh.vertexCount + " papel=" + papel);
      }
      var tDP = TC.GetNestedType("DadosPose", BF);
      var d = JsonUtility.FromJson(Resources.Load<TextAsset>("pose_cadeira_sentado").text, tDP);
      var sw = System.Diagnostics.Stopwatch.StartNew();
      var corpo = TC.GetMethod("LerCorpoNasPoses", BF).Invoke(c, new object[] { raizAv, d, rends });
      log.AppendLine($"LerCorpoNasPoses: {sw.ElapsedMilliseconds} ms (thread principal)");
      var tCo = corpo.GetType();
      var V = (Vector3[][])tCo.GetField("v").GetValue(corpo); var T = (int[])tCo.GetField("tri").GetValue(corpo); var po = (bool[])tCo.GetField("ponta").GetValue(corpo);
      var quadros = (float[][])TC.GetField("quadros", BF).GetValue(c);
      int nCapa = (int)TC.GetField("nCapa", BF).GetValue(c), nGola = (int)TC.GetField("nGola", BF).GetValue(c);
      var triC = (int[])TC.GetField("triCapa", BF).GetValue(c); var triG = (int[])TC.GetField("triGola", BF).GetValue(c);
      System.IO.Directory.CreateDirectory(P);
      for (int q = 0; q < V.Length; q++) {
        using (var w = new System.IO.BinaryWriter(System.IO.File.Create(P + $"q{q:000}.bin"))) {
          w.Write(V[q].Length); foreach (var v in V[q]) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
          w.Write(T.Length); foreach (var i in T) w.Write(i);
          foreach (var b in po) w.Write((byte)(b ? 1 : 0));
          var A = quadros[q];
          w.Write(nCapa); for (int i = 0; i < 3 * nCapa; i++) w.Write(A[i]);
          w.Write(nGola); for (int i = 3 * nCapa; i < 3 * (nCapa + nGola); i++) w.Write(A[i]);
          w.Write(triC.Length); foreach (var i in triC) w.Write(i);
          w.Write(triG.Length); foreach (var i in triG) w.Write(i);
          int p = 3 * (nCapa + nGola); w.Write(A[p]); w.Write(A[p + 1]); w.Write(A[p + 2]);
        }
      }
      log.AppendLine($"{V.Length} quadros gravados em {P}; corpo {V[0].Length} vért, pano {nCapa}, gola {nGola}");
    } finally { montado.TirarCima(false); }
  }

  static bool Corta(Vector3 a, Vector3 b, Vector3 p0, Vector3 p1, Vector3 p2) {
    var e1 = p1 - p0; var e2 = p2 - p0; var d = b - a; var h = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, h);
    if (Mathf.Abs(det) < 1e-12f) return false; float inv = 1f / det; var s = a - p0; float u = Vector3.Dot(s, h) * inv; if (u < 0f || u > 1f) return false;
    var qv = Vector3.Cross(s, e1); float v = Vector3.Dot(d, qv) * inv; if (v < 0f || u + v > 1f) return false; float t = Vector3.Dot(e2, qv) * inv; return t > 0f && t < 1f;
  }

  // grade simples: ponto mais perto na malha (distância real) e lado (normal do triângulo mais perto)
  class Grade {
    readonly List<Vector3> V; readonly List<int> T; readonly float c; readonly Dictionary<long, List<int>> cel = new Dictionary<long, List<int>>();
    static long K(int x, int y, int z) => ((long)(x + 100000) << 40) | ((long)(y + 100000) << 20) | (long)(z + 100000);
    public Grade(List<Vector3> v, List<int> t, float tam) { V = v; T = t; c = tam;
      for (int f = 0; f < t.Count / 3; f++) { var a = v[t[3 * f]]; var b = v[t[3 * f + 1]]; var d = v[t[3 * f + 2]]; var mn = Vector3.Min(a, Vector3.Min(b, d)); var mx = Vector3.Max(a, Vector3.Max(b, d));
        for (int x = Mathf.FloorToInt(mn.x / c); x <= Mathf.FloorToInt(mx.x / c); x++) for (int y = Mathf.FloorToInt(mn.y / c); y <= Mathf.FloorToInt(mx.y / c); y++) for (int z = Mathf.FloorToInt(mn.z / c); z <= Mathf.FloorToInt(mx.z / c); z++) {
          var k = K(x, y, z); if (!cel.TryGetValue(k, out var l)) cel[k] = l = new List<int>(); l.Add(f); } } }
    public bool Perto(Vector3 p, float alc, out float dist, out bool dentro) {
      int R = Mathf.CeilToInt(alc / c); int cx = Mathf.FloorToInt(p.x / c), cy = Mathf.FloorToInt(p.y / c), cz = Mathf.FloorToInt(p.z / c);
      float best = alc * alc; int bf = -1; Vector3 bq = default; var vis = new HashSet<int>(); var cand = new List<(int f, float d)>();
      for (int x = cx - R; x <= cx + R; x++) for (int y = cy - R; y <= cy + R; y++) for (int z = cz - R; z <= cz + R; z++) {
        if (!cel.TryGetValue(K(x, y, z), out var l)) continue;
        foreach (var f in l) { if (!vis.Add(f)) continue; var q = Mais(p, V[T[3 * f]], V[T[3 * f + 1]], V[T[3 * f + 2]]); float d = (q - p).sqrMagnitude; cand.Add((f, d)); if (d < best) { best = d; bf = f; bq = q; } } }
      dist = Mathf.Sqrt(best); dentro = false; if (bf < 0) return false;
      var n = Vector3.Cross(V[T[3 * bf + 1]] - V[T[3 * bf]], V[T[3 * bf + 2]] - V[T[3 * bf]]);
      // lado pela pseudonormal (soma das normais dos triângulos igualmente perto): dobras/bordas da malha não enganam
      float lim = (dist + 0.0005f) * (dist + 0.0005f); var pn = Vector3.zero;
      foreach (var (f, d) in cand) if (d <= lim) pn += Vector3.Cross(V[T[3 * f + 1]] - V[T[3 * f]], V[T[3 * f + 2]] - V[T[3 * f]]).normalized;
      dentro = Vector3.Dot(p - bq, pn) < 0f && dist < 0.03f; return true; }
    static Vector3 Mais(Vector3 p, Vector3 a, Vector3 b, Vector3 c) {
      Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0f && d2 <= 0f) return a;
      Vector3 bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0f && d4 <= d3) return b;
      float vc = d1 * d4 - d3 * d2; if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
      Vector3 cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0f && d5 <= d6) return c;
      float vb = d5 * d2 - d1 * d6; if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
      float va = d3 * d6 - d5 * d4; if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
      float den = 1f / (va + vb + vc); return a + ab * (vb * den) + ac * (vc * den); }
  }
}
