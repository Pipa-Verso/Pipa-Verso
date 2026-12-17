// 25/11/2026 (P04 SOLA, medidor do pé de APOIO): "v6e_todas 10 60" = "<tag> <seg> [raio_m]". Por <seg> s, a cada 2 quadros, para cada humano (Personagem com
// Animator humanoide que não é o jogador, até <raio> m do jogador, clipe que não é sentad*/escada*): POR PÉ (E e D), a malha do calçado
// (vértices de osso dominante Foot/Toe daquele lado, assada na pose final do quadro) contra o chão REAL embaixo de CADA vértice da faixa de
// baixo (30 mm, até 12 vértices espalhados): folga = menor (vértice − chão sob ele). Um pé com metade fora do meio-fio não "flutua": vale o
// vértice que encosta. O raio parte logo acima do tornozelo (nunca de cima de balcão/mesa) e ignora qualquer Personagem.
// Junto: velocidade horizontal do pé (osso, quadro a quadro), do corpo, parte mais baixa (calcanhar = osso Foot, ponta = osso Toe), inclinação
// do pé, a conta do jogo pelos OSSOS (pé − solaPe, dedo − solaDedo), correcaoMalha, ajuste. NÃO julga: grava medidas/sola_apoio_<tag>_quadros.csv;
// o juízo (apoio = pé de menor folga no quadro com v < 0,15 m/s; parado = os dois pés) é do tools/pedidos_2026-11-23/p04_npcs/julga_sola_apoio.py.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization; using System.Reflection;
public static class Script { const string ARG = "v6e_todas 10 60";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  static readonly CultureInfo CI = CultureInfo.InvariantCulture; const BindingFlags B = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
  class Alvo { public PipaVerse.Personagem p; public PipaVerse.Avatares.PesNoChaoNpc pes; public Animator an; public Transform[] pe = new Transform[2], dedo = new Transform[2];
    public List<SkinnedMeshRenderer> rs = new List<SkinnedMeshRenderer>(); public List<int[]>[] idx = { new List<int[]>(), new List<int[]>() }; public List<bool[]>[] ponta = { new List<bool[]>(), new List<bool[]>() };
    public List<Vector3[]> mv = new List<Vector3[]>(); public List<BoneWeight[]> mbw = new List<BoneWeight[]>(); public List<Matrix4x4[]> mbp = new List<Matrix4x4[]>(); public List<Transform[]> mbs = new List<Transform[]>();
    public System.Array[] ptsRef = new System.Array[2]; public PontoC[][] pc = new PontoC[2][]; public Transform[][] pOs = new Transform[2][];
    public PipaVerse.FutebolPES.TocadorPES toc; public bool tocVisto;
    public Vector3[] peAnt = new Vector3[2]; public Vector3 corpoAnt; public bool temAnt; public float[] vPe = new float[2]; public float vCorpo; }
  // 25/11 23:20 (diagnóstico pontos × malha): cópia dos pontos da sola do jogo (PesNoChaoNpc.pontosSola, lidos por reflexão)
  class PontoC { public int[] i = new int[4]; public Vector3[] p = new Vector3[4]; public float[] w = new float[4]; }
  static PontoC[] Pontos(Alvo a, int k) {
    var arrs = (V(a.pes, "solaPerto") is bool perto && perto ? V(a.pes, "pontosPerto") : null) as System.Array ?? V(a.pes, "pontosSola") as System.Array; /* 26/11: perto da camera o jogo usa a faixa inteira */ if (arrs == null) return null; var arr = arrs.GetValue(k) as System.Array; if (arr == null) { a.ptsRef[k] = null; a.pc[k] = null; return null; }
    if (ReferenceEquals(arr, a.ptsRef[k]) && a.pc[k] != null) return a.pc[k];
    var oss = V(a.pes, "ossosSola") as Transform[][]; if (oss == null || oss[k] == null) return null; a.pOs[k] = oss[k];
    var r = new PontoC[arr.Length];
    for (int j = 0; j < arr.Length; j++) { var e = arr.GetValue(j); var te = e.GetType(); var q = new PontoC();
      for (int n = 0; n < 4; n++) { q.i[n] = (int)te.GetField("i" + n).GetValue(e); q.p[n] = (Vector3)te.GetField("p" + n).GetValue(e); q.w[n] = (float)te.GetField("w" + n).GetValue(e); }
      r[j] = q; }
    a.ptsRef[k] = arr; a.pc[k] = r; return r; }
  /// <summary>A conta da pele (4 ossos) de UM vértice da malha original, na pose de agora.</summary>
  static Vector3 Lbs(Vector3 v, BoneWeight w, Transform[] bs, Matrix4x4[] bp, out float soma) {
    Vector3 s = Vector3.zero; soma = 0f;
    if (w.weight0 > 0f && w.boneIndex0 < bs.Length && bs[w.boneIndex0] != null) { s += w.weight0 * bs[w.boneIndex0].localToWorldMatrix.MultiplyPoint3x4(bp[w.boneIndex0].MultiplyPoint3x4(v)); soma += w.weight0; }
    if (w.weight1 > 0f && w.boneIndex1 < bs.Length && bs[w.boneIndex1] != null) { s += w.weight1 * bs[w.boneIndex1].localToWorldMatrix.MultiplyPoint3x4(bp[w.boneIndex1].MultiplyPoint3x4(v)); soma += w.weight1; }
    if (w.weight2 > 0f && w.boneIndex2 < bs.Length && bs[w.boneIndex2] != null) { s += w.weight2 * bs[w.boneIndex2].localToWorldMatrix.MultiplyPoint3x4(bp[w.boneIndex2].MultiplyPoint3x4(v)); soma += w.weight2; }
    if (w.weight3 > 0f && w.boneIndex3 < bs.Length && bs[w.boneIndex3] != null) { s += w.weight3 * bs[w.boneIndex3].localToWorldMatrix.MultiplyPoint3x4(bp[w.boneIndex3].MultiplyPoint3x4(v)); soma += w.weight3; }
    return soma > 1e-5f ? s / soma : new Vector3(float.NaN, float.NaN, float.NaN); }
  /// <summary>26/11: o clipe do PES que o TocadorPES do NPC toca NESTE quadro (pasta/nome) ou "-" (não joga).</summary>
  static string ClipePes(Alvo a) {
    if (!a.tocVisto) { a.tocVisto = true; a.toc = a.p.GetComponentInParent<PipaVerse.FutebolPES.TocadorPES>() ?? a.p.GetComponentInChildren<PipaVerse.FutebolPES.TocadorPES>(true); }
    if (a.toc == null || !a.toc.isActiveAndEnabled || !a.toc.TocandoPES || a.toc.Atual == null) return "-";
    return ((a.toc.Atual.pasta ?? "") + "/" + (a.toc.Atual.nome ?? "")).Replace(';', ',');
  }
  /// <summary>26/11: por que o medidor nao le os pes deste Personagem.</summary>
  static string Motivo(Alvo a) {
    if (a.an == null) return "sem Animator"; if (a.an.avatar == null || !a.an.isHuman) return "nao e humanoide: " + a.an.name;
    if (a.pe[0] == null || a.pe[1] == null) return "sem osso do pe";
    int n = 0, lidas = 0, comPe = 0; foreach (var r in a.an.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { n++; var m = r.sharedMesh; if (m == null) continue; if (m.isReadable) lidas++;
      if (r.bones != null && r.bones.Any(b => b != null && (b.name.Contains("Foot") || b.name.Contains("Toe")))) comPe++; }
    return "malhas " + n + ", legiveis " + lidas + ", presas a Foot/Toe " + comPe + ", ligadas agora " + a.an.GetComponentsInChildren<SkinnedMeshRenderer>(false).Count(r => r.enabled);
  }
  static List<Alvo> alvos; static System.Text.StringBuilder sb; static double t0, dur; static string tag, id; static int quadro, linhas; static Mesh bake;
  static object V(object o, string n) { if (o == null) return null; var t = o.GetType(); var f = t.GetField(n, B); if (f != null) return f.GetValue(o); var pr = t.GetProperty(n, B); return pr != null ? pr.GetValue(o) : null; }
  static string F(object v) { return v is float x ? x.ToString("0.0000", CI) : "-"; }
  static int Lado(string n) { if (n.Contains("Left")) return 0; if (n.Contains("Right")) return 1; return -1; }
  static bool Montar(Alvo a) {
    var p = a.p; var mor = p.GetComponentInParent<PipaVerse.Morador>();
    a.pes = (mor != null ? mor.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>() : null) ?? p.GetComponentInParent<PipaVerse.Avatares.PesNoChaoNpc>() ?? p.GetComponentInChildren<PipaVerse.Avatares.PesNoChaoNpc>(true);
    a.an = (V(a.pes, "anim") as Animator) ?? p.Animator; if (a.an == null || a.an.avatar == null || !a.an.isHuman) return false;
    a.pe[0] = a.an.GetBoneTransform(HumanBodyBones.LeftFoot); a.pe[1] = a.an.GetBoneTransform(HumanBodyBones.RightFoot);
    a.dedo[0] = a.an.GetBoneTransform(HumanBodyBones.LeftToes); a.dedo[1] = a.an.GetBoneTransform(HumanBodyBones.RightToes); if (a.pe[0] == null || a.pe[1] == null) return false;
    a.rs.Clear(); a.mv.Clear(); a.mbw.Clear(); a.mbp.Clear(); a.mbs.Clear(); for (int k = 0; k < 2; k++) { a.idx[k].Clear(); a.ponta[k].Clear(); }
    foreach (var r in a.an.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
      var m = r.sharedMesh; if (!r.enabled || m == null || !m.isReadable) continue; BoneWeight[] bw = null; try { bw = m.boneWeights; } catch { } var bs = r.bones; if (bw == null || bs == null || bw.Length != m.vertexCount) continue;
      var lado = new int[bs.Length]; var ehPonta = new bool[bs.Length]; bool algum = false;
      for (int i = 0; i < bs.Length; i++) { lado[i] = -1; if (bs[i] == null) continue; var n = bs[i].name; if (!(n.Contains("Foot") || n.Contains("Toe"))) continue; lado[i] = Lado(n); ehPonta[i] = n.Contains("Toe"); algum |= lado[i] >= 0; }
      if (!algum) continue; var l = new[] { new List<int>(), new List<int>() }; var pt = new[] { new List<bool>(), new List<bool>() };
      for (int i = 0; i < bw.Length; i++) { int b = bw[i].boneIndex0; if (b >= lado.Length || lado[b] < 0) continue; l[lado[b]].Add(i); pt[lado[b]].Add(ehPonta[b]); }
      if (l[0].Count + l[1].Count == 0) continue; a.rs.Add(r); a.mv.Add(m.vertices); a.mbw.Add(bw); a.mbp.Add(m.bindposes); a.mbs.Add(bs); for (int k = 0; k < 2; k++) { a.idx[k].Add(l[k].ToArray()); a.ponta[k].Add(pt[k].ToArray()); }
    }
    a.temAnt = false; return a.rs.Count > 0;
  }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(' '); tag = a[0]; dur = a.Length > 1 ? double.Parse(a[1], CI) : 30; float raio = a.Length > 2 ? float.Parse(a[2], CI) : 60f;
    var j = PipaVerse.Jogador.Atual; if (j == null) return "sem jogador"; Vector3 pj = j.transform.position;
    alvos = new List<Alvo>(); int semMalha = 0; string semNomes = "";
    foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => x != null && x.enabled && x.gameObject.activeInHierarchy && x.name != "Jogador" && x.GetComponentInParent<PipaVerse.Jogador>() == null && (x.transform.position - pj).sqrMagnitude < raio * raio).OrderBy(x => (x.transform.position - pj).sqrMagnitude).Take(80)) {
      var al = new Alvo { p = p }; if (Montar(al)) alvos.Add(al); else { semMalha++; if (semNomes.Length < 700) semNomes += p.name + " (" + Motivo(al) + "); "; } }
    sb = new System.Text.StringBuilder("t;quadro;nome;clipe;pe;folga;v_pe;v_corpo;parte;incl_pe;chao;y_chao;chao_var;osso_pe_y;osso_dedo_y;sola_pe;sola_dedo;corr_malha;ajuste;sola_calc;tem_pes;vis;dist;raiz_y;pontos_n;pontos_menos_malha_mm;ponto_mais_perto_mm;pele_menos_malha_mm;pele_dist_mm;malha;blend_n;blend_max;peso0;soma4;skin;malhas_pe;escala_malha;escala_avatar;chao_sob_osso_pe;chao_sob_osso_dedo;chao_sob_vertice;clipe_pes;raiz_x;raiz_z;folga_apos_ajuste;folga_apos_limitador;folga_final\n");
    linhas = 0; t0 = EditorApplication.timeSinceStartup; id = System.Guid.NewGuid().ToString(); SessionState.SetString("p04_sola_apoio", id);
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return $"sola_apoio {tag}: {alvos.Count} humanos a até {raio:F0} m de ({pj.x:F1}, {pj.y:F1}, {pj.z:F1}) por {dur:F0} s; sem malha de pé legível: {semMalha}" + (semMalha > 0 ? " -> " + semNomes : "");
  }
  static readonly RaycastHit[] hits = new RaycastHit[16];
  static bool Chao(Vector3 v, float deY, out float y, out string nome) {
    y = float.NegativeInfinity; nome = "-";
    int n = Physics.RaycastNonAlloc(new Vector3(v.x, deY, v.z), Vector3.down, hits, 3f, PipaVerse.ChaoMundo.Mascara, QueryTriggerInteraction.Ignore);
    for (int i = 0; i < n; i++) { var h = hits[i]; if (h.collider.GetComponentInParent<PipaVerse.Personagem>() != null) continue; if (h.point.y > y) { y = h.point.y; nome = h.collider.name; } }
    return !float.IsNegativeInfinity(y);
  }
  static readonly List<Vector3>[] wsK = { new List<Vector3>(), new List<Vector3>() }; static readonly List<bool>[] wpK = { new List<bool>(), new List<bool>() }; static readonly List<int>[] wrK = { new List<int>(), new List<int>() }, wiK = { new List<int>(), new List<int>() };
  static void Tick() {
    if (SessionState.GetString("p04_sola_apoio", "") != id || !EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
    if (Time.frameCount == quadro) return; quadro = Time.frameCount; float t = (float)(EditorApplication.timeSinceStartup - t0); if (bake == null) bake = new Mesh();
    float dt = Mathf.Max(Time.deltaTime, 1e-4f); var cam = Camera.main; bool medir = quadro % 2 == 0;
    foreach (var a in alvos) {
      if (a.p == null) continue;
      if (a.an == null || a.pe[0] == null || a.rs.Any(x => x == null) || (a.pes != null && (V(a.pes, "anim") as Animator) != null && (V(a.pes, "anim") as Animator) != a.an)) { if (!Montar(a)) continue; }
      var pc = a.p.transform.position;
      if (a.temAnt) { a.vCorpo = new Vector2(pc.x - a.corpoAnt.x, pc.z - a.corpoAnt.z).magnitude / dt; for (int k = 0; k < 2; k++) { var q = a.pe[k].position; a.vPe[k] = new Vector2(q.x - a.peAnt[k].x, q.z - a.peAnt[k].z).magnitude / dt; } }
      bool tinha = a.temAnt; a.corpoAnt = pc; a.peAnt[0] = a.pe[0].position; a.peAnt[1] = a.pe[1].position; a.temAnt = true;
      if (!medir || !tinha) continue;
      var clipe = a.p.Animacao ?? "-"; if (clipe.StartsWith("sentad") || clipe.StartsWith("escada") || clipe.StartsWith("levantar")) continue;
      if (!a.an.gameObject.activeInHierarchy) continue;
      wsK[0].Clear(); wsK[1].Clear(); wpK[0].Clear(); wpK[1].Clear(); wrK[0].Clear(); wrK[1].Clear(); wiK[0].Clear(); wiK[1].Clear(); bool vis = false;
      for (int ri = 0; ri < a.rs.Count; ri++) { var r = a.rs[ri]; if (!r.enabled || !r.gameObject.activeInHierarchy) continue; vis |= r.isVisible;
        r.BakeMesh(bake, true); var mt = r.transform.localToWorldMatrix; var vs = bake.vertices;   // 26/11: BakeMesh(true) e no espaco do renderer; com TRS sem escala o medidor errava 7-18 mm em avatar com escala != 1 (conf: pele_menos_malha)
        for (int k2 = 0; k2 < 2; k2++) { var ix = a.idx[k2][ri]; var pt = a.ponta[k2][ri];
          for (int i = 0; i < ix.Length; i++) { if (ix[i] >= vs.Length) continue; wsK[k2].Add(mt.MultiplyPoint3x4(vs[ix[i]])); wpK[k2].Add(pt[i]); wrK[k2].Add(ri); wiK[k2].Add(ix[i]); } } }
      for (int k = 0; k < 2; k++) {
        var ws = wsK[k]; var wp = wpK[k];
        if (ws.Count == 0) continue;
        float minY = float.PositiveInfinity; for (int i = 0; i < ws.Count; i++) if (ws[i].y < minY) minY = ws[i].y;
        // faixa de baixo (30 mm): até 12 vértices espalhados + sempre o mais baixo
        int naFaixa = 0; for (int i = 0; i < ws.Count; i++) if (ws[i].y <= minY + 0.03f) naFaixa++;
        int passo = Mathf.Max(1, naFaixa / 12), c = 0; float deY = Mathf.Max(a.pe[k].position.y + 0.02f, minY + 0.05f);
        float folga = float.PositiveInfinity, yCh = float.NaN, chMin = float.PositiveInfinity, chMax = float.NegativeInfinity; string nomeCh = "-"; bool parte = false;
        for (int i = 0; i < ws.Count; i++) { if (ws[i].y > minY + 0.03f) continue; bool oMaisBaixo = ws[i].y <= minY + 1e-6f; if (!oMaisBaixo && (c++ % passo) != 0) continue;
          if (!Chao(ws[i], deY, out var y, out var nm)) continue; if (y < chMin) chMin = y; if (y > chMax) chMax = y;
          float f = ws[i].y - y; if (f < folga) { folga = f; yCh = y; nomeCh = nm; parte = wp[i]; } }
        if (float.IsInfinity(folga)) continue;
        // ---- diagnóstico: o vértice mais baixo da malha assada × (a) a conta da pele desse MESMO vértice, (b) os pontos da sola do jogo
        int iMin = 0; for (int i = 1; i < ws.Count; i++) if (ws[i].y < ws[iMin].y) iMin = i;
        int rM = wrK[k][iMin], vM = wiK[k][iMin]; var rr = a.rs[rM]; float soma4 = 0f; var lbs = new Vector3(float.NaN, float.NaN, float.NaN); float peso0 = float.NaN;
        if (vM < a.mv[rM].Length && vM < a.mbw[rM].Length) { lbs = Lbs(a.mv[rM][vM], a.mbw[rM][vM], a.mbs[rM], a.mbp[rM], out soma4); peso0 = a.mbw[rM][vM].weight0; }
        int nBlend = rr.sharedMesh != null ? rr.sharedMesh.blendShapeCount : 0; float blendMax = 0f; for (int b2 = 0; b2 < nBlend && b2 < 300; b2++) blendMax = Mathf.Max(blendMax, Mathf.Abs(rr.GetBlendShapeWeight(b2)));
        int nP = 0; float pMinY = float.PositiveInfinity, pPerto = float.PositiveInfinity; var pcs = a.pes != null ? Pontos(a, k) : null;
        if (pcs != null && a.pOs[k] != null) { nP = pcs.Length; var os = a.pOs[k];
          for (int j = 0; j < pcs.Length; j++) { Vector3 w3 = Vector3.zero; bool okP = true;
            for (int n = 0; n < 4; n++) { if (pcs[j].w[n] <= 0f) continue; if (pcs[j].i[n] >= os.Length || os[pcs[j].i[n]] == null) { okP = false; break; } w3 += pcs[j].w[n] * os[pcs[j].i[n]].localToWorldMatrix.MultiplyPoint3x4(pcs[j].p[n]); }
            if (!okP) continue; if (w3.y < pMinY) pMinY = w3.y; float dd = (w3 - ws[iMin]).magnitude; if (dd < pPerto) pPerto = dd; } }
        string diag = nP + ";" + (float.IsInfinity(pMinY) ? "-" : ((pMinY - ws[iMin].y) * 1000f).ToString("0.0", CI)) + ";" + (float.IsInfinity(pPerto) ? "-" : (pPerto * 1000f).ToString("0.0", CI)) + ";"
          + (float.IsNaN(lbs.y) ? "-" : ((lbs.y - ws[iMin].y) * 1000f).ToString("0.0", CI)) + ";" + (float.IsNaN(lbs.y) ? "-" : ((lbs - ws[iMin]).magnitude * 1000f).ToString("0.0", CI)) + ";"
          + (rr.name + "/" + (rr.sharedMesh != null ? rr.sharedMesh.name : "-")).Replace(';', ',') + ";" + nBlend + ";" + blendMax.ToString("0.0", CI) + ";" + (float.IsNaN(peso0) ? "-" : peso0.ToString("0.00", CI)) + ";" + soma4.ToString("0.00", CI) + ";" + rr.quality + "/" + QualitySettings.skinWeights + ";" + a.rs.Count + ";" + rr.transform.lossyScale.y.ToString("0.0000", CI) + ";" + a.an.transform.lossyScale.y.ToString("0.0000", CI)
          + ";" + (Chao(a.pe[k].position, deY, out var yOssoPe, out var nOssoPe) ? yOssoPe.ToString("0.0000", CI) : "-") + ";" + (a.dedo[k] != null && Chao(a.dedo[k].position, deY, out var yOssoDedo, out var nOssoDedo) ? yOssoDedo.ToString("0.0000", CI) : "-") + ";" + (yCh).ToString("0.0000", CI) + ";" + ClipePes(a) + ";" + pc.x.ToString("0.00", CI) + ";" + pc.z.ToString("0.00", CI) + ";" + F(V(a.pes, "FolgaAposAjuste")) + ";" + F(V(a.pes, "FolgaAposLimitador")) + ";" + F(V(a.pes, "FolgaFinal"));
        float incl = a.dedo[k] != null ? Mathf.Asin(Mathf.Clamp((a.dedo[k].position - a.pe[k].position).normalized.y, -1f, 1f)) * Mathf.Rad2Deg : float.NaN;
        sb.Append(t.ToString("0.000", CI)).Append(';').Append(quadro).Append(';').Append(a.p.name.Replace(';', ',')).Append(';').Append(clipe).Append(';').Append(k == 0 ? 'E' : 'D').Append(';')
          .Append(folga.ToString("0.0000", CI)).Append(';').Append(a.vPe[k].ToString("0.000", CI)).Append(';').Append(a.vCorpo.ToString("0.000", CI)).Append(';').Append(parte ? "ponta" : "calc").Append(';')
          .Append(float.IsNaN(incl) ? "-" : incl.ToString("0.0", CI)).Append(';').Append(nomeCh.Replace(';', ',')).Append(';').Append(yCh.ToString("0.000", CI)).Append(';').Append((chMax - chMin).ToString("0.000", CI)).Append(';')
          .Append(a.pe[k].position.y.ToString("0.0000", CI)).Append(';').Append(a.dedo[k] != null ? a.dedo[k].position.y.ToString("0.0000", CI) : "-").Append(';')
          .Append(F(V(a.pes, "solaPe"))).Append(';').Append(F(V(a.pes, "solaDedo"))).Append(';').Append(F(V(a.pes, "correcaoMalha"))).Append(';').Append(F(V(a.pes, "ajuste"))).Append(';').Append(F(V(a.pes, "SolaCalcado"))).Append(';')
          .Append(a.pes != null && a.pes.isActiveAndEnabled ? '1' : '0').Append(';').Append(vis ? '1' : '0').Append(';').Append(cam != null ? (cam.transform.position - pc).magnitude.ToString("0.0", CI) : "-").Append(';').Append(pc.y.ToString("0.000", CI)).Append(';').Append(diag).Append('\n');
        linhas++;
      }
    }
    if ((EditorApplication.timeSinceStartup - t0) < dur) return;
    EditorApplication.update -= Tick; System.IO.File.WriteAllText(PASTA + "sola_apoio_" + tag + "_quadros.csv", sb.ToString());
    Debug.Log($"[p04_sola_apoio] {tag}: {linhas} linhas gravadas");
  }
}
