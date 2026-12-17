using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Text; using System.Reflection; using System.Linq;
using UnityEngine.LowLevel; using UnityEngine.PlayerLoop;
// P12 (25/11/2026): braço do JOGADOR empinando, medido POR MALHA e sem gravar NADA em Assets.
// O p07_jogador_pele.cs juntava como "pele" toda malha sem o prefixo WardrobeGear — o moletom do save (ReeloWear_Moletom_M1_0) entrava
// na conta. Aqui: PELE = malhas AvatarBase_*; cada roupa sai na linha dela; esquerdo/direito separados; vértice "visível" = ainda tem
// triângulo depois do recorte da pele; e o teste CRUZADO que faltava (pele visível do antebraço/mão × tronco de cada roupa e × tronco/
// quadril/coxa da pele). Mesmo critério do P07: número de voltas > 0,5, costura + 1 aresta de fora, profundidade = vértice de tronco mais perto.
// Fases (arg "rótulo|segundos|graus,graus,...|fotos 0/1"):
//   1) AO VIVO antes: o jogo como está, todos os quadros em que a pipa voa e a pose de empinar está inteira.
//   2) VARREDURA: os 31 quadros da pose (0…30) aplicados nos ossos entre dois quadros do jogo (como o PoseCalculadaGenies.OssosNoQuadro),
//      com 0 e com cada "graus" de abdução a mais SÓ no ombro esquerdo; mede e devolve os ossos. Nada é gravado.
//   3) AO VIVO prévia: o maior "graus" aplicado depois do LateUpdate de cada quadro (gancho no PlayerLoop, só durante a medida).
//   4) FOTOS pela câmera do jogo (rig.retrato): frente e costas a 3 m e zoom da axila, antes × prévia; só salva com o corpo ≥ 40 % da altura.
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string MED = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p12_braco_jogador/medidas/";
  const string EV = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-23/p12_braco_jogador/";
  const string CLIPE = "pose_empinar_lados";
  static object G(object o, string n) { if (o == null) return null; for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return null; }

  class MI { public SkinnedMeshRenderer smr; public string nome; public bool pele; public int nv; public byte[] cls; public bool[] esq, comTri, viz, vis;
    public int[] T, TQ, cand, tv; public Vector3[] w; public Bounds caixa; }
  class Soma { public int amostras, quadrosDentro, maxV, maxVis, maxE, maxD; public float pior; }
  class Fase { public string nome; public int amostras, fora; public float abdMin = 999, abdMax = -999, qMin = 999, qMax = -999, maoCarMin = 999, maoCarMax = -999;
    public Dictionary<string, Soma> malha = new Dictionary<string, Soma>(), cruz = new Dictionary<string, Soma>(); public Dictionary<string, Vector2> junta = new Dictionary<string, Vector2>(); }
  static readonly Dictionary<string, Vector2> LIM = new Dictionary<string, Vector2> {   // = LIMITES de tools/animacao/biomecanica.py
    { "ombro_flex", new Vector2(-55, 180) }, { "ombro_abd", new Vector2(-30, 180) }, { "cotovelo_flex", new Vector2(0, 145) }, { "punho", new Vector2(-80, 80) } };

  static string rot; static double t0, dur, tFase; static float[] graus; static bool fotos; static int etapa, qVar, iFoto; static float previa; static int previaQuadros, quadroPrevia = -1;
  static PipaVerse.Jogo J; static PipaVerse.Jogador jog; static PipaVerse.Pipa pipa; static PipaVerse.CameraRig rig; static Transform raiz; static Animator an; static Component carretel;
  static List<MI> malhas; static Mesh tmp; static List<Fase> fases = new List<Fase>(); static Fase vivo0, vivo1; static Fase[] varr; static StringBuilder log = new StringBuilder(), csv = new StringBuilder();
  static PlayerLoopSystem loopOrig; static bool gancho; static float fovOrig = -1f; static Dictionary<Transform, float> twist0;

  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA")) return "PARAR_MEMORIA";
    var a = "@ARG@".Split('|'); rot = a[0]; dur = double.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture);
    graus = a.Length > 2 && a[2].Length > 0 ? a[2].Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray() : new float[0];
    fotos = a.Length > 3 && a[3] == "1";
    J = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (J == null) return "sem Jogo";
    pipa = (PipaVerse.Pipa)G(J, "pipa"); jog = (PipaVerse.Jogador)G(J, "jogador"); rig = (PipaVerse.CameraRig)G(J, "rig"); carretel = G(J, "carretelJogador") as Component;
    if (!pipa.InWorld) { pipa.Lancar(jog.PosicaoMao()); typeof(PipaVerse.Jogo).GetField("empinando", F).SetValue(J, true); }
    raiz = jog.transform; an = null; foreach (var x in raiz.GetComponentsInChildren<Animator>()) if (x.isHuman) { an = x; break; }
    if (an == null) return "sem Animator humanoide no jogador";
    System.IO.Directory.CreateDirectory(MED); System.IO.Directory.CreateDirectory(EV);
    malhas = null; fases.Clear(); log.Clear(); csv.Clear(); csv.AppendLine("fase;t;quadro_pose;abd_esq;abd_dir;mao_esq_carretel_mm;malha;v_esq;v_dir;v_visiveis;prof_mm");
    vivo0 = new Fase { nome = "AO VIVO antes (jogo como está)" }; fases.Add(vivo0);
    varr = new Fase[graus.Length + 1]; for (int i = 0; i <= graus.Length; i++) { varr[i] = new Fase { nome = "VARREDURA quadros 0…30, ombro esquerdo " + (i == 0 ? "como está" : "+" + graus[i - 1].ToString("0.#") + "°") }; fases.Add(varr[i]); }
    vivo1 = graus.Length > 0 ? new Fase { nome = "AO VIVO prévia, ombro esquerdo +" + graus.Max().ToString("0.#") + "°" } : null; if (vivo1 != null) fases.Add(vivo1);
    etapa = 0; qVar = 0; iFoto = 0; previa = 0f; previaQuadros = 0; twist0 = null; t0 = tFase = EditorApplication.timeSinceStartup;
    EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return $"rodando {rot}: {dur} s ao vivo + varredura {graus.Length + 1}×31 + prévia + fotos={fotos}; pipa {pipa.state}; animator {an.name}";
  }

  // ------------------------------------------------------------------ malhas
  static bool Braco(string n) => (n.Contains("Arm") || n.Contains("Hand")) && !n.Contains("Shoulder");
  static bool Tronco(string n) => n.Contains("Spine") || n.Contains("Hips") || n.Contains("Chest") || n.Contains("Neck");
  static double Ang(Vector3 a, Vector3 b, Vector3 c) { double la = a.magnitude, lb = b.magnitude, lc = c.magnitude;
    return 2.0 * System.Math.Atan2(Vector3.Dot(a, Vector3.Cross(b, c)), la * lb * lc + Vector3.Dot(a, b) * lc + Vector3.Dot(a, c) * lb + Vector3.Dot(b, c) * la); }
  static bool Dentro(Vector3 p, Vector3[] w, int[] T) { double wn = 0; for (int q = 0; q + 2 < T.Length; q += 3) wn += Ang(w[T[q]] - p, w[T[q + 1]] - p, w[T[q + 2]] - p); return System.Math.Abs(wn / (4.0 * System.Math.PI)) > 0.5; }
  static void Preparar() {
    malhas = new List<MI>();
    foreach (var smr in raiz.GetComponentsInChildren<SkinnedMeshRenderer>()) {
      if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;
      var bw = smr.sharedMesh.boneWeights; var bs = smr.bones; var tri = smr.sharedMesh.triangles; int nv = Mathf.Min(smr.sharedMesh.vertexCount, bw.Length); if (nv == 0) continue;
      var m = new MI { smr = smr, nome = smr.name, pele = smr.name.StartsWith("AvatarBase_"), nv = nv, cls = new byte[nv], esq = new bool[nv], comTri = new bool[nv], vis = new bool[nv], w = new Vector3[nv] };
      var tq = new bool[nv];
      for (int i = 0; i < nv; i++) { int bi = bw[i].boneIndex0; var b = bi >= 0 && bi < bs.Length ? bs[bi] : null; if (b == null) continue; string n = b.name;
        m.cls[i] = Braco(n) ? (byte)1 : Tronco(n) ? (byte)2 : (byte)0; m.esq[i] = n.StartsWith("Left"); m.vis[i] = n.Contains("ForeArm") || n.Contains("Hand"); tq[i] = Tronco(n) || n.Contains("UpLeg"); }
      var cost = new bool[nv]; var T = new List<int>(); var TQ = new List<int>();
      for (int q = 0; q + 2 < tri.Length; q += 3) { int a = tri[q], b = tri[q + 1], c = tri[q + 2]; if (a >= nv || b >= nv || c >= nv) continue; m.comTri[a] = m.comTri[b] = m.comTri[c] = true;
        bool tb = m.cls[a] == 1 || m.cls[b] == 1 || m.cls[c] == 1, tt = m.cls[a] == 2 || m.cls[b] == 2 || m.cls[c] == 2; if (tb && tt) cost[a] = cost[b] = cost[c] = true;
        if (m.cls[a] == 2 && m.cls[b] == 2 && m.cls[c] == 2) { T.Add(a); T.Add(b); T.Add(c); } if (tq[a] && tq[b] && tq[c]) { TQ.Add(a); TQ.Add(b); TQ.Add(c); } }
      m.viz = (bool[])cost.Clone();
      for (int q = 0; q + 2 < tri.Length; q += 3) { int a = tri[q], b = tri[q + 1], c = tri[q + 2]; if (a >= nv || b >= nv || c >= nv) continue; if (cost[a] || cost[b] || cost[c]) m.viz[a] = m.viz[b] = m.viz[c] = true; }
      m.T = T.ToArray(); m.TQ = TQ.ToArray(); var cd = new List<int>(); var tv = new List<int>();
      for (int i = 0; i < nv; i++) { if (m.cls[i] == 1 && !m.viz[i]) cd.Add(i); if (m.cls[i] == 2) tv.Add(i); } m.cand = cd.ToArray(); m.tv = tv.ToArray(); malhas.Add(m);
      log.AppendLine($"malha {m.nome} ({smr.sharedMesh.name}): {(m.pele ? "PELE" : "ROUPA/OUTRA")}, {nv} v; braço {cd.Count} (sem a costura), tronco {tv.Count} v / {T.Count / 3} tri; triângulos {tri.Length / 3}");
    }
  }
  static void Medir(Fase f, string fase, double t, float q) {
    if (malhas == null) Preparar(); if (tmp == null) tmp = new Mesh();
    foreach (var m in malhas) { m.smr.BakeMesh(tmp, false); var v = tmp.vertices; var mt = Matrix4x4.TRS(m.smr.transform.position, m.smr.transform.rotation, Vector3.one); int n = Mathf.Min(m.nv, v.Length);
      for (int i = 0; i < n; i++) m.w[i] = mt.MultiplyPoint3x4(v[i]);
      if (m.tv.Length > 0) { var b = new Bounds(m.w[m.tv[0]], Vector3.zero); foreach (int i in m.tv) b.Encapsulate(m.w[i]); b.Expand(0.04f); m.caixa = b; } }
    float aE, aD; bool fora; Juntas(f, out aE, out aD, out fora); f.amostras++; if (fora) f.fora++;
    f.abdMin = Mathf.Min(f.abdMin, aE); f.abdMax = Mathf.Max(f.abdMax, aE); f.qMin = Mathf.Min(f.qMin, q); f.qMax = Mathf.Max(f.qMax, q);
    float mc = -1f; var man = G(carretel, "manivela") as Transform; var hE = an.GetBoneTransform(HumanBodyBones.LeftHand);
    if (man != null && hE != null) { mc = Vector3.Distance(man.position, hE.position) * 1000f; f.maoCarMin = Mathf.Min(f.maoCarMin, mc); f.maoCarMax = Mathf.Max(f.maoCarMax, mc); }
    // 1) dentro da MESMA malha (o teste do P07), por malha
    foreach (var m in malhas) { if (m.T.Length == 0 || m.cand.Length == 0) continue; int nE = 0, nD = 0, nVis = 0; float pior = 0f;
      foreach (int i in m.cand) { var p = m.w[i]; if (!m.caixa.Contains(p) || !Dentro(p, m.w, m.T)) continue;
        float dmin = float.MaxValue; foreach (int k in m.tv) { float d = (m.w[k] - p).sqrMagnitude; if (d < dmin) dmin = d; }
        if (m.esq[i]) nE++; else nD++; if (m.comTri[i]) nVis++; pior = Mathf.Max(pior, Mathf.Sqrt(dmin)); }
      Somar(f.malha, (m.pele ? "PELE " : "ROUPA ") + m.nome, nE, nD, nVis, pior);
      if (nE + nD > 0) csv.AppendLine($"{fase};{t:F1};{q:F1};{aE:F1};{aD:F1};{mc:F1};{m.nome};{nE};{nD};{nVis};{pior * 1000f:F1}"); }
    // 2) CRUZADO: pele visível do antebraço/mão × tronco de cada outra malha, e × tronco/quadril/coxa da própria pele
    foreach (var p in malhas) { if (!p.pele) continue;
      foreach (var m in malhas) { var T = m == p ? p.TQ : m.T; if (T.Length == 0 || (m != p && m.tv.Length == 0)) continue; int nE = 0, nD = 0;
        for (int i = 0; i < p.nv; i++) { if (!p.vis[i] || !p.comTri[i]) continue; var pt = p.w[i]; if (m != p && !m.caixa.Contains(pt)) continue; if (m == p && !p.caixa.Contains(pt) && p.tv.Length > 0 && (pt - p.caixa.center).sqrMagnitude > 0.36f) continue;
          if (Dentro(pt, m.w, T)) { if (p.esq[i]) nE++; else nD++; } }
        Somar(f.cruz, $"pele visível do braço ({p.nome}) × {(m == p ? "tronco/quadril/coxa da pele" : "tronco de " + m.nome)}", nE, nD, nE + nD, 0f);
        if (nE + nD > 0) csv.AppendLine($"{fase};{t:F1};{q:F1};{aE:F1};{aD:F1};{mc:F1};CRUZADO {p.nome} x {m.nome};{nE};{nD};{nE + nD};0"); } }
    if (csv.Length < 400000 && f.amostras % 10 == 1) csv.AppendLine($"{fase};{t:F1};{q:F1};{aE:F1};{aD:F1};{mc:F1};(amostra);0;0;0;0");
  }
  static void Somar(Dictionary<string, Soma> d, string k, int nE, int nD, int nVis, float pior) { if (!d.TryGetValue(k, out var s)) d[k] = s = new Soma(); s.amostras++;
    if (nE + nD > 0) s.quadrosDentro++; s.maxV = Mathf.Max(s.maxV, nE + nD); s.maxVis = Mathf.Max(s.maxVis, nVis); s.maxE = Mathf.Max(s.maxE, nE); s.maxD = Mathf.Max(s.maxD, nD); s.pior = Mathf.Max(s.pior, pior); }

  // ------------------------------------------------------------------ juntas (as contas do p07_medir.cs:389-404) e torção dos Twist
  static void Eixos(out Vector3 up, out Vector3 right, out Vector3 fwd) { var hips = an.GetBoneTransform(HumanBodyBones.Hips); var neck = an.GetBoneTransform(HumanBodyBones.Neck);
    var ra = an.GetBoneTransform(HumanBodyBones.RightUpperArm); var la = an.GetBoneTransform(HumanBodyBones.LeftUpperArm);
    up = (neck.position - hips.position).normalized; right = ra.position - la.position; right = (right - up * Vector3.Dot(right, up)).normalized; fwd = Vector3.Cross(right, up).normalized; if (Vector3.Dot(fwd, raiz.forward) < 0) fwd = -fwd; }
  static void Juntas(Fase f, out float abdE, out float abdD, out bool fora) { abdE = abdD = 0f; fora = false; Eixos(out var up, out var right, out var fwd);
    foreach (var lado in new[] { "Left", "Right" }) { bool e = lado == "Left";
      var arm = an.GetBoneTransform(e ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm); var fa = an.GetBoneTransform(e ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
      var hand = an.GetBoneTransform(e ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand); var mid = an.GetBoneTransform(e ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
      if (arm == null || fa == null || hand == null) continue; var sup = (fa.position - arm.position).normalized; var ant = (hand.position - fa.position).normalized; float s = e ? -1f : 1f;
      float abd = Mathf.Atan2(Vector3.Dot(sup, right) * s, -Vector3.Dot(sup, up)) * Mathf.Rad2Deg; if (e) abdE = abd; else abdD = abd;
      Junta(f, "ombro_flex", lado, Mathf.Atan2(Vector3.Dot(sup, fwd), -Vector3.Dot(sup, up)) * Mathf.Rad2Deg, ref fora); Junta(f, "ombro_abd", lado, abd, ref fora);
      Junta(f, "cotovelo_flex", lado, Vector3.Angle(sup, ant), ref fora); if (mid != null) Junta(f, "punho", lado, Vector3.Angle(ant, (mid.position - hand.position).normalized), ref fora); }
    // Twist: os ossos *Twist* são filhos fixos do braço/antebraço; a rotação local deles não pode mudar (variação = torção nova na pele)
    if (twist0 == null) { twist0 = new Dictionary<Transform, float>(); foreach (var tr in raiz.GetComponentsInChildren<Transform>()) if (tr.name.Contains("Twist")) twist0[tr] = 0f; twistRef = twist0.Keys.ToDictionary(k => k, k => k.localRotation); }
    foreach (var kv in twistRef) { float d = Quaternion.Angle(kv.Key.localRotation, kv.Value); if (d > 36f) fora = true; if (!f.junta.TryGetValue("variação local dos ossos Twist", out var v)) v = Vector2.zero; f.junta["variação local dos ossos Twist"] = new Vector2(0f, Mathf.Max(v.y, d)); }
  }
  static Dictionary<Transform, Quaternion> twistRef;
  static void Junta(Fase f, string nome, string lado, float v, ref bool fora) { var l = LIM[nome]; string k = nome + "_" + lado; if (v < l.x - 0.5f || v > l.y + 0.5f) fora = true;
    f.junta[k] = f.junta.TryGetValue(k, out var a) ? new Vector2(Mathf.Min(a.x, v), Mathf.Max(a.y, v)) : new Vector2(v, v); }

  // ------------------------------------------------------------------ correção em teste: abdução a mais SÓ no ombro esquerdo
  static void Abrir(float g) { if (g == 0f) return; var la = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); var hand = an.GetBoneTransform(HumanBodyBones.LeftHand); if (la == null || hand == null) return;
    Eixos(out var up, out var right, out var fwd); var rel = hand.position - la.position; var q = Quaternion.AngleAxis(g, fwd); if (Vector3.Dot(q * rel - rel, -right) < 0f) q = Quaternion.AngleAxis(-g, fwd);
    la.rotation = q * la.rotation; }
  static bool PoseDeEmpinar() => jog.PoseAtiva && jog.PoseClipe == CLIPE && jog.PosePeso >= 0.999f && pipa.state == PipaVerse.EstadoPipa.Voando;
  static void Previa() { if (!Application.isPlaying || previa == 0f || an == null || quadroPrevia == Time.frameCount) return; quadroPrevia = Time.frameCount; if (PoseDeEmpinar()) { Abrir(previa); previaQuadros++; } }
  static void Gancho(bool por) {
    if (por && !gancho) { loopOrig = PlayerLoop.GetCurrentPlayerLoop(); var l = loopOrig; l.subSystemList = (PlayerLoopSystem[])loopOrig.subSystemList.Clone();
      for (int i = 0; i < l.subSystemList.Length; i++) { if (l.subSystemList[i].type != typeof(PreLateUpdate)) continue; var sub = new List<PlayerLoopSystem>(l.subSystemList[i].subSystemList);
        int k = sub.FindIndex(s => s.type == typeof(PreLateUpdate.ScriptRunBehaviourLateUpdate)); if (k < 0) { log.AppendLine("gancho: LateUpdate não achado no PlayerLoop — prévia NÃO aplicada"); return; }
        sub.Insert(k + 1, new PlayerLoopSystem { type = typeof(Script), updateDelegate = Previa }); var s2 = l.subSystemList[i]; s2.subSystemList = sub.ToArray(); l.subSystemList[i] = s2; PlayerLoop.SetPlayerLoop(l); gancho = true; return; } }
    else if (!por && gancho) { PlayerLoop.SetPlayerLoop(loopOrig); gancho = false; }
  }

  // ------------------------------------------------------------------ varredura dos 31 quadros (pose nos ossos entre dois quadros do jogo; devolve tudo)
  static void Varrer(int q) {
    var pc = raiz.GetComponentInChildren<PipaVerse.PoseCalculadaGenies>(); if (pc == null) { log.AppendLine("varredura: sem PoseCalculadaGenies no jogador"); return; }
    var c = typeof(PipaVerse.PoseCalculadaGenies).GetMethod("Carregar", F).Invoke(pc, new object[] { CLIPE }); if (c == null) { log.AppendLine("varredura: clipe não carregou"); return; }
    var alvo = (Transform[])G(c, "alvo"); var rep = (Quaternion[])G(c, "repouso"); var rots = (Quaternion[])G(c, "rot"); var quad = (Vector3[])G(c, "quadril"); int n = (int)G(c, "nOssos");
    var R = jog.PoseRot; var O = jog.PoseOrigem; var p0 = new Vector3[n]; var r0 = new Quaternion[n];
    for (int g = 0; g <= graus.Length; g++) {
      for (int i = 0; i < n; i++) if (alvo[i] != null) { p0[i] = alvo[i].localPosition; r0[i] = alvo[i].localRotation; }
      if (alvo[0] != null) alvo[0].position = O + R * quad[q];
      for (int i = 0; i < n; i++) if (alvo[i] != null) alvo[i].rotation = R * rots[q * n + i] * rep[i];
      if (carretel != null) carretel.GetType().GetMethod("OmbrosDoBlender", F)?.Invoke(carretel, null);   // o mesmo ajuste das mãos do jogo (CarretelNaMao.cs:240)
      if (g > 0) Abrir(graus[g - 1]);
      Medir(varr[g], "VARR" + (g == 0 ? "0" : "+" + graus[g - 1].ToString("0.#")), EditorApplication.timeSinceStartup - t0, q);
      for (int i = 0; i < n; i++) if (alvo[i] != null) { alvo[i].localPosition = p0[i]; alvo[i].localRotation = r0[i]; }
    }
  }

  // ------------------------------------------------------------------ fotos pela câmera do jogo (rig.retrato; nenhuma câmera nova)
  static void Cartao(bool esconder) { typeof(PipaVerse.Jogo).GetField("revisaoFotos", F)?.SetValue(J, esconder); var hud = G(J, "hud"); if (hud != null) hud.GetType().GetField("EsconderInicio", F)?.SetValue(hud, esconder); }
  static readonly string[] FOTOS = { "frente_3m", "costas_3m", "zoom_axila_frente", "zoom_axila_costas" };
  static float AlturaCorpo() { var head = an.GetBoneTransform(HumanBodyBones.Head); return (head != null ? head.position.y + 0.14f : raiz.position.y + 1.4f) - raiz.position.y; }
  static void ArmarFoto(int i) { int k = i % FOTOS.Length; Eixos(out var up, out var right, out var fwd); var cam = rig.camera; if (fovOrig < 0f) fovOrig = cam.fieldOfView; float h = AlturaCorpo();
    if (k < 2) { cam.fieldOfView = 2f * Mathf.Atan(h / 0.55f / 6f) * Mathf.Rad2Deg; rig.retrato = (raiz.position + Vector3.up * (h * 0.5f), k == 0 ? raiz.forward : -raiz.forward, 3f); }
    else { var la = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); cam.fieldOfView = 40f; rig.retrato = (la.position - up * 0.10f, ((k == 2 ? fwd : -fwd) * 0.8f - right * 0.6f).normalized, 1.1f); } }
  static void TirarFoto(int i) { int k = i % FOTOS.Length; bool depois = i >= FOTOS.Length; string nome = $"{rot}_{(depois ? "previa+" + previa.ToString("0.#") : "antes")}_{FOTOS[k]}"; var cam = rig.camera;
    var a = cam.WorldToViewportPoint(raiz.position); var b = cam.WorldToViewportPoint(raiz.position + Vector3.up * AlturaCorpo()); float fr = Mathf.Abs(b.y - a.y);
    var la = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); var alvo = k < 2 ? raiz.position + Vector3.up * (AlturaCorpo() * 0.5f) : la.position; var va = cam.WorldToViewportPoint(alvo);
    bool dentro = va.z > 0 && va.x > 0.05f && va.x < 0.95f && va.y > 0.05f && va.y < 0.95f && (k >= 2 || (a.z > 0 && b.z > 0 && a.y > 0.01f && b.y < 0.99f));
    bool livre = !Physics.Linecast(cam.transform.position, alvo, out var hit) || hit.transform.IsChildOf(raiz);
    Juntas(new Fase(), out float aE, out float aD, out bool fora);
    bool ok = dentro && livre && (k >= 2 || fr >= 0.40f) && (!depois || previaQuadros > 0);
    if (ok) ScreenCapture.CaptureScreenshot(EV + nome + ".png", 1);
    log.AppendLine($"foto {nome}: {(ok ? "SALVA" : "NÃO salva")} — corpo {fr * 100f:F0}% da altura, alvo no quadro={dentro}, vista livre={livre}{(livre ? "" : " (tapado por " + hit.transform.name + ")")}, campo {cam.fieldOfView:F0}°, abd esq no quadro {aE:F1}°, prévia aplicada em {previaQuadros} quadros"); }

  // ------------------------------------------------------------------ laço
  static void Passo() {
    if (!Application.isPlaying || System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA")) { log.AppendLine("INTERROMPIDO (saiu do Play ou PARAR_MEMORIA)"); Fim(); return; }
    double agora = EditorApplication.timeSinceStartup, t = agora - t0;
    try {
      if (etapa == 0) {            // ao vivo, antes
        if (agora - tFase > dur) { etapa = 1; qVar = 0; return; }
        if (PoseDeEmpinar()) Medir(vivo0, "VIVO0", t, jog.PoseQuadro);
      } else if (etapa == 1) {     // varredura
        if (!PoseDeEmpinar()) { if (agora - tFase > dur + 40) { log.AppendLine("varredura: a pose de empinar não ficou ativa"); etapa = 2; tFase = agora; } return; }
        Varrer(qVar); qVar++; if (qVar > 30) { etapa = 2; tFase = agora; if (vivo1 != null) { previa = graus.Max(); previaQuadros = 0; Gancho(true); } }
      } else if (etapa == 2) {     // ao vivo, prévia
        if (vivo1 == null || agora - tFase > dur * 0.5) { etapa = 3; tFase = agora; iFoto = 0; previa = 0f; if (fotos) { Cartao(true); ArmarFoto(0); } return; }
        if (PoseDeEmpinar() && previaQuadros > 0) Medir(vivo1, "VIVO+", t, jog.PoseQuadro);
      } else if (etapa == 3) {     // fotos: antes (4) e prévia (4); 1,2 s armada + 0,6 s depois da captura
        int total = fotos ? (vivo1 != null ? 2 : 1) * FOTOS.Length : 0;
        if (iFoto >= total) { Fim(); return; }
        Cartao(true); double dt = agora - tFase;
        if (dt > 1.2 && dt < 50) { TirarFoto(iFoto); tFase = agora - 100; }
        else if (dt > 100.6) { iFoto++; if (iFoto < total) { if (iFoto == FOTOS.Length) { previa = graus.Max(); previaQuadros = 0; } ArmarFoto(iFoto); } tFase = agora; }
      }
    } catch (System.Exception e) { log.AppendLine("ERRO: " + e); Fim(); }
  }
  static void Fim() {
    EditorApplication.update -= Passo; previa = 0f; Gancho(false);
    if (rig != null) { rig.retrato = null; if (fovOrig > 0f) { rig.camera.fieldOfView = fovOrig; fovOrig = -1f; } } if (J != null) Cartao(false);
    var sb = new StringBuilder($"== P12 braço do JOGADOR empinando — {rot} — {System.DateTime.Now:dd/MM HH:mm} — nada gravado em Assets\n");
    foreach (var f in fases) { sb.AppendLine($"\n## {f.nome}: {f.amostras} amostras; quadro da pose {f.qMin:F1}…{f.qMax:F1}; abd ombro esq. {f.abdMin:F1}…{f.abdMax:F1}°; amostras com junta FORA: {f.fora}; mão esq.→eixo do carretel {f.maoCarMin:F1}…{f.maoCarMax:F1} mm");
      foreach (var kv in f.malha.OrderBy(k => k.Key)) sb.AppendLine($"  {kv.Key}: {kv.Value.quadrosDentro} de {kv.Value.amostras} amostras com vértice de braço dentro do tronco; pior {kv.Value.pior * 1000f:F1} mm; máx. {kv.Value.maxV} v (esq {kv.Value.maxE}, dir {kv.Value.maxD}; com triângulo visível {kv.Value.maxVis})");
      foreach (var kv in f.cruz.OrderBy(k => k.Key)) sb.AppendLine($"  CRUZADO {kv.Key}: {kv.Value.quadrosDentro} de {kv.Value.amostras} amostras; máx. {kv.Value.maxV} v (esq {kv.Value.maxE}, dir {kv.Value.maxD})");
      sb.AppendLine("  juntas (mín…máx): " + string.Join("; ", f.junta.OrderBy(k => k.Key).Select(k => $"{k.Key} {k.Value.x:F0}…{k.Value.y:F0}"))); }
    sb.AppendLine("\n-- registro:"); sb.Append(log);
    System.IO.File.WriteAllText(MED + rot + "_resumo.txt", sb.ToString()); System.IO.File.WriteAllText(MED + rot + "_serie.csv", csv.ToString());
  }
}
