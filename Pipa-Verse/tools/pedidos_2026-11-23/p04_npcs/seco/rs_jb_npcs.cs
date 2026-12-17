// 25/11/2026 (JOGADOR-BIO / NPCs): biomecânica AO VIVO dos NPCs humanos que andam, antes × agora no mesmo Play pela chave LimitePernasNpc.LigadoNpc.
// Grava por quadro, na pose final (depois de todos os LateUpdate), os ossos que a classe Biomecanica usa (mesmo formato do jb_medir.cs), só nos
// quadros em que o clipe do Personagem começa com "andar". A conta é do tools/pedidos_2026-11-23/p04_npcs/jbn_resumo.py (classe original).
// x = "<tag> <seg> <0|1> [cru]"  — 0/1 = LimitePernasNpc.LigadoNpc; NPCs: Personagem com Animator humanoide até 70 m do jogador (máx. 14).
//   coluna pose_clipe = "rota=<Morador.rotaPropria>;andarGenies=<AndarGenies ligado>".
//   "cru": no fim, amostra o clipe "andar" CRU (Resources/AnimacoesJogadorGenies/andar, 30/s) no esqueleto do 1º NPC com rota própria que andou
//          (fase "npc:CLIPE CRU andar em <nome>") — responde se o defeito é do clipe ou do ajuste dos pés. O Animator retoma a pose no quadro seguinte.
// Saída: medidas/jbn_<tag>.csv e .fim.
using UnityEngine; using UnityEngine.Playables; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization; using System.Reflection; using System.Text;
public static class Script { const string ARG = "x";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  static readonly CultureInfo CI = CultureInfo.InvariantCulture;
  static readonly (string nome, HumanBodyBones hb)[] OS = {
    ("Hips", HumanBodyBones.Hips), ("Spine2", HumanBodyBones.UpperChest), ("Neck", HumanBodyBones.Neck), ("Head", HumanBodyBones.Head),
    ("RightUpLeg", HumanBodyBones.RightUpperLeg), ("RightLeg", HumanBodyBones.RightLowerLeg), ("RightFoot", HumanBodyBones.RightFoot), ("RightToeBase", HumanBodyBones.RightToes),
    ("LeftUpLeg", HumanBodyBones.LeftUpperLeg), ("LeftLeg", HumanBodyBones.LeftLowerLeg), ("LeftFoot", HumanBodyBones.LeftFoot), ("LeftToeBase", HumanBodyBones.LeftToes),
    ("RightArm", HumanBodyBones.RightUpperArm), ("RightForeArm", HumanBodyBones.RightLowerArm), ("RightHand", HumanBodyBones.RightHand), ("RightHandMiddle1", HumanBodyBones.RightMiddleProximal),
    ("LeftArm", HumanBodyBones.LeftUpperArm), ("LeftForeArm", HumanBodyBones.LeftLowerArm), ("LeftHand", HumanBodyBones.LeftHand), ("LeftHandMiddle1", HumanBodyBones.LeftMiddleProximal) };
  class Npc { public string nome, extra; public PipaVerse.Personagem p; public Animator an; public Transform raiz; public Transform[] T; public int n; public bool rota, rest; public Vector3 pos; public bool temPos; public Renderer[] rends; public PipaVerse.EmpinarComoJogador emp; public Vector3[] ult; public bool temUlt; public float ultTempo; public List<(SkinnedMeshRenderer r, int[] esq, int[] dir)> sola; public Apoio[] ap = { new Apoio(), new Apoio() }; }
  static readonly List<Npc> npcs = new List<Npc>(); static StringBuilder sb; static float tBusca; static readonly HashSet<int> vistos = new HashSet<int>();
  static string tag, id, erro = ""; static double t0, dur; static int ultimo; static bool cru; static PipaVerse.Jogador jog; static string jogModo; static float tJog; static bool tsMudou;
  static string olhaNome; static Transform olhaT; static object rig; static FieldInfo fYaw; static float olhaOff, tOlha; static int atras; static float altSeg; static int faseAlt = -1; static float segue; static Vector3 segPos, segVel; static bool segTem; static float jogV = 1f;
  static readonly List<List<float>> dtsFase = new List<List<float>>();
  static int ChaveAgora() { return altSeg > 0f ? (faseAlt % 2 == 1 ? 1 : 0) : -1; }
  static void Olhar() {
    if (olhaNome == null || rig == null || fYaw == null) return;
    if (olhaT == null && Time.unscaledTime > tOlha) { tOlha = Time.unscaledTime + 1f; float melhor = float.MaxValue;
      foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) { if (p == null || p == jog.personagem || !p.name.Contains(olhaNome)) continue; float d = (p.transform.position - jog.transform.position).sqrMagnitude; if (d < melhor) { melhor = d; olhaT = p.transform; } } }
    if (olhaT == null) return;
    if (segue > 0f) {   // 26/11: o jogador (e a câmera dele) acompanha o alvo DE LADO, a "segue" metros, na mesma velocidade — a corrida não sai do quadro
      var pa = olhaT.position; float dts = Time.deltaTime; if (segTem && dts > 1e-5f) { var vv = (pa - segPos) / dts; vv.y = 0f; if (vv.magnitude < 15f) segVel = Vector3.Lerp(segVel, vv, 0.2f); } segPos = pa; segTem = true;
      var des = Vector3.zero;
      if (segVel.magnitude > 0.3f) { var fr = segVel.normalized; var perp = Vector3.Cross(Vector3.up, fr); var dj = jog.transform.position - pa; dj.y = 0f; if (Vector3.Dot(perp, dj) < 0f) perp = -perp;
        var erro = pa + perp * segue - jog.transform.position; erro.y = 0f; des = segVel + erro * 1.5f; }
      PipaVerse.Jogo.DirTeste = des.magnitude > 0.3f ? des.normalized : Vector3.zero; PipaVerse.Jogo.CorrerTeste = des.magnitude > 3.4f; }
    var dir = olhaT.position - jog.transform.position; dir.y = 0f; if (dir.sqrMagnitude < 0.01f) return;
    fYaw.SetValue(rig, Mathf.Atan2(dir.x, dir.z) + olhaOff);   // yaw do jogo: 0 = +Z (Tri)
    var cam = Camera.main; if (cam == null) return; var v = cam.WorldToViewportPoint(olhaT.position + Vector3.up);
    // se o alvo ficar ATRÁS da câmera por 15 quadros seguidos, a convenção do yaw é a oposta: soma 180°
    if (v.z < 0f) { if (++atras >= 15) { olhaOff += Mathf.PI; atras = 0; } } else atras = 0; }
  static string FpsFases() { if (altSeg <= 0f || dtsFase.Count == 0) return "";
    var off = new List<float>(); var lig = new List<float>();
    for (int i = 0; i < dtsFase.Count; i++) { if (dtsFase[i].Count < 5) continue; (i % 2 == 1 ? lig : off).Add(dtsFase[i].Count / dtsFase[i].Sum()); }
    string M(List<float> x) { if (x.Count == 0) return "nan"; var o = x.OrderBy(y => y).ToList(); return o[o.Count / 2].ToString("F1", CI); }
    return $"; LOD alternado a cada {altSeg:F0} s: fps desligada [{string.Join(" ", off.Select(x => x.ToString("F1", CI)))}] mediana {M(off)} | ligada [{string.Join(" ", lig.Select(x => x.ToString("F1", CI)))}] mediana {M(lig)}"; }
  static string N(float v) => v.ToString("0.#####", CI);
  // 26/11 (LOD): chave e contadores do LodPersonagens por reflexão (o script compila também contra o jogo sem o patch)
  static System.Type tLod; static System.Type Lod() { if (tLod == null) tLod = typeof(PipaVerse.Personagem).Assembly.GetTypes().FirstOrDefault(t => t.Name == "LodPersonagens"); return tLod; }
  static string LodCampo(string campo) { var f = Lod() != null ? Lod().GetField(campo, BindingFlags.Public | BindingFlags.Static) : null; return f != null ? f.GetValue(null).ToString() : "sem o patch"; }
  static void LodChave(bool v) { var f = Lod() != null ? Lod().GetField("AndandoSemprePose", BindingFlags.Public | BindingFlags.Static) : null; if (f != null) f.SetValue(null, v); }
  static readonly List<float> dts = new List<float>(); static long aval0;
  static string Fps() { if (dts.Count < 10) return "fps sem medida"; var o = dts.OrderBy(x => x).ToList(); float soma = dts.Sum(); return $"fps médio {dts.Count / soma:F1}, quadro mediano {o[o.Count / 2] * 1000f:F1} ms, 1 % pior {o[(int)(o.Count * 0.99f)] * 1000f:F1} ms ({dts.Count} quadros)"; }
  static string AvalJanela() { return long.TryParse(LodCampo("AvaliacoesManuais"), out var a1) ? (a1 - aval0) + " (" + ((a1 - aval0) / (float)Mathf.Max(1, dts.Count)).ToString("F1", CI) + " por quadro)" : "sem o patch"; }
  static string Cont(string campo) { var f = typeof(PipaVerse.Avatares.LimitePernasNpc).GetField(campo, BindingFlags.Public | BindingFlags.Static); return f != null ? f.GetValue(null).ToString() : "?"; }
  static readonly FieldInfo fReal = typeof(PipaVerse.Personagem).GetField("nomeReal", BindingFlags.NonPublic | BindingFlags.Instance);
  static readonly FieldInfo fGraph = typeof(PipaVerse.Personagem).GetField("graph", BindingFlags.NonPublic | BindingFlags.Instance), fAtual = typeof(PipaVerse.Personagem).GetField("atual", BindingFlags.NonPublic | BindingFlags.Instance), fTem = typeof(PipaVerse.Personagem).GetField("temAtual", BindingFlags.NonPublic | BindingFlags.Instance);
  static string Estado(Npc n) {   // "tempo;pernas;tela;ritmo;tocando" (colunas pose_peso;pose_peso_pernas;tem_andar_novo;vel;no_chao)
    float tempo = -1f, ritmo = -1f; int toca = -1; try { tempo = n.p.Tempo; var g = (UnityEngine.Playables.PlayableGraph)fGraph.GetValue(n.p); toca = g.IsValid() ? (g.IsPlaying() ? 1 : 0) : -1;
      if ((bool)fTem.GetValue(n.p)) ritmo = (float)((UnityEngine.Animations.AnimationClipPlayable)fAtual.GetValue(n.p)).GetSpeed(); } catch { }
    bool tela = false; if (n.rends != null) foreach (var r in n.rends) if (r != null && r.isVisible) { tela = true; break; }
    return N(tempo) + ";" + (n.emp != null ? N(n.emp.PosePesoPernas) : "-1") + ";" + (tela ? "1" : "0") + ";" + N(ritmo) + ";" + toca; }
  static void Ossos(Npc n, bool repouso) {
    if (repouso) { var sk = new Dictionary<string, SkeletonBone>(); foreach (var b in n.an.avatar.humanDescription.skeleton) sk[b.name] = b;
      for (int k = 0; k < OS.Length; k++) { if (n.T[k] == null) { sb.Append("nan;nan;nan;nan;nan;nan;nan;"); continue; } var c = new List<Transform>(); for (var x = n.T[k]; x != null && x != n.raiz; x = x.parent) c.Add(x);
        var m = Matrix4x4.identity; for (int i = c.Count - 1; i >= 0; i--) { var x = c[i]; m = sk.TryGetValue(x.name, out var s2) ? m * Matrix4x4.TRS(s2.position, s2.rotation, s2.scale) : m * Matrix4x4.TRS(x.localPosition, x.localRotation, x.localScale); }
        Vector3 p0 = m.GetColumn(3); var q0 = m.rotation; sb.Append(N(p0.x)).Append(';').Append(N(p0.y)).Append(';').Append(N(p0.z)).Append(';').Append(N(q0.x)).Append(';').Append(N(q0.y)).Append(';').Append(N(q0.z)).Append(';').Append(N(q0.w)).Append(';'); }
      sb.Append("0;0;0;0;0;0;0;0;0;0;0;0;0;nan;nan;nan;nan;nan;nan;nan;nan\n"); return; }
    var ri = Quaternion.Inverse(n.raiz.rotation);
    for (int k = 0; k < OS.Length; k++) { if (n.T[k] == null) { sb.Append("nan;nan;nan;nan;nan;nan;nan;"); continue; } var p = n.raiz.InverseTransformPoint(n.T[k].position); var q = ri * n.T[k].rotation;
      sb.Append(N(p.x)).Append(';').Append(N(p.y)).Append(';').Append(N(p.z)).Append(';').Append(N(q.x)).Append(';').Append(N(q.y)).Append(';').Append(N(q.z)).Append(';').Append(N(q.w)).Append(';'); }
    var rp = n.raiz.position; sb.Append(N(rp.x)).Append(';').Append(N(rp.y)).Append(';').Append(N(rp.z)).Append(';').Append(N(n.T[6].position.y)).Append(';').Append(N(n.T[7].position.y)).Append(';').Append(N(n.T[10].position.y)).Append(';').Append(N(n.T[11].position.y)).Append(';').Append(N(n.T[6].position.x)).Append(';').Append(N(n.T[6].position.z)).Append(';').Append(N(n.T[10].position.x)).Append(';').Append(N(n.T[10].position.z)).Append(Extra(n)).Append('\n');
  }
  // ---- 26/11 (coordenador): pose nova neste quadro? e a SOLA na malha (ponto mais baixo do calçado de cada pé, no mundo) para o deslize pela sola
  //  tempo_novo = o tempo do clipe do Personagem mudou desde o quadro anterior (o grafo foi avaliado: no LOD manual só a cada 2–4 quadros);
  //  ossos_novos = quadril, pés ou mão mudaram no referencial da raiz (vale também para quem é animado por fora do Personagem, ex.: futebol);
  //  sola: malha assada (BakeMesh) dos renderers com vértices presos a ossos Foot/Toe; no máximo 6 NPCs por quadro e só a até 45 m do jogador.
  static Mesh bake; static readonly List<Vector3> vb = new List<Vector3>(); static int solasNoQuadro, quadroSola;
  static void PrepararSola(Npc n) {
    n.sola = new List<(SkinnedMeshRenderer r, int[] esq, int[] dir)>();
    foreach (var r in n.an.GetComponentsInChildren<SkinnedMeshRenderer>(false)) { if (r == null || !r.enabled || r.sharedMesh == null) continue;
      BoneWeight[] bw = null; try { bw = r.sharedMesh.boneWeights; } catch { } var bs = r.bones; if (bw == null || bs == null || bw.Length == 0) continue;
      var e = new List<int>(); var d = new List<int>();
      for (int i = 0; i < bw.Length; i++) { int b = bw[i].boneIndex0; if (b < 0 || b >= bs.Length || bs[b] == null) continue; var nm = bs[b].name; if (!(nm.Contains("Foot") || nm.Contains("Toe"))) continue; if (nm.Contains("Left")) e.Add(i); else if (nm.Contains("Right")) d.Add(i); }
      if (e.Count + d.Count > 0) n.sola.Add((r, e.ToArray(), d.ToArray())); }
  }
  static string P3(Vector3 v) => float.IsInfinity(v.y) || float.IsNaN(v.y) ? ";nan;nan;nan" : ";" + N(v.x) + ";" + N(v.y) + ";" + N(v.z);
  // ---- 26/11 01:20 (coordenador): DESLIZE POR PONTO FIXO DA SOLA. O ponto mais baixo do calçado rola do calcanhar à ponta, então não serve para
  //  deslize. Aqui: no quadro em que o pé TOCA o chão (vértice mais baixo a ≤ 10 mm do chão, vindo de mais de 10 mm), guarda o ÍNDICE desse vértice e
  //  segue o MESMO vértice enquanto ele ficar a ≤ 15 mm do chão; ao sair grava uma linha por apoio em medidas/jbn_<tag>_apoios.csv:
  //  npc;clipe_real;vel_corpo;duracao_s;desloc_mm;deslize_m_s;quadros;folga_inicial_mm. Chão = raio para baixo a partir de 40 cm acima do vértice
  //  (colisor que não é do NPC nem do jogador, normal para cima).
  class Apoio { public bool ativo; public int smr, vert, quadros; public Vector3 p0, ult, corpo0; public float t0, tUlt, folga0, folgaAnt = 1f; public readonly List<Vector4> am = new List<Vector4>(); public readonly List<float> fo = new List<float>(); public readonly List<Vector3> co = new List<Vector3>(); public int id, nQ, nTn, nTela, chave; }
  static readonly RaycastHit[] hits = new RaycastHit[8]; static StringBuilder sbA; static int nApoios;
  static float Chao(Npc n, Vector3 w) {
    int k = Physics.RaycastNonAlloc(w + Vector3.up * 0.4f, Vector3.down, hits, 1.2f, PipaVerse.ChaoMundo.Mascara, QueryTriggerInteraction.Ignore)   /* 26/11: só camadas de chão (era ~0: lia tampo de objeto/móvel como chão) */; float y = float.NaN, perto = float.MaxValue;
    for (int i = 0; i < k; i++) { var c = hits[i].collider; if (c == null || hits[i].normal.y < 0.3f) continue; var t = c.transform;
      if (t.IsChildOf(n.p.transform) || t.IsChildOf(n.raiz) || (jog != null && t.IsChildOf(jog.transform))) continue;
      if (hits[i].distance < perto) { perto = hits[i].distance; y = hits[i].point.y; } }
    return y; }
  static void Fechar(Npc n, int lado, bool vale) {
    var ap = n.ap[lado]; if (!ap.ativo) return; ap.ativo = false; float dur = ap.tUlt - ap.t0;
    // 26/11 04:55: correndo a 5 m/s (ritmo 2,2) o mesmo vértice fica a ≤ 15 mm do chão só ~0,02–0,04 s DE JOGO: com o mínimo de 0,04 s do andar, 64 toques
    // viravam 3 apoios. Com "plc" e clipe real "correr": apoio de 0,015 s ou mais e platô de 0,012 s ou mais (continua ≤ 8 mm, |vy| < 0,05 m/s, 3 amostras).
    string real0 = "-"; try { real0 = fReal.GetValue(n.p) as string ?? "-"; } catch { } bool corr = platoCorrer && real0 == "correr"; platoMin = corr ? 0.008f : 0.03f; platoAm = corr ? 2 : 3;   // 26/11 05:10: correr = 2 amostras ou mais (com cf=120 são 8,3 ms de jogo por quadro)
    if (!vale || dur < (corr ? 0.015f : 0.04f) || ap.quadros < 2 || ap.chave == -2) return;
    var d = ap.ult - ap.p0; d.y = 0f; var c = n.p.transform.position - ap.corpo0; c.y = 0f; string real = "-"; try { real = fReal.GetValue(n.p) as string ?? "-"; } catch { }
    sbA.Append(n.nome).Append(';').Append(real).Append(';').Append(N(c.magnitude / Mathf.Max(0.02f, Time.time - ap.t0))).Append(';').Append(N(dur)).Append(';').Append(N(d.magnitude * 1000f)).Append(';').Append(N(d.magnitude / dur)).Append(';').Append(ap.quadros).Append(';').Append(N(ap.folga0 * 1000f)).Append(lado == 0 ? ";E" : ";D").Append(';').Append(Central(ap, dur)).Append(';').Append(Plato(ap)).Append(';').Append(N(Ritmo(n))).Append(';').Append(ap.id).Append(';').Append(100 * ap.nTn / Mathf.Max(1, ap.nQ)).Append(';').Append(100 * ap.nTela / Mathf.Max(1, ap.nQ)).Append(';').Append(ap.chave).Append('\n'); nApoios++;
    for (int i = 0; i < ap.am.Count; i++) sbS.Append(ap.id).Append(';').Append(n.nome).Append(';').Append(real).Append(lado == 0 ? ";E;" : ";D;").Append(N(ap.am[i].w)).Append(';').Append(N(ap.am[i].x)).Append(';').Append(N(ap.am[i].y)).Append(';').Append(N(ap.am[i].z)).Append(';').Append(N(ap.fo[i] * 1000f)).Append('\n'); }
  // 26/11 02:15 (coordenador): o critério certo é o PLATÔ — o maior trecho seguido do apoio em que o vértice está a ≤ 8 mm do chão e com velocidade
  // vertical |vy| < 0,05 m/s (3 amostras ou mais). Deslize do platô = deslocamento horizontal do vértice ÷ duração do platô. Grava também quanto o
  // vértice foi levado PARA A FRENTE (no sentido do corpo; negativo = para trás) e quanto o corpo andou no platô: pé ÷ corpo diz se o clipe está lento
  // (+) ou rápido (−) para a velocidade do corpo. Devolve "plato_s;desloc_plato_mm;deslize_plato_m_s;amostras_plato;frente_plato_mm;corpo_plato_mm".
  static StringBuilder sbS; static int apoioId; static float platoMin = 0.03f; static bool platoCorrer, soCorrer, cfMudou; static int platoAm = 3;
  static string Plato(Apoio ap) {
    int bi = -1, bj = -1, i0 = -1;
    for (int i = 0; i < ap.am.Count; i++) {
      bool ok = ap.fo[i] <= 0.008f && (i == 0 || Mathf.Abs((ap.am[i].y - ap.am[i - 1].y) / Mathf.Max(1e-4f, ap.am[i].w - ap.am[i - 1].w)) < 0.05f);
      if (ok) { if (i0 < 0) i0 = i; if (bi < 0 || i - i0 > bj - bi) { bi = i0; bj = i; } } else i0 = -1; }
    if (bi < 0 || bj - bi < platoAm - 1) return "nan;nan;nan;0;nan;nan";
    float dt = ap.am[bj].w - ap.am[bi].w; if (dt < platoMin) return "nan;nan;nan;0;nan;nan";
    Vector3 d = (Vector3)ap.am[bj] - (Vector3)ap.am[bi]; d.y = 0f; Vector3 c = ap.co[bj] - ap.co[bi]; c.y = 0f;
    float frente = c.magnitude > 1e-4f ? Vector3.Dot(d, c.normalized) : 0f;
    return N(dt) + ";" + N(d.magnitude * 1000f) + ";" + N(d.magnitude / dt) + ";" + (bj - bi + 1) + ";" + N(frente * 1000f) + ";" + N(c.magnitude * 1000f); }
  static float Ritmo(Npc n) { try { if ((bool)fTem.GetValue(n.p)) return (float)((UnityEngine.Animations.AnimationClipPlayable)fAtual.GetValue(n.p)).GetSpeed(); } catch { } return -1f; }
  // 26/11 02:00 (coordenador): o começo do apoio pega a CHEGADA do pé e o fim pega o rolamento/despregue; o deslize que vale é o do TRECHO CENTRAL
  // (entre 20 % e 80 % da duração), só para apoios de 0,10 s ou mais com 4 amostras ou mais. Devolve "deslize_central_m_s;desloc_central_mm".
  static string Central(Apoio ap, float dur) {
    if (dur < 0.10f || ap.am.Count < 4) return "nan;nan";
    float ta = ap.t0 + 0.2f * dur, tb = ap.t0 + 0.8f * dur; Vector3 pa = Em(ap, ta), pb = Em(ap, tb); var d = pb - pa; d.y = 0f;
    return N(d.magnitude / (0.6f * dur)) + ";" + N(d.magnitude * 1000f); }
  static Vector3 Em(Apoio ap, float t) { var a = ap.am;
    for (int i = 1; i < a.Count; i++) if (a[i].w >= t) { float k = Mathf.InverseLerp(a[i - 1].w, a[i].w, t); return Vector3.Lerp(a[i - 1], a[i], k); }
    return a[a.Count - 1]; }
  static string Extra(Npc n) {
    float tp = -1f; try { tp = n.p.Tempo; } catch { }
    bool tn = !n.temUlt || Mathf.Abs(tp - n.ultTempo) > 1e-6f; n.ultTempo = tp;
    var q = new[] { n.raiz.InverseTransformPoint(n.T[0].position), n.raiz.InverseTransformPoint(n.T[6].position), n.raiz.InverseTransformPoint(n.T[10].position), n.raiz.InverseTransformPoint(n.T[14].position) };
    bool on = !n.temUlt; if (n.temUlt) for (int i = 0; i < 4; i++) if ((q[i] - n.ult[i]).sqrMagnitude > 1e-10f) on = true;
    n.ult = q; n.temUlt = true;
    bool tela = false; if (n.rends != null) foreach (var rr in n.rends) if (rr != null && rr.isVisible) { tela = true; break; }
    string s = ";" + (tn ? 1 : 0) + ";" + (on ? 1 : 0);
    if (Time.frameCount != quadroSola) { quadroSola = Time.frameCount; solasNoQuadro = 0; }
    if (soCorrer && n.nome != "JOGADOR") { string rr = "-"; try { rr = fReal.GetValue(n.p) as string ?? "-"; } catch { } if (rr != "correr") { Fechar(n, 0, false); Fechar(n, 1, false); return s + ";nan;nan;nan;nan;nan;nan;nan;nan"; } }   // 26/11: "socorre" = a sola só de quem corre (o limite de 10 solas por quadro não deixa corredor de fora)
    if (solasNoQuadro >= 10 || (n.p.transform.position - jog.transform.position).sqrMagnitude > 60f * 60f) { Fechar(n, 0, false); Fechar(n, 1, false); return s + ";nan;nan;nan;nan;nan;nan;nan;nan"; }
    solasNoQuadro++;
    try {
      if (n.sola == null) PrepararSola(n);
      if (bake == null) bake = new Mesh();
      var baixo = new[] { new Vector3(0f, float.PositiveInfinity, 0f), new Vector3(0f, float.PositiveInfinity, 0f) }; var bSmr = new[] { -1, -1 }; var bVert = new[] { -1, -1 };
      var seg = new Vector3[2]; var tem = new bool[2];
      for (int si = 0; si < n.sola.Count; si++) { var t = n.sola[si]; if (t.r == null || !t.r.enabled) continue; t.r.BakeMesh(bake, true); bake.GetVertices(vb); var m = t.r.transform.localToWorldMatrix;   /* 26/11: como o jogo (PesNoChaoNpc.cs:416); com TRS sem escala o vértice ficava a (1/escala) da origem do renderer: pé÷corpo lido com −(1/escala − 1) de erro */
        for (int lado = 0; lado < 2; lado++) { var idx = lado == 0 ? t.esq : t.dir;
          foreach (int i in idx) if (i < vb.Count) { var w = m.MultiplyPoint3x4(vb[i]); if (w.y < baixo[lado].y) { baixo[lado] = w; bSmr[lado] = si; bVert[lado] = i; } }
          var ap = n.ap[lado]; if (ap.ativo && ap.smr == si && ap.vert < vb.Count) { seg[lado] = m.MultiplyPoint3x4(vb[ap.vert]); tem[lado] = true; } } }
      var folgas = new float[2];
      for (int lado = 0; lado < 2; lado++) { var ap = n.ap[lado]; folgas[lado] = float.NaN; if (bSmr[lado] < 0) { Fechar(n, lado, false); continue; }
        float folga = baixo[lado].y - Chao(n, baixo[lado]); folgas[lado] = folga;
        if (ap.ativo) {
          if (!tem[lado] || Time.time - ap.tUlt > 0.12f) Fechar(n, lado, false);
          else { float f = seg[lado].y - Chao(n, seg[lado]); if (!float.IsNaN(f) && f <= 0.015f) { ap.ult = seg[lado]; ap.tUlt = Time.time; ap.quadros++; ap.am.Add(new Vector4(seg[lado].x, seg[lado].y, seg[lado].z, Time.time)); ap.fo.Add(f); ap.co.Add(n.p.transform.position); ap.nQ++; if (tn) ap.nTn++; if (tela) ap.nTela++; if (ap.chave != ChaveAgora()) ap.chave = -2; } else Fechar(n, lado, true); } }
        if (!ap.ativo && !float.IsNaN(folga) && folga <= 0.010f && ap.folgaAnt > 0.010f) { ap.ativo = true; ap.smr = bSmr[lado]; ap.vert = bVert[lado]; ap.p0 = ap.ult = baixo[lado]; ap.t0 = ap.tUlt = Time.time; ap.corpo0 = n.p.transform.position; ap.folga0 = folga; ap.quadros = 1; ap.am.Clear(); ap.fo.Clear(); ap.co.Clear(); ap.id = ++apoioId; ap.am.Add(new Vector4(baixo[lado].x, baixo[lado].y, baixo[lado].z, Time.time)); ap.fo.Add(folga); ap.co.Add(n.p.transform.position); ap.nQ = 1; ap.nTn = tn ? 1 : 0; ap.nTela = tela ? 1 : 0; ap.chave = ChaveAgora(); }
        ap.folgaAnt = float.IsNaN(folga) ? 1f : folga; }
      return s + P3(baixo[0]) + P3(baixo[1]) + ";" + (float.IsNaN(folgas[0]) ? "nan" : N(folgas[0] * 1000f)) + ";" + (float.IsNaN(folgas[1]) ? "nan" : N(folgas[1] * 1000f));
    } catch (System.Exception x) { erro = "sola: " + x.Message; return s + ";nan;nan;nan;nan;nan;nan;nan;nan"; }
  }
  static void Buscar() {
    foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
      if (p == null || (p == jog.personagem && jogModo == null) || vistos.Contains(p.GetInstanceID()) || npcs.Count >= 200) continue;
      if ((p.transform.position - jog.transform.position).sqrMagnitude > 70f * 70f) continue;
      var mor = p.GetComponentInParent<PipaVerse.Morador>(); var pes = mor != null ? mor.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>() : p.GetComponentInParent<PipaVerse.Avatares.PesNoChaoNpc>();
      var f = pes != null ? pes.GetType().GetField("anim", BindingFlags.NonPublic | BindingFlags.Instance) : null; var a = (f != null ? f.GetValue(pes) as Animator : null) ?? p.Animator;
      if (a == null || a.avatar == null || !a.avatar.isHuman) continue;
      var n = new Npc { nome = p == jog.personagem ? "JOGADOR" : p.name.Replace(';', ','), p = p, an = a, raiz = a.transform, T = new Transform[OS.Length], rota = mor != null && mor.rotaPropria }; bool ok = true;
      for (int k = 0; k < OS.Length; k++) n.T[k] = a.GetBoneTransform(OS[k].hb); if (n.T[1] == null) n.T[1] = a.GetBoneTransform(HumanBodyBones.Chest);
      for (int k = 0; k < OS.Length; k++) if (k != 15 && k != 19 && n.T[k] == null) ok = false; if (!ok) continue;
      var ag = p.GetComponent("AndarGenies") as Behaviour; var lp = pes != null ? pes.GetComponent<PipaVerse.Avatares.LimitePernasNpc>() : null;
      n.extra = $"rota={(mor != null ? mor.rotaPropria.ToString() : "sem Morador")},andarGenies={(ag != null ? ag.enabled.ToString() : "não tem")},limite={(lp != null ? (lp.an == a).ToString() : "não tem")}";
      n.rends = a.GetComponentsInChildren<Renderer>(false); n.emp = p.GetComponentInParent<PipaVerse.EmpinarComoJogador>();
      npcs.Add(n); vistos.Add(p.GetInstanceID()); }
  }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(' '); tag = a[0]; dur = double.Parse(a[1], CI); cru = a.Length > 3 && a[3] == "cru"; erro = "";
    jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem Jogador";
    jogModo = a.Where(x => x.StartsWith("jog=")).Select(x => x.Substring(4)).FirstOrDefault(); tJog = Time.time;
    olhaNome = a.Where(x => x.StartsWith("olha=")).Select(x => x.Substring(5).Replace('~', ' ')).FirstOrDefault(); olhaT = null; olhaOff = 0f; atras = 0; tOlha = 0f; rig = null; fYaw = null;
    if (olhaNome != null) { var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var fr = jg != null ? typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public) : null; rig = fr != null ? fr.GetValue(jg) : null; fYaw = rig != null ? rig.GetType().GetField("yaw", BindingFlags.Public | BindingFlags.Instance) : null; }
    platoCorrer = a.Contains("plc"); soCorrer = a.Contains("socorre"); platoMin = 0.03f; platoAm = 3;
    var cfa = a.Where(x => x.StartsWith("cf=")).Select(x => x.Substring(3)).FirstOrDefault(); if (cfa != null) { Time.captureFramerate = Mathf.Clamp(int.Parse(cfa), 20, 240); cfMudou = true; }   // passo de jogo fixo = 1/cf s por quadro
    var jv = a.Where(x => x.StartsWith("jogv=")).Select(x => x.Substring(5)).FirstOrDefault(); jogV = jv != null ? Mathf.Clamp(float.Parse(jv, CI), 0.05f, 1f) : 1f;
    var sg = a.Where(x => x.StartsWith("segue=")).Select(x => x.Substring(6)).FirstOrDefault(); segue = sg != null && olhaNome != null ? float.Parse(sg, CI) : 0f; segTem = false; segVel = Vector3.zero; if (segue > 0f && jogModo == null) jogModo = "segue";
    var alt = a.Where(x => x.StartsWith("alt=")).Select(x => x.Substring(4)).FirstOrDefault(); altSeg = alt != null ? float.Parse(alt, CI) : 0f; faseAlt = -1; dtsFase.Clear();
    var ts = a.Where(x => x.StartsWith("ts=")).Select(x => x.Substring(3)).FirstOrDefault(); if (ts != null) { Time.timeScale = Mathf.Clamp(float.Parse(ts, CI), 0.1f, 1f); tsMudou = true; }
    if (a.Contains("lod")) { LodChave(a[2] == "1"); PipaVerse.Avatares.LimitePernasNpc.LigadoNpc = true; PipaVerse.Personagem.NpcAndarNovo = true; }   // 26/11: chave = pose todo quadro de quem anda na tela
    else if (a.Contains("lim")) { PipaVerse.Avatares.LimitePernasNpc.LigadoNpc = a[2] == "1"; PipaVerse.Personagem.NpcAndarNovo = true; }   // 26/11: chave = limite das juntas
    else { PipaVerse.Avatares.LimitePernasNpc.LigadoNpc = false; PipaVerse.Personagem.NpcAndarNovo = a[2] == "1"; }   // 25/11 21:10: a chave medida é o andar novo dos NPCs
    if (a.Contains("limoff")) PipaVerse.Avatares.LimitePernasNpc.LigadoNpc = false;   // 26/11: janela de medida com o limite das pernas dos NPCs DESLIGADO (o fim da janela religa)
    PipaVerse.LimiteTornozeloJogador.CorrecoesQuadrilExt = PipaVerse.LimiteTornozeloJogador.CorrecoesQuadrilRot = PipaVerse.LimiteTornozeloJogador.CorrecoesJoelhoRot = 0; PipaVerse.LimiteTornozeloJogador.CorrecoesComCruDentro = PipaVerse.LimiteTornozeloJogador.SemSolucao = 0;
    sb = new StringBuilder("quadro;t;fase;anim;pose_clipe;pose_peso;pose_peso_pernas;tem_andar_novo;vel;no_chao;acao_pipa;estado_pipa;");
    foreach (var o in OS) foreach (var s in new[] { "px", "py", "pz", "qx", "qy", "qz", "qw" }) sb.Append(o.nome).Append('_').Append(s).Append(';');
    sb.Append("raiz_x;raiz_y;raiz_z;RightFoot_y;RightToeBase_y;LeftFoot_y;LeftToeBase_y;RightFoot_wx;RightFoot_wz;LeftFoot_wx;LeftFoot_wz;tempo_novo;ossos_novos;solaE_x;solaE_y;solaE_z;solaD_x;solaD_y;solaD_z;folgaE_mm;folgaD_mm\n");
    npcs.Clear(); vistos.Clear(); tBusca = -10f; dts.Clear(); long.TryParse(LodCampo("AvaliacoesManuais"), out aval0); nApoios = 0; sbA = new StringBuilder("npc;clipe_real;vel_corpo;duracao_s;desloc_mm;deslize_m_s;quadros;folga_inicial_mm;pe;deslize_central_m_s;desloc_central_mm;plato_s;desloc_plato_mm;deslize_plato_m_s;amostras_plato;frente_plato_mm;corpo_plato_mm;ritmo;apoio;tempo_novo_pct;tela_pct;chave\n"); sbS = new StringBuilder("apoio;npc;clipe_real;pe;t;x;y;z;folga_mm\n"); apoioId = 0; t0 = EditorApplication.timeSinceStartup; id = System.Guid.NewGuid().ToString(); SessionState.SetString("jb_npcs", id);
    System.IO.File.Delete(PASTA + "jbn_" + tag + ".fim");
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return $"jbn {tag}: NpcAndarNovo={PipaVerse.Personagem.NpcAndarNovo}, LimitePernasNpc={PipaVerse.Avatares.LimitePernasNpc.LigadoNpc}, {dur:F0} s, jogador em {jog.transform.position:F1}";
  }
  static void Tick() {
    if (SessionState.GetString("jb_npcs", "") != id || !EditorApplication.isPlaying) { EditorApplication.update -= Tick; PipaVerse.Personagem.NpcAndarNovo = true; PipaVerse.Avatares.LimitePernasNpc.LigadoNpc = true; if (jogModo != null) { PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false; } if (tsMudou) { Time.timeScale = 1f; tsMudou = false; } if (cfMudou) { Time.captureFramerate = 0; cfMudou = false; } return; }
    if (Time.frameCount == ultimo) return; ultimo = Time.frameCount; dts.Add(Time.unscaledDeltaTime);
    Olhar();
    if (altSeg > 0f) { int f = (int)((EditorApplication.timeSinceStartup - t0) / altSeg); if (f != faseAlt) { faseAlt = f; LodChave(f % 2 == 1); dtsFase.Add(new List<float>()); } dtsFase[dtsFase.Count - 1].Add(Time.unscaledDeltaTime); }
    if (jogModo != null && segue <= 0f) { PipaVerse.Jogo.DirTeste = (((int)((Time.time - tJog) / 5f)) % 2 == 0 ? Vector3.right : Vector3.left) * jogV;   /* 26/11: jogv=<0…1> = o jogador anda devagar (o jogo multiplica a direção pela velocidade) */ PipaVerse.Jogo.CorrerTeste = jogModo == "correr"; }
    if (Time.time - tBusca > 2f) { tBusca = Time.time; try { Buscar(); } catch (System.Exception x) { erro = "buscar: " + x.Message; } }
    foreach (var n in npcs) { if (n.p == null || n.an == null || !n.an.isActiveAndEnabled || n.n >= 900) continue; var anim = n.p.Animacao; if (string.IsNullOrEmpty(anim)) anim = "-"; var pa = n.p.transform.position; float vc = n.temPos && Time.deltaTime > 1e-5f ? new Vector2(pa.x - n.pos.x, pa.z - n.pos.z).magnitude / Time.deltaTime : 0f; n.pos = pa; n.temPos = true;
      if (!(anim.StartsWith("andar") || anim.StartsWith("correr") || (vc > 0.15f && vc < 15f))) continue;
      if (!n.rest) { n.rest = true; sb.Append(Time.frameCount).Append(';').Append(N(Time.time)).Append(";REST:").Append(n.nome).Append(";-;-;0;0;-;0;0;-;-;"); Ossos(n, true); }
      n.n++; sb.Append(Time.frameCount).Append(';').Append(N(Time.time)).Append(";npc:").Append(n.nome).Append(';').Append(anim).Append(';').Append(n.extra).Append(';').Append(Estado(n)).Append(';').Append(fReal != null ? (fReal.GetValue(n.p) ?? "-") : "?").Append(';').Append(n.emp != null ? N(n.emp.PosePeso) : "-1").Append(';'); Ossos(n, false); }
    if (EditorApplication.timeSinceStartup - t0 < dur) return;
    EditorApplication.update -= Tick;
    string qualCru = "";
    if (cru) { try { var clip = Resources.Load<AnimationClip>("AnimacoesJogadorGenies/andar"); var n = npcs.Where(x => x.n > 0 && x.an != null).OrderByDescending(x => x.rota).ThenByDescending(x => x.n).FirstOrDefault();
        if (clip != null && n != null) { string nm = "CLIPE CRU andar em " + n.nome; sb.Append(Time.frameCount).Append(';').Append(N(Time.time)).Append(";REST:").Append(nm).Append(";-;-;0;0;-;0;0;-;-;"); Ossos(n, true);
          var pos = n.raiz.localPosition; var rot = n.raiz.localRotation; int q = 0;
          for (float t = 0f; t <= clip.length + 1e-4f; t += 1f / 30f) { clip.SampleAnimation(n.an.gameObject, t); q++; sb.Append(Time.frameCount).Append(';').Append(N(t)).Append(";npc:").Append(nm).Append(";andar(cru);-;0;0;-;0;1;-;-;"); Ossos(n, false); }
          n.raiz.localPosition = pos; n.raiz.localRotation = rot; qualCru = $" | clipe cru: {q} quadros em {n.nome}"; } } catch (System.Exception x) { erro += " cru: " + x.Message; } }
    if (jogModo != null) { PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false; }
    foreach (var n in npcs) { Fechar(n, 0, false); Fechar(n, 1, false); }
    System.IO.File.WriteAllText(PASTA + "jbn_" + tag + "_apoios.csv", sbA.ToString());
    System.IO.File.WriteAllText(PASTA + "jbn_" + tag + "_series.csv", sbS.ToString());
    try { var sc = new StringBuilder("npc;quadros;escala_x;escala_y;escala_z;human_scale;natural_andar;natural_correr;morador;navegacao;movel;empinar;pes_no_chao_npc;sola_depois;dist_camera_m\n");
      foreach (var n in npcs) { if (n.p == null || n.an == null || n.n <= 0) continue; var ls = n.an.transform.lossyScale; var g = n.p.gameObject; System.Func<string, string> tem = nm => g.GetComponentsInParent<MonoBehaviour>(true).Concat(g.GetComponentsInChildren<MonoBehaviour>(true)).Any(c => c != null && c.GetType().Name == nm && c.enabled) ? "1" : "0";
        sc.Append(n.nome).Append(';').Append(n.n).Append(';').Append(N(ls.x)).Append(';').Append(N(ls.y)).Append(';').Append(N(ls.z)).Append(';').Append(N(n.an.humanScale)).Append(';').Append(N(n.p.VelocidadeNatural("andar") ?? -1f)).Append(';').Append(N(n.p.VelocidadeNatural("correr") ?? -1f)).Append(';')
          .Append(tem("Morador")).Append(';').Append(tem("NavegacaoNpc")).Append(';').Append(tem("PersonagemMovel")).Append(';').Append(tem("EmpinarComoJogador")).Append(';').Append(tem("PesNoChaoNpc")).Append(';').Append(tem("SolaDepoisDeTudo")).Append(';').Append(N(Camera.main != null ? Vector3.Distance(Camera.main.transform.position, n.p.transform.position) : -1f)).Append('\n'); }
      System.IO.File.WriteAllText(PASTA + "jbn_" + tag + "_corpos.csv", sc.ToString()); } catch (System.Exception x) { erro += " corpos: " + x.Message; }
    if (tsMudou) { Time.timeScale = 1f; tsMudou = false; } if (cfMudou) { Time.captureFramerate = 0; cfMudou = false; }
    System.IO.File.WriteAllText(PASTA + "jbn_" + tag + ".csv", sb.ToString());
    System.IO.File.WriteAllText(PASTA + "jbn_" + tag + ".fim", $"NpcAndarNovo={PipaVerse.Personagem.NpcAndarNovo} LimitePernasNpc={PipaVerse.Avatares.LimitePernasNpc.LigadoNpc} | NPCs andando: " + string.Join(", ", npcs.Where(x => x.n > 0).Select(x => x.nome + "=" + x.n + "(" + x.extra + ")"))
      + $" | limite agiu: quadril_ext {PipaVerse.LimiteTornozeloJogador.CorrecoesQuadrilExt}, quadril_rot {PipaVerse.LimiteTornozeloJogador.CorrecoesQuadrilRot}, joelho_rot {PipaVerse.LimiteTornozeloJogador.CorrecoesJoelhoRot}; correções com o valor cru DENTRO da lei {PipaVerse.LimiteTornozeloJogador.CorrecoesComCruDentro}; sem solução {PipaVerse.LimiteTornozeloJogador.SemSolucao}; apoios medidos pela sola: {nApoios}; {Fps()}{FpsFases()}; olhando para {(olhaT != null ? olhaT.name : olhaNome ?? "-")}; LOD: AndandoSemprePose={LodCampo("AndandoSemprePose")}, promovidos agora {LodCampo("PromovidosAndando")}, avaliações manuais na janela {AvalJanela()}; NPC: {Cont("CorrecoesPelve")} pelve, {Cont("CorrecoesAbd")} abdução, {Cont("CorrecoesJoelho")} joelho, {Cont("CorrecoesTornozeloNpc")} tornozelo, {Cont("CorrecoesOmbro")} ombro" + qualCru + (erro != "" ? " | ERRO: " + erro : "") + "\n");
    PipaVerse.Personagem.NpcAndarNovo = true; PipaVerse.Avatares.LimitePernasNpc.LigadoNpc = true; LodChave(true);   // ao sair as chaves voltam ao padrão do jogo (ligadas)
  }
}
