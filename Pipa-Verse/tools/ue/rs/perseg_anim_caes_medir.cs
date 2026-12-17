// 12/11/2026 (perseguição, animações APROVADAS do perseguicao_APROVADA_2026-11-12.blend): galope de 8 m/s dos cães e o cão com a
// pipa na boca latindo. O clipe é montado a partir da pose de TODOS os ossos do Blender (dados/<acao>.json, exportar_caes_json.py)
// no esqueleto do kit Bublisher do jogo: o mapa Blender→Unity é achado pelo repouso (cabeças dos ossos do Blender × bindposes do
// SkinnedMeshRenderer do Unity) e cada osso recebe, quadro a quadro, a MESMA variação do Blender (U(f) = M·A(f)·A0⁻¹·M⁻¹·U0) —
// não depende da orientação dos ossos no FBX. Mede no Unity (cena de prévia, sem tocar na cena do jogo): juntas × Blender,
// almofada × chão (y=0 da raiz do Animator), deslize no apoio na velocidade do jogo (anim.speed = v / V), pipa × cão, fotos.
// ARG: "medir" (nada gravado) ou "aplicar" (grava Assets/PipaVerse/Animacoes/Animais/<clipe>.anim + estado no Cao_<raca>.controller).
using UnityEngine; using UnityEditor; using UnityEditor.Animations; using UnityEditor.SceneManagement;
using System.Linq; using System.Text; using System.IO; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/perseguicao/unity_anim/";
  const string PASTA = "Assets/PipaVerse/Animacoes/Animais/";
  const string MODO = "medir";
  static readonly (string acao, string raca, string estado, string clipe)[] L = {
    ("cao_cur_galope_8ms", "cur", "Galope8", "Cao_cur_galope_8ms"),
    ("cao_german_galope_8ms", "germanshepherd", "Galope8", "Cao_germanshepherd_galope_8ms"),
    ("cao_pug_galope_8ms", "pug", "Galope8", "Cao_pug_galope_8ms"),
    ("cao_chihuahua_galope_8ms", "chihuahua", "Galope8", "Cao_chihuahua_galope_8ms"),
    ("cao_cur_pipa_boca_latindo", "cur", "GalopePipa", "Cao_cur_pipa_boca_latindo"),
  };
  static readonly string[] MAND = { "DEF-jaw_master", "DEF-jaw", "DEF-chin", "DEF-chin.001", "DEF-jaw.L", "DEF-jaw.L.001", "DEF-jaw.R", "DEF-jaw.R.001",
    "DEF-chin.L", "DEF-chin.R", "DEF-teeth.B", "DEF-tongue", "DEF-tongue.001", "DEF-tongue.002", "DEF-lip.B.L", "DEF-lip.B.L.001", "DEF-lip.B.R", "DEF-lip.B.R.001" };
  static StringBuilder sb; static string ARG;

  public static string Run() {
    sb = new StringBuilder(); ARG = MODO.StartsWith("@") ? "medir" : MODO;
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "Play/compilando: nada feito";
    bool aplicar = ARG == "aplicar";
    var cena = EditorSceneManager.NewPreviewScene();
    var cfg = new JObject(); var cfgGal = new JArray(); var cfgBoca = new JArray();
    try {
      foreach (var it in L) {
        var j = JObject.Parse(File.ReadAllText(D + "dados/" + it.acao + ".json"));
        Um(cena, j, it, aplicar, cfgGal, cfgBoca);
      }
    } catch (System.Exception e) { sb.AppendLine("ERRO " + e); }
    finally { EditorSceneManager.ClosePreviewScene(cena); }
    cfg["galopes"] = cfgGal; cfg["bocaPipa"] = cfgBoca;
    File.WriteAllText(D + "unity_caes_" + ARG + ".json", cfg.ToString());
    if (aplicar) AssetDatabase.SaveAssets();
    File.WriteAllText(D + "unity_caes_" + ARG + ".txt", sb.ToString());
    return sb.ToString();
  }

  static Matrix4x4 TRS7(JArray a, int o) {
    float F(int k) => (float)a[o + k];
    return Matrix4x4.TRS(new Vector3(F(0), F(1), F(2)), new Quaternion(F(4), F(5), F(6), F(3)), Vector3.one);
  }
  static Matrix4x4 TRS7(float[] a, int o) => Matrix4x4.TRS(new Vector3(a[o], a[o + 1], a[o + 2]), new Quaternion(a[o + 4], a[o + 5], a[o + 6], a[o + 3]), Vector3.one);
  static Quaternion RotDe(Matrix4x4 m) { var z = ((Vector3)m.GetColumn(2)).normalized; var y = ((Vector3)m.GetColumn(1)).normalized; return Quaternion.LookRotation(z, y); }

  static void Um(UnityEngine.SceneManagement.Scene cena, JObject j, (string acao, string raca, string estado, string clipe) it, bool aplicar, JArray cfgGal, JArray cfgBoca) {
    sb.AppendLine($"=== {it.acao} → raça {it.raca}, estado {it.estado}");
    int N = (int)j["n"]; float fps = (float)j["fps"];
    var ossos = (JArray)j["ossos"]; int nb = ossos.Count;
    var nomes = ossos.Select(o => (string)o["nome"]).ToArray();
    var A0 = new Matrix4x4[nb]; for (int i = 0; i < nb; i++) A0[i] = TRS7((JArray)ossos[i]["rest"], 0);
    var Q = ((JArray)j["quadros"]).Select(q => q.ToObject<float[]>()).ToArray();   // N+1 quadros × nb·7
    var pf = Resources.Load<GameObject>("Animais/Caes/" + it.raca);
    var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, cena);
    go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
    var anim = go.GetComponentInChildren<Animator>(); var raiz = anim.transform;
    var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(s => s.sharedMesh.vertexCount).First();
    var ub = smr.bones; var bp = smr.sharedMesh.bindposes;
    var porNome = new Dictionary<string, Transform>(); foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) if (!porNome.ContainsKey(t.name)) porNome[t.name] = t;
    var U0 = new Dictionary<Transform, Matrix4x4>();
    for (int i = 0; i < ub.Length; i++) if (ub[i] != null) U0[ub[i]] = raiz.worldToLocalMatrix * smr.transform.localToWorldMatrix * bp[i].inverse;
    // correspondência por nome
    var par = new List<(int b, Transform u)>(); var faltaU = new List<string>();
    for (int i = 0; i < nb; i++) { if (porNome.TryGetValue(nomes[i], out var t) && U0.ContainsKey(t)) par.Add((i, t)); else faltaU.Add(nomes[i]); }
    var semB = U0.Keys.Where(t => !nomes.Contains(t.name)).Select(t => t.name).ToList();
    sb.AppendLine($"ossos Blender {nb}, Unity (pele) {U0.Count}, pareados {par.Count}; só no Blender: {faltaU.Count} [{string.Join(",", faltaU.Take(8))}]; só no Unity: {semB.Count} [{string.Join(",", semB.Take(8))}]");
    // mapa Blender (armadura) → Unity (raiz do Animator): permutação com sinais + escala + translação, pelo repouso
    var bpos = par.Select(p => (Vector3)A0[p.b].GetColumn(3)).ToArray(); var upos = par.Select(p => (Vector3)U0[p.u].GetColumn(3)).ToArray();
    Vector3 cb = Vector3.zero, cu = Vector3.zero; for (int i = 0; i < bpos.Length; i++) { cb += bpos[i]; cu += upos[i]; } cb /= bpos.Length; cu /= bpos.Length;
    int[][] perms = { new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } };
    Matrix4x4 M = Matrix4x4.identity; float melhor = float.MaxValue, sM = 1f; string desc = "";
    foreach (var pm in perms) for (int sg = 0; sg < 8; sg++) {
      var P = Matrix4x4.zero; P[3, 3] = 1;
      for (int k = 0; k < 3; k++) P[k, pm[k]] = ((sg >> k) & 1) == 0 ? 1 : -1;
      float num = 0, den = 0;
      for (int i = 0; i < bpos.Length; i++) { var a = P.MultiplyVector(bpos[i] - cb); num += Vector3.Dot(a, upos[i] - cu); den += a.sqrMagnitude; }
      float s = num / Mathf.Max(den, 1e-9f); if (s <= 0) continue;
      var t = cu - s * P.MultiplyVector(cb);
      float err = 0; for (int i = 0; i < bpos.Length; i++) err = Mathf.Max(err, (s * P.MultiplyVector(bpos[i]) + t - upos[i]).magnitude);
      if (err < melhor) { melhor = err; sM = s; M = Matrix4x4.Translate(t) * Matrix4x4.Scale(Vector3.one * s) * P; desc = $"perm {string.Join("", pm)} sinais {sg} escala {s:F5} transl {t.x:F4},{t.y:F4},{t.z:F4} det {P.determinant:F0}"; }
    }
    sb.AppendLine($"mapa: {desc}; pior erro do repouso {melhor * 1000:F2} mm");
    var Mi = M.inverse;
    // pose de cada osso pareado, por quadro (espaço da raiz)
    var idxU = par.ToDictionary(p => p.u, p => p.b);
    var transfs = par.Select(p => p.u).ToArray();
    var U = new Matrix4x4[N + 1][];
    for (int f = 0; f <= N; f++) {
      U[f] = new Matrix4x4[transfs.Length];
      for (int k = 0; k < transfs.Length; k++) { int b = par[k].b; U[f][k] = M * TRS7(Q[f], b * 7) * A0[b].inverse * Mi * U0[transfs[k]]; }
    }
    var kDe = new Dictionary<Transform, int>(); for (int k = 0; k < transfs.Length; k++) kDe[transfs[k]] = k;
    Matrix4x4 Mundo(int f, Transform t) => kDe.TryGetValue(t, out var k) ? U[f][k] : raiz.worldToLocalMatrix * t.localToWorldMatrix;   // estático: pose do prefab
    // clipe
    var clip = new AnimationClip { name = it.clipe, frameRate = fps };
    float dt = 1f / fps, escDif = 0f; int nCurvaP = 0, nCurvaR = 0;
    for (int k = 0; k < transfs.Length; k++) {
      var t = transfs[k]; var pai = t.parent;
      var pos = new Vector3[N + 1]; var rot = new Quaternion[N + 1];
      for (int f = 0; f <= N; f++) {
        var Lm = Mundo(f, pai).inverse * U[f][k];
        pos[f] = Lm.GetColumn(3); rot[f] = RotDe(Lm);
        if (f > 0 && Quaternion.Dot(rot[f], rot[f - 1]) < 0) rot[f] = new Quaternion(-rot[f].x, -rot[f].y, -rot[f].z, -rot[f].w);
        escDif = Mathf.Max(escDif, Mathf.Abs(((Vector3)Lm.GetColumn(0)).magnitude - t.localScale.x) / Mathf.Max(1e-6f, t.localScale.x));
      }
      string caminho = AnimationUtility.CalculateTransformPath(t, raiz);
      // curva constante igual ao repouso do prefab: fora do clipe (o osso fica onde está); constante diferente: 2 chaves
      bool pConst = pos.All(x => (x - pos[0]).magnitude < 1e-5f), rConst = rot.All(x => Quaternion.Angle(x, rot[0]) < 0.002f);
      bool pIgual = pConst && (pos[0] - t.localPosition).magnitude < 1e-5f, rIgual = rConst && Quaternion.Angle(rot[0], t.localRotation) < 0.002f;
      if (!pIgual) { Curvas(clip, caminho, "m_LocalPosition", N, dt, f => new[] { pos[f].x, pos[f].y, pos[f].z }, new[] { "x", "y", "z" }, pConst); nCurvaP++; }
      if (!rIgual) { Curvas(clip, caminho, "m_LocalRotation", N, dt, f => new[] { rot[f].x, rot[f].y, rot[f].z, rot[f].w }, new[] { "x", "y", "z", "w" }, rConst); nCurvaR++; }
    }
    var st = AnimationUtility.GetAnimationClipSettings(clip); st.loopTime = true; AnimationUtility.SetAnimationClipSettings(clip, st);
    clip.EnsureQuaternionContinuity();
    sb.AppendLine($"clipe {clip.name}: {N} q a {fps} q/s = {clip.length:F3} s, {transfs.Length} ossos pareados, {nCurvaR} com giro e {nCurvaP} com posição no clipe (o resto fica no repouso do prefab); escala local ≠ prefab no máx {escDif * 100:F3}%");

    // ---------------- medidas
    var frente = M.MultiplyVector(new Vector3(0, -1, 0)).normalized;   // o cão do Blender olha para −Y
    float V = 8f * sM;   // velocidade da almofada no apoio no clipe a 1x (espaço da raiz, escala 1)
    var pb = (JObject)j["patas_blender"];
    var bw = smr.sharedMesh.boneWeights; var nv = bw.Length;
    var dom = new string[nv]; for (int i = 0; i < nv; i++) { var w = bw[i]; int bi = w.weight0 >= w.weight1 && w.weight0 >= w.weight2 && w.weight0 >= w.weight3 ? w.boneIndex0 : w.weight1 >= w.weight2 && w.weight1 >= w.weight3 ? w.boneIndex1 : w.weight2 >= w.weight3 ? w.boneIndex2 : w.boneIndex3; dom[i] = ub[bi] != null ? ub[bi].name : ""; }
    var patas = new Dictionary<string, int[]>();
    foreach (var k in new[] { "FE", "FD", "TE", "TD" }) {
      string s_ = k[1] == 'E' ? "L" : "R";
      patas[k] = Enumerable.Range(0, nv).Where(i => dom[i].EndsWith("." + s_) && (k[0] == 'F' ? (dom[i].StartsWith("DEF-front_toe") || dom[i].StartsWith("DEF-f_") || dom[i] == "DEF-front_foot." + s_ + ".001")
                                                                                  : (dom[i].StartsWith("DEF-toe") || dom[i].StartsWith("DEF-r_") || dom[i] == "DEF-foot." + s_ + ".001"))).ToArray();
    }
    var malha = new Mesh(); var verts = new Vector3[N + 1][]; var norms = new Vector3[N + 1][];
    float errJunta = 0; string errJuntaOnde = "";
    for (int f = 0; f <= N; f++) {
      clip.SampleAnimation(anim.gameObject, f * dt);
      for (int k = 0; k < transfs.Length; k++) {
        var esperado = M.MultiplyPoint(new Vector3(Q[f][par[k].b * 7], Q[f][par[k].b * 7 + 1], Q[f][par[k].b * 7 + 2]));
        var real = raiz.InverseTransformPoint(transfs[k].position); float e = (real - esperado).magnitude;
        if (e > errJunta) { errJunta = e; errJuntaOnde = $"{transfs[k].name} q{f}"; }
      }
      smr.BakeMesh(malha, false);
      var mw = raiz.worldToLocalMatrix * Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
      var vs = malha.vertices; var ns = malha.normals;
      for (int i = 0; i < vs.Length; i++) { vs[i] = mw.MultiplyPoint3x4(vs[i]); ns[i] = mw.MultiplyVector(ns[i]).normalized; }
      verts[f] = vs; norms[f] = ns;
    }
    sb.AppendLine($"juntas Unity × Blender (todas as cabeças, todos os quadros): pior {errJunta * 1000:F3} mm ({errJuntaOnde})");
    // conferência da escala da malha: dedo do Unity × vértices dele
    float minTudo = float.MaxValue; for (int f = 0; f <= N; f++) foreach (var v in verts[f]) minTudo = Mathf.Min(minTudo, v.y);
    float piorApoio = 0, piorDesl = 0, vMed = 0; int nApoio = 0, nVel = 0; var lin = new StringBuilder();
    foreach (var k in patas.Keys) {
      var bl = (JArray)pb[k]; var ids = patas[k];
      bool Apoio(int f) => (float)bl[f][2] < 0.001f;
      float pk = 0; int f0 = 0;
      while (f0 < N) {
        if (!Apoio(f0)) { f0++; continue; }
        int f1 = f0; while (f1 + 1 <= N && Apoio(f1 + 1)) f1++;
        int fm = (f0 + f1) / 2; int iv = ids.OrderBy(i => verts[fm][i].y).First();
        for (int f = f0; f <= f1; f++) { float y = ids.Min(i => verts[f][i].y); piorApoio = Mathf.Max(piorApoio, Mathf.Abs(y)); nApoio++; }
        for (int f = f0; f <= f1; f++) {
          var esperado = verts[f0][iv] - frente * V * (f - f0) * dt; var d = verts[f][iv] - esperado; d.y = 0; pk = Mathf.Max(pk, d.magnitude);
          if (f > f0) { vMed += Vector3.Dot(verts[f - 1][iv] - verts[f][iv], frente) / dt; nVel++; }
        }
        lin.Append($"{k} q{f0}-{f1} "); f0 = f1 + 1;
      }
      piorDesl = Mathf.Max(piorDesl, pk);
    }
    vMed /= Mathf.Max(1, nVel);
    sb.AppendLine($"apoios: {lin}");
    sb.AppendLine($"almofada apoiada × chão (y=0 da raiz): pior {piorApoio * 1000:F2} mm em {nApoio} amostras; malha mais baixa no ciclo {minTudo * 1000:F2} mm");
    sb.AppendLine($"velocidade do clipe a 1x (raiz, escala 1): V = {V:F4} m/s (8 m/s do Blender × {sM:F5}); medida na almofada {vMed:F4} m/s");
    sb.AppendLine($"deslize no apoio com o corpo andando a V·speed (anim.speed = v/V): pior {piorDesl * 1000:F2} mm por apoio");
    // em velocidades do jogo (o deslize não depende de v quando speed = v/V; mostra o speed)
    foreach (float vj in new[] { 4.2f, 5.5f, 5.8f, 8f }) sb.Append($"v {vj} m/s → anim.speed {vj / V:F3}; "); sb.AppendLine();
    var g = new JObject { ["raca"] = it.raca, ["estado"] = it.estado, ["v"] = System.Math.Round(V, 5) };

    // ---------------- pipa na boca
    if (j["pipa"] != null) {
      var pj = (JObject)j["pipa"]; var PQ = ((JArray)pj["quadros"]).Select(q => q.ToObject<float[]>()).ToArray();
      float ymin = (float)pj["min"][1];
      var kite = PipaVerse.Pipa.ConstruirMalha(Color.white); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(kite, cena);
      var m = kite.transform; var caixa = CaixaArmacao(m);   // 12/11: só vela+varetas (a rabiola fica 0,46 m atrás)
      m.localScale = Vector3.one * (0.62f / Mathf.Max(1e-4f, caixa.size.y));   // altura da pipa aprovada no Blender (alturaPipaBoca)
      var ancU = new Vector3(caixa.center.x, caixa.min.y, caixa.center.z);
      sb.AppendLine($"pipa do jogo (ConstruirMalha): caixa {caixa.size.x:F3}×{caixa.size.y:F3}×{caixa.size.z:F3} m (Blender Pipa_modelo {(float)pj["max"][0] - (float)pj["min"][0]:F3}×{(float)pj["max"][2] - (float)pj["min"][2]:F3}×{(float)pj["max"][1] - (float)pj["min"][1]:F3})");
      var jaw = porNome["DEF-jaw"]; Vector3 kp0 = Vector3.zero; Quaternion kr0 = Quaternion.identity; float varP = 0, varR = 0; bool espelho = false;
      var kverts = new List<Vector3>(); var kparte = new List<string>(); foreach (var mf in kite.GetComponentsInChildren<MeshFilter>()) { var mm = m.worldToLocalMatrix * mf.transform.localToWorldMatrix; var vv = mf.sharedMesh.vertices.Select(v => mm.MultiplyPoint3x4(v)).ToArray(); kverts.AddRange(vv); foreach (var _ in vv) kparte.Add(mf.name + "/" + (mf.GetComponent<MeshRenderer>()?.sharedMaterial?.name ?? "")); }
      DBGP = kparte; DBGANC = ancU;
      // 12/11: a ponta mordida (6 cm) fica entre os dentes, dentro da boca, de propósito (no Blender: vareta × dente à parte) — fora da conta
      { var esc0 = m.lossyScale; var tot = kverts.Count; kverts = kverts.Where(v => Vector3.Scale(v - ancU, esc0).magnitude > 0.06f).ToList(); sb.AppendLine($"pontos da pipa medidos contra o cão: {kverts.Count} de {tot} (fora a ponta mordida, 6 cm)"); }
      float folga = float.MaxValue; int fFolga = 0; float pipaChao = float.MaxValue; var fotosPipa = new List<(Vector3 p, Quaternion r)>();
      for (int f = 0; f <= N; f++) {
        var Pb = TRS7(PQ[f], 0);
        var anc = M.MultiplyPoint(Pb.MultiplyPoint(new Vector3(0, ymin, 0)));
        var up = M.MultiplyVector(Pb.MultiplyVector(Vector3.forward)).normalized;    // Z do Blender (vareta) → y da pipa no Unity
        var tr = M.MultiplyVector(Pb.MultiplyVector(Vector3.up)).normalized;         // Y do Blender (costas) → z da pipa no Unity
        var lado = M.MultiplyVector(Pb.MultiplyVector(Vector3.right)).normalized;
        var r = raiz.rotation * Quaternion.LookRotation(tr, up);
        if (f == 0) espelho = Vector3.Dot(r * Vector3.right, raiz.rotation * lado) < 0;
        var ancW = raiz.TransformPoint(anc);
        clip.SampleAnimation(anim.gameObject, f * dt);
        var kp = jaw.InverseTransformPoint(ancW); var kr = Quaternion.Inverse(jaw.rotation) * r;
        if (f == 0) { kp0 = kp; kr0 = kr; } else { varP = Mathf.Max(varP, (kp - kp0).magnitude); varR = Mathf.Max(varR, Quaternion.Angle(kr, kr0)); }
        // a pipa como o jogo vai pôr (a partir do osso, com a constante do quadro 0)
        var rr = jaw.rotation * kr0; var pos = jaw.TransformPoint(kp0) - rr * Vector3.Scale(ancU, m.lossyScale);
        m.SetPositionAndRotation(pos, rr); fotosPipa.Add((pos, rr));
        var kw = kverts.Select(v => raiz.InverseTransformPoint(m.TransformPoint(v))).ToArray();
        float fo = Folga(kw, verts[f], norms[f]); if (fo < folga) { folga = fo; fFolga = f; PIOR = DBGQ; }
        pipaChao = Mathf.Min(pipaChao, kw.Min(v => v.y));
      }
      // 12/11/2026 (coordenador): a pipa do jogo (quadrada, 1,1 m → 0,62 m) presa pela ponta como a do Blender passava por cima da
      // cabeça (-85 mm). Procura o MENOR giro da pipa em volta da ponta mordida que deixa a vela fora do cão (≥ 5 mm) e do chão em todos os quadros.
      {
        var kvSub = kverts.Where((v, i2) => i2 % 5 == 0).ToArray();
        System.Func<Quaternion, int, (float fo, float ch)> testar = (E, passo) => {
          float fo2 = float.MaxValue, ch2 = float.MaxValue;
          for (int f2 = 0; f2 <= N; f2 += passo) {
            clip.SampleAnimation(anim.gameObject, f2 * dt);
            var rr2 = jaw.rotation * kr0 * E; var pos2 = jaw.TransformPoint(kp0) - rr2 * Vector3.Scale(ancU, m.lossyScale);
            m.SetPositionAndRotation(pos2, rr2);
            var kw2 = (passo == 1 ? kverts.ToArray() : kvSub).Select(v => raiz.InverseTransformPoint(m.TransformPoint(v))).ToArray();
            fo2 = Mathf.Min(fo2, Folga(kw2, verts[f2], norms[f2])); ch2 = Mathf.Min(ch2, kw2.Min(v => v.y));
          }
          return (fo2, ch2); };
        var cands = new List<(float ang, Quaternion q, string nome)>();
        foreach (int ax in new[] { 0, -15, 15, -30, 30, -45, 45, -60, 60, -75, 75, -90, 90 })
          foreach (int ay in new[] { 0, -30, 30, -60, 60, -90, 90 })
            foreach (int az in new[] { 0, -20, 20, -40, 40 }) {
              var q = Quaternion.Euler(ax, ay, az); cands.Add((Quaternion.Angle(Quaternion.identity, q), q, $"x{ax} y{ay} z{az}"));
            }
        bool achou = false;
        foreach (var cnd in cands.OrderBy(c => c.ang)) {
          var (fo2, ch2) = testar(cnd.q, 8);
          if (fo2 < 0.008f || ch2 < 0.03f) continue;
          var (foT, chT) = testar(cnd.q, 1);
          if (foT < 0.005f || chT < 0.02f) continue;
          sb.AppendLine($"GIRO DA PIPA NA BOCA escolhido: {cnd.nome} ({cnd.ang:F0}°) → folga pipa × cão {foT * 1000:F1} mm, pipa × chão {chT * 1000:F1} mm (todos os quadros)");
          kr0 = kr0 * cnd.q; folga = foT; pipaChao = chT; PIOR = "(depois do giro)"; achou = true; break;
        }
        if (!achou) sb.AppendLine("GIRO DA PIPA NA BOCA: nenhum giro testado deixa a vela fora do cão — FALHA");
      }
      sb.AppendLine($"pipa presa no osso DEF-jaw do Unity: variação da constante no ciclo {varP * 1000:F3} mm / {varR:F3}° (rígida = 0); espelhada {espelho}");
      sb.AppendLine($"pipa × cão (malha da pipa do jogo × malha do cão, distância com sinal pela normal): menor folga {folga * 1000:F2} mm (q{fFolga}); pipa × chão: mais baixa {pipaChao * 1000:F1} mm; pior: {PIOR}");
      // pose da mandíbula segurando a vareta (quadro 0: boca K_BASE, sem latido) — o jogo segura a boca assim fora deste clipe
      clip.SampleAnimation(anim.gameObject, 0f);
      var boca = new JArray();
      foreach (var n in MAND) if (porNome.TryGetValue(n, out var t)) boca.Add(new JObject { ["osso"] = n, ["pos"] = V3(t.localPosition), ["rot"] = Q4(t.localRotation) });
      cfgBoca.Add(new JObject { ["raca"] = it.raca, ["estado"] = it.estado, ["v"] = System.Math.Round(V, 5), ["pos"] = V3(kp0), ["rot"] = Q4(kr0), ["boca"] = boca });
      // a vareta mordida com a boca segurada nos OUTROS estados do kit (parado, trote, andar, rabo): a mesma pipa, a mesma boca
      var ctl0 = anim.runtimeAnimatorController as AnimatorController;
      foreach (var est in new[] { "Parado", "Trote", "Andar", "Correr", "Rabo" }) {
        var s0 = ctl0.layers[0].stateMachine.states.Select(x => x.state).FirstOrDefault(x => x.name == est); var c0 = s0 != null ? s0.motion as AnimationClip : null; if (c0 == null) continue;
        float pior = float.MaxValue, chao = float.MaxValue;
        for (int a = 0; a < 12; a++) {
          c0.SampleAnimation(anim.gameObject, c0.length * a / 12f);
          foreach (var o in boca) { var t = porNome[(string)o["osso"]]; t.localPosition = new Vector3((float)o["pos"][0], (float)o["pos"][1], (float)o["pos"][2]); t.localRotation = new Quaternion((float)o["rot"][0], (float)o["rot"][1], (float)o["rot"][2], (float)o["rot"][3]); }
          var rr = jaw.rotation * kr0; var pos = jaw.TransformPoint(kp0) - rr * Vector3.Scale(ancU, m.lossyScale); m.SetPositionAndRotation(pos, rr);
          smr.BakeMesh(malha, false);
          var mw = raiz.worldToLocalMatrix * Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
          var vs = malha.vertices.Select(v => mw.MultiplyPoint3x4(v)).ToArray(); var ns = malha.normals.Select(v => mw.MultiplyVector(v).normalized).ToArray();
          var kw = kverts.Select(v => raiz.InverseTransformPoint(m.TransformPoint(v))).ToArray();
          pior = Mathf.Min(pior, Folga(kw, vs, ns)); chao = Mathf.Min(chao, kw.Min(v => v.y));
        }
        sb.AppendLine($"  estado {est} do kit com a pipa na boca segurada: menor folga pipa × cão {pior * 1000:F2} mm; pipa mais baixa {chao * 1000:F1} mm");
      }
      Fotos(cena, go, anim, clip, N, dt, it.clipe, m.gameObject, fotosPipa);
      Object.DestroyImmediate(kite);
    } else {
      cfgGal.Add(g);
      Fotos(cena, go, anim, clip, N, dt, it.clipe, null, null);
    }

    if (aplicar) {
      var cam = PASTA + it.clipe + ".anim";
      var antigo = AssetDatabase.LoadAssetAtPath<AnimationClip>(cam);
      if (antigo != null) { EditorUtility.CopySerialized(clip, antigo); clip = antigo; EditorUtility.SetDirty(antigo); } else AssetDatabase.CreateAsset(clip, cam);
      var ctl = anim.runtimeAnimatorController as AnimatorController; var sm = ctl.layers[0].stateMachine;
      var ref0 = sm.states.Select(x => x.state).FirstOrDefault(x => x.name == "Correr");
      var est = sm.states.Select(x => x.state).FirstOrDefault(x => x.name == it.estado) ?? sm.AddState(it.estado, new Vector3(520, 40 + 60 * sm.states.Length, 0));
      est.motion = clip; if (ref0 != null) est.writeDefaultValues = ref0.writeDefaultValues;
      EditorUtility.SetDirty(ctl);
      sb.AppendLine($"GRAVADO {cam}; estado {it.estado} em {AssetDatabase.GetAssetPath(ctl)} (estados: {string.Join(",", sm.states.Select(x => x.state.name))})");
    } else Object.DestroyImmediate(clip);
    Object.DestroyImmediate(malha); Object.DestroyImmediate(go);
  }

  static JArray V3(Vector3 v) => new JArray(System.Math.Round(v.x, 6), System.Math.Round(v.y, 6), System.Math.Round(v.z, 6));
  static JArray Q4(Quaternion q) => new JArray(System.Math.Round(q.x, 7), System.Math.Round(q.y, 7), System.Math.Round(q.z, 7), System.Math.Round(q.w, 7));

  static void Curvas(AnimationClip clip, string caminho, string prop, int N, float dt, System.Func<int, float[]> val, string[] eixos, bool constante) {
    var vals = new float[N + 1][]; for (int f = 0; f <= N; f++) vals[f] = val(f);
    for (int c = 0; c < eixos.Length; c++) {
      if (constante) { AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(caminho, typeof(Transform), prop + "." + eixos[c]), new AnimationCurve(new Keyframe(0, vals[0][c], 0, 0), new Keyframe(N * dt, vals[0][c], 0, 0))); continue; }
      var ks = new Keyframe[N + 1];
      for (int f = 0; f <= N; f++) {
        float a = f == 0 ? vals[N - 1][c] + (vals[0][c] - vals[N][c]) : vals[f - 1][c];
        float b = f == N ? vals[1][c] + (vals[N][c] - vals[0][c]) : vals[f + 1][c];
        float s = (b - a) / (2 * dt); ks[f] = new Keyframe(f * dt, vals[f][c], s, s);
      }
      AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(caminho, typeof(Transform), prop + "." + eixos[c]), new AnimationCurve(ks));
    }
  }

  /// <summary>Menor distância com sinal (m) dos pontos da pipa à malha do cão: vértice mais próximo + normal (negativo = dentro).</summary>
  static List<string> DBGP; static Vector3 DBGANC; static string DBGQ = "", PIOR = "";
  static float Folga(Vector3[] kw, Vector3[] vs, Vector3[] ns) {
    var bb = new Bounds(kw[0], Vector3.zero); foreach (var p in kw) bb.Encapsulate(p); bb.Expand(0.1f);
    const float C = 0.02f; var grade = new Dictionary<Vector3Int, List<int>>();
    for (int i = 0; i < vs.Length; i++) { if (!bb.Contains(vs[i])) continue; var c = Vector3Int.FloorToInt(vs[i] / C); if (!grade.TryGetValue(c, out var l)) grade[c] = l = new List<int>(); l.Add(i); }
    float menor = 0.05f;
    foreach (var p in kw) {
      var c = Vector3Int.FloorToInt(p / C); float d2 = float.MaxValue; int bi = -1;
      for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) for (int z = -2; z <= 2; z++)
        if (grade.TryGetValue(c + new Vector3Int(x, y, z), out var l)) foreach (var i in l) { float e = (vs[i] - p).sqrMagnitude; if (e < d2) { d2 = e; bi = i; } }
      if (bi < 0) continue;
      float d = Mathf.Sqrt(d2); float sgn = Vector3.Dot(p - vs[bi], ns[bi]) >= 0 ? 1 : -1;
      if (sgn * d < menor) { menor = sgn * d; int k = System.Array.IndexOf(kw, p); DBGQ = $"parte {(DBGP != null && k >= 0 && k < DBGP.Count ? DBGP[k] : "?")} ponto local da pipa idx {k}"; }
    }
    return menor;
  }

  static Bounds CaixaArmacao(Transform m) {
    bool tem = false; var b = new Bounds(); var inv = m.worldToLocalMatrix;
    foreach (var mf in m.GetComponentsInChildren<MeshFilter>()) {
      if (mf.sharedMesh == null) continue; var n = mf.name.ToLowerInvariant(); if (!(n.StartsWith("vela") || n.StartsWith("vareta"))) continue;
      var mb = mf.sharedMesh.bounds; var mat = inv * mf.transform.localToWorldMatrix;
      for (int i = 0; i < 8; i++) { var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)); var p = mat.MultiplyPoint3x4(c); if (!tem) { b = new Bounds(p, Vector3.zero); tem = true; } else b.Encapsulate(p); }
    }
    return tem ? b : CaixaLocal(m);
  }
  static Bounds CaixaLocal(Transform m) {
    bool tem = false; var b = new Bounds(); var inv = m.worldToLocalMatrix;
    foreach (var mf in m.GetComponentsInChildren<MeshFilter>()) {
      if (mf.sharedMesh == null) continue; var mb = mf.sharedMesh.bounds; var mat = inv * mf.transform.localToWorldMatrix;
      for (int i = 0; i < 8; i++) { var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)); var p = mat.MultiplyPoint3x4(c); if (!tem) { b = new Bounds(p, Vector3.zero); tem = true; } else b.Encapsulate(p); }
    }
    return b;
  }

  static void Fotos(UnityEngine.SceneManagement.Scene cena, GameObject go, Animator anim, AnimationClip clip, int N, float dt, string nome, GameObject pipa, List<(Vector3 p, Quaternion r)> pp) {
    var luz = new GameObject("luz"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(luz, cena); var l = luz.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.4f; luz.transform.rotation = Quaternion.Euler(40, 140, 0);
    var chao = GameObject.CreatePrimitive(PrimitiveType.Quad); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(chao, cena); chao.transform.rotation = Quaternion.Euler(90, 0, 0); chao.transform.localScale = Vector3.one * 6;
    var mc = new Material(Shader.Find("Universal Render Pipeline/Lit")); mc.color = new Color(0.45f, 0.45f, 0.42f); chao.GetComponent<Renderer>().sharedMaterial = mc;
    var camGo = new GameObject("cam"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camGo, cena);
    var cam = camGo.AddComponent<Camera>(); cam.scene = cena; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.62f, 0.7f, 0.78f); cam.fieldOfView = 24; cam.nearClipPlane = 0.02f;
    int W = 640, H = 420, n = 6; var rt = new RenderTexture(W, H, 24); cam.targetTexture = rt;
    var vistas = pipa != null ? new[] { (90f, 6f, 1.0f), (30f, 18f, 0.75f) } : new[] { (90f, 4f, 1.0f) };
    foreach (var (az, el, zoom) in vistas) {
      var folha = new Texture2D(W * 3, H * 2, TextureFormat.RGB24, false);
      for (int a = 0; a < n; a++) {
        int f = a * N / n; clip.SampleAnimation(anim.gameObject, f * dt);
        if (pipa != null) pipa.transform.SetPositionAndRotation(pp[f].p, pp[f].r);
        var rs = go.GetComponentsInChildren<Renderer>(); var b0 = rs[0].bounds; foreach (var x in rs) b0.Encapsulate(x.bounds);
        var c = b0.center; float h = Mathf.Max(b0.size.y, b0.size.z) * 1.25f;
        if (pipa != null && zoom < 1f) { var kb = pipa.GetComponentsInChildren<Renderer>()[0].bounds; foreach (var x in pipa.GetComponentsInChildren<Renderer>()) kb.Encapsulate(x.bounds); c = kb.center; h = kb.size.magnitude * 1.1f; }
        var dir = Quaternion.Euler(-el, az, 0) * Vector3.forward;
        cam.transform.position = c - dir * (h / (2 * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)) * 1.6f); cam.transform.LookAt(c);
        cam.Render(); RenderTexture.active = rt; var tx = new Texture2D(W, H, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, W, H), 0, 0); tx.Apply();
        folha.SetPixels(W * (a % 3), H * (1 - a / 3), W, H, tx.GetPixels()); Object.DestroyImmediate(tx); RenderTexture.active = null;
      }
      File.WriteAllBytes(D + $"fotos/{nome}_{ARG}_az{az:0}.png", folha.EncodeToPNG()); Object.DestroyImmediate(folha);
    }
    cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(camGo); Object.DestroyImmediate(luz); Object.DestroyImmediate(chao); Object.DestroyImmediate(mc);
  }
}
