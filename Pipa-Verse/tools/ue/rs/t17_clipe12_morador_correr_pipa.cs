// t17 rodada12 (16/11/2026) — gerador PARAMETRIZADO dos clipes Genies no AVATAR REAL do jogo (base: t17_clipe_avatar_real.cs da rodada 11,
// que regerou 11 clipes em 16/11 01:34–01:40). Mesma ideia: Blender (FBX generic) → esqueleto real → HumanPoseHandler → músculos → ajuste
// fino → toca no avatar real (PlayableGraph, igual ao jogo) e só grava (mesmo asset/GUID) se passar nos portões. O que mudou, pelo que os
// 8 que deram ERRO mostraram (gerador_<nome>.txt da rodada 11):
//  1. QUADRIL 2300 / 1077 / 657 mm (morador_correr_pipa, andar, subir/descer_escada): o Blender ANDA (quadril do morador 2,30 m por ciclo,
//     andar 1,08 m, escada 0,66 m) e o clipe é laço com a raiz "assada na pose" (m_LoopBlendPositionXZ/Y = 1, como o clipe antigo, que fica
//     no lugar). O gerador comparava o quadril em posição ABSOLUTA e punha o quadril do clipe novo andando + voltando no último quadro (o
//     morador ia correr 2,3 m para a frente e pular para trás a cada ciclo). Agora, em LAÇO, o deslocamento do ciclo (quadril do último
//     quadro − do primeiro) sai das séries do Blender linearmente (deriva) → o clipe novo fica no lugar como o antigo; o portão do quadril
//     (≤ 1 cm) compara com o Blender sem a deriva.
//  2. ERRO DAS PERNAS/MÃOS 14–287 mm com o SetHumanPose a 0,3 mm (boiar, nadar, descer…) e o "erro (SetHumanPose)" CRESCENDO a cada volta
//     (24 → 48 → 72 → 96 mm): em laço o último quadro do clipe é forçado = o primeiro (mus[N] = mus[0], laço exato), mas era comparado com o
//     último quadro do Blender (costura do laço do Blender, ~1 quadro de movimento; na captura CMU da escada 287 mm) e a correção
//     acumulava sem efeito. Agora: em laço os quadros 0…N−1 entram nas medidas e o N (= o 0 no jogo) fica fora; a costura do Blender vai
//     para o relatório; a correção de cada volta = diferença SetHumanPose × clipe tocado (não acumula o que o humanoide não alcança).
//  3. TRAVESSIA_085/135 "eixos ≠" (cópia 92/122 mm): o FBX tem TRANSLAÇÃO animada no osso RightLeg (o joelho sai do lugar até 9–12 cm no
//     Blender; lido do FBX com fbx2json: Lcl Translation Z −0,092…+0,055 / −0,120…+0,028 m) — o humanoide não tem isso. Agora: se a cópia
//     só-rotação não bate (> 2 mm), o alvo das pernas vira o PÉ do Blender (tornozelo, ponta e orientação do pé no mundo do quadril) e o
//     joelho fica livre (sai do portão e vai para o relatório), músculos das pernas presos em ±1 (amplitude humana do avatar).
//  4. AJUSTE FINO com peso: tornozelo e ponta (contato com o chão) valem 4× no ajuste das pernas; braços também ajustados (9 músculos por
//     braço: cotovelo, punho, nós dos dedos médio/mínimo). Portões: contato (tornozelo/ponta) ≤ 10 mm; todos os pontos da perna
//     ≤ max(10 mm, o que o humanoide alcança + 3 mm) e nunca > 30 mm; mãos ≤ max(15 mm, alcançável + 3 mm) e nunca > 30 mm; quadril ≤ 1 cm;
//     em laço centros ≤ 1,5 cm e deslize ≤ max(1 cm, Blender + 3 mm) (deslize medido sem a deriva).
//  5. BIOMECÂNICA (lei do Eduardo): porte para C# das juntas do tools/animacao/biomecanica.py (quadril, joelho, tornozelo, ombro, cotovelo,
//     punho; mesmos LIMITES e mesmo desconto do repouso = T-pose do avatar real) em TODOS os quadros do clipe tocado no avatar real; portão:
//     nenhuma junta fora do limite, a não ser que o próprio Blender aprovado esteja fora ali (aí no máximo 3° além do Blender).
// Parâmetros (o aplicar.sh troca com sed e grava tools/ue/rs/t17_clipe12_<NOME>.cs): @FBX@ @NOME@ @MODO@ ("gerar" ou "medir").
// Saída: tools/agentes_12-11/t17_andar/rodada12_clipes/gerador_<NOME>.txt (ou diag_<NOME>.txt); linha final T17_GERADOR=OK|ERRO.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using UnityEngine.Playables; using UnityEngine.Animations;
using System.Collections.Generic; using System.Linq; using System.Text; using System.IO; using System.Globalization;
public static class Script {
  const string ARQ_FBX = "genies_morador_correr_pipa.fbx", NOME_P = "morador_correr_pipa", MODO_P = "gerar";
  static string NOME => NOME_P.StartsWith("@") ? "morador_correr_pipa" : NOME_P;
  static string FBX => "Assets/PipaVerse/Animacoes/Genies/" + (ARQ_FBX.StartsWith("@") ? "genies_morador_correr_pipa.fbx" : ARQ_FBX);
  static string MODO => MODO_P.StartsWith("@") ? "medir" : MODO_P;
  const string TMP_PAI = "Assets/PipaVerse/Animacoes/Genies";
  static string TMP_DIR => TMP_PAI + "/t17_tmp_" + NOME;
  static string TMP => TMP_DIR + "/" + NOME + "_generico.fbx";
  static string ANIM => "Assets/PipaVerse/Resources/AnimacoesJogadorGenies/" + NOME + ".anim";
  const string PREFAB = "Assets/PipaVerse/Resources/AvatarProprio/EsqueletoAvatar.prefab";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada12_clipes/";
  const float TOL_ERRO = 0.010f, TOL_MAO = 0.015f, TOL_CENTRO = 0.015f, TOL_DESLIZE = 0.010f, TOL_QUADRIL = 0.010f, TETO = 0.030f, FOLGA_ALC = 0.003f;
  static float FPS = 60f, V = 0f; static bool LACO; static int NC;   // NC = quadros medidos (laço: 0…N−1)
  static readonly CultureInfo CI = CultureInfo.InvariantCulture;
  static readonly StringBuilder LOG = new StringBuilder();
  static void L(string s) { LOG.AppendLine(s); }
  static string F(float v) => v.ToString("+0.000;-0.000", CI);
  static readonly string[] LADOS = { "Left", "Right" };
  static readonly string[] MUSC_PERNA = { "Upper Leg Front-Back", "Upper Leg In-Out", "Upper Leg Twist In-Out", "Lower Leg Stretch",
                                          "Lower Leg Twist In-Out", "Foot Up-Down", "Foot Twist In-Out", "Toes Up-Down" };
  static readonly string[] MUSC_BRACO = { "Shoulder Down-Up", "Shoulder Front-Back", "Arm Down-Up", "Arm Front-Back", "Arm Twist In-Out",
                                          "Forearm Stretch", "Forearm Twist In-Out", "Hand Down-Up", "Hand In-Out" };
  static readonly string[] DEDOS = { "Thumb", "Index", "Middle", "Ring", "Little" };
  // pesos dos 6 pontos da perna (joelho, tornozelo, tornozelo+X, tornozelo+Z, ponta, ponta+Y): contato com o chão primeiro
  static readonly float[] W_PERNA = { 1f, 4f, 1f, 1f, 4f, 1f }, W_PERNA_SEMJOELHO = { 0f, 4f, 1f, 1f, 4f, 1f }, W_MAO = { 1f, 2f, 1f, 1f };
  static bool joelhoLivre;

  // ---------- esqueleto ----------
  class Esq {
    public GameObject go; public Transform raiz; public Dictionary<string, Transform> por = new Dictionary<string, Transform>();
    public Transform[] h = new Transform[(int)HumanBodyBones.LastBone];
    public Esq(GameObject g, Dictionary<string, string> mapa) {
      go = g; raiz = g.transform;
      foreach (var t in g.GetComponentsInChildren<Transform>(true)) if (!por.ContainsKey(t.name)) por[t.name] = t;
      for (int i = 0; i < h.Length; i++) { string osso; if (mapa.TryGetValue(HumanTrait.BoneName[i], out osso) && por.ContainsKey(osso)) h[i] = por[osso]; }
    }
    public Transform this[HumanBodyBones b] => h[(int)b];
  }
  static Transform B(Esq e, string lado, string parte) => e[(HumanBodyBones)System.Enum.Parse(typeof(HumanBodyBones), lado + parte)];
  static Vector3[] Pontos(Esq e, string lado) {
    var q = e[HumanBodyBones.Hips]; var j = B(e, lado, "LowerLeg"); var p = B(e, lado, "Foot"); var d = B(e, lado, "Toes");
    var w = new[] { j.position, p.position, p.TransformPoint(0.05f, 0, 0), p.TransformPoint(0, 0, 0.05f), d.position, d.TransformPoint(0, 0.04f, 0) };
    for (int i = 0; i < w.Length; i++) w[i] = q.InverseTransformPoint(w[i]);
    return w;
  }
  static Vector3[] PontosMao(Esq e, string lado) {
    var q = e[HumanBodyBones.Hips]; var c = B(e, lado, "LowerArm"); var m = B(e, lado, "Hand");
    var md = B(e, lado, "MiddleProximal") ?? m; var mi = B(e, lado, "LittleProximal") ?? m;
    var w = new[] { c.position, m.position, md.position, mi.position };
    for (int i = 0; i < w.Length; i++) w[i] = q.InverseTransformPoint(w[i]);
    return w;
  }
  static float ErroMax(Vector3[] a, Vector3[] b, float[] w = null, int[] so = null) {
    float m = 0;
    for (int i = 0; i < a.Length; i++) { if (w != null && w[i] <= 0f) continue; if (so != null && !so.Contains(i)) continue; m = Mathf.Max(m, (a[i] - b[i]).magnitude); }
    return m;
  }

  // ---------- biomecânica (porte do tools/animacao/biomecanica.py: só posições/eixos no mundo, repouso = T-pose do avatar real) ----------
  static readonly Dictionary<string, Vector2> LIMITES = new Dictionary<string, Vector2> {
    { "quadril_flex", new Vector2(-20, 125) }, { "quadril_abd", new Vector2(-25, 60) }, { "quadril_rot", new Vector2(-60, 60) },
    { "joelho_flex", new Vector2(0, 140) }, { "joelho_hiperext", new Vector2(0, 5) }, { "joelho_rot", new Vector2(-45, 45) },
    { "tornozelo", new Vector2(-20, 35) }, { "ombro_flex", new Vector2(-55, 180) }, { "ombro_abd", new Vector2(-30, 180) },
    { "cotovelo_flex", new Vector2(0, 145) }, { "punho", new Vector2(-80, 80) }, { "punho_lat", new Vector2(-30, 30) } };
  static string Base(string k) => k.StartsWith("Right_") || k.StartsWith("Left_") ? k.Substring(k.IndexOf('_') + 1) : k;
  static bool Fora(string k, float v) { var l = LIMITES[Base(k)]; return v < l.x - 0.5f || v > l.y + 0.5f; }
  class Bio {
    readonly Quaternion[] R0 = new Quaternion[(int)HumanBodyBones.LastBone]; Vector3 fwd0, right0, up0; readonly Dictionary<string, float> rest;
    static Vector3 P(Esq e, HumanBodyBones b) => e[b].position;
    static HumanBodyBones Peito(Esq e) => e[HumanBodyBones.UpperChest] != null ? HumanBodyBones.UpperChest : e[HumanBodyBones.Chest] != null ? HumanBodyBones.Chest : HumanBodyBones.Spine;
    public Bio(Esq e) {   // e na T-pose do avatar real
      for (int i = 0; i < R0.Length; i++) if (e.h[i] != null) R0[i] = e.h[i].rotation;
      var pesc = e[HumanBodyBones.Neck] ?? e[HumanBodyBones.Head] ?? e[Peito(e)];
      up0 = (pesc.position - P(e, HumanBodyBones.Hips)).normalized;
      right0 = P(e, HumanBodyBones.RightUpperLeg) - P(e, HumanBodyBones.LeftUpperLeg); right0 = (right0 - up0 * Vector3.Dot(right0, up0)).normalized;
      fwd0 = Vector3.Cross(up0, right0).normalized;
      if (Vector3.Dot(P(e, HumanBodyBones.RightToes) - P(e, HumanBodyBones.RightFoot), fwd0) < 0) { fwd0 = -fwd0; right0 = -right0; }
      rest = Bruto(e);
    }
    void Frame(Esq e, HumanBodyBones b, out Vector3 f, out Vector3 r, out Vector3 u) { var D = e[b].rotation * Quaternion.Inverse(R0[(int)b]); f = (D * fwd0).normalized; r = (D * right0).normalized; u = (D * up0).normalized; }
    static Vector3 Dir(Vector3 a, Vector3 b) => (b - a).normalized;
    static float Signed(Vector3 a, Vector3 b, Vector3 eixo) {
      a -= eixo * Vector3.Dot(a, eixo); b -= eixo * Vector3.Dot(b, eixo);
      if (a.magnitude < 1e-6f || b.magnitude < 1e-6f) return 0f; a.Normalize(); b.Normalize();
      return Mathf.Atan2(Vector3.Dot(Vector3.Cross(a, b), eixo), Vector3.Dot(a, b)) * Mathf.Rad2Deg;
    }
    static float Asin(float x) => Mathf.Asin(Mathf.Clamp(x, -1f, 1f)) * Mathf.Rad2Deg;
    static float Ang(Vector3 a, Vector3 b) => Vector3.Angle(a, b);
    Dictionary<string, float> Bruto(Esq e) {
      var m = new Dictionary<string, float>();
      Frame(e, HumanBodyBones.Hips, out var fp, out var rp, out var upp); Frame(e, Peito(e), out var fc, out var rc, out var upc);
      foreach (var l in LADOS) {
        float sg = l == "Right" ? 1f : -1f; var outv = l == "Right" ? rp : -rp;
        var t = Dir(P(e, Hb(l, "UpperLeg")), P(e, Hb(l, "LowerLeg")));
        float hf = Mathf.Atan2(Vector3.Dot(t, fp), -Vector3.Dot(t, upp));
        m[l + "_quadril_flex"] = hf * Mathf.Rad2Deg; m[l + "_quadril_abd"] = Asin(Vector3.Dot(t, outv));
        var s = Dir(P(e, Hb(l, "LowerLeg")), P(e, Hb(l, "Foot"))); var f = Dir(P(e, Hb(l, "Foot")), P(e, Hb(l, "Toes"))); float ang = Ang(t, s);
        var nl = ang > 15f ? Vector3.Cross(t, s) : Vector3.Cross(t, f); if (nl.magnitude < 1e-6f) nl = outv; nl.Normalize(); if (Vector3.Dot(nl, outv) < 0) nl = -nl;
        m[l + "_quadril_rot"] = Signed(outv, nl, t) * sg;
        var ft = fp * Mathf.Cos(hf) + upp * Mathf.Sin(hf); ft = (ft - t * Vector3.Dot(ft, t)).normalized;
        var dobra = s - t * Vector3.Dot(t, s);
        if (dobra.magnitude > 1e-6f) { dobra.Normalize(); float pf = Vector3.Dot(dobra, ft); m[l + "_joelho_flex"] = pf <= 0.25f ? ang : 0f; m[l + "_joelho_hiperext"] = pf > 0.25f ? ang : 0f; }
        else { m[l + "_joelho_flex"] = 0f; m[l + "_joelho_hiperext"] = 0f; }
        m[l + "_joelho_rot"] = Asin(Vector3.Dot(f, nl)) * sg;
        m[l + "_tornozelo"] = Ang(s, f);
        var outc = l == "Right" ? rc : -rc; var a = Dir(P(e, Hb(l, "UpperArm")), P(e, Hb(l, "LowerArm")));
        m[l + "_ombro_flex"] = Mathf.Atan2(Vector3.Dot(a, fc), -Vector3.Dot(a, upc)) * Mathf.Rad2Deg; m[l + "_ombro_abd"] = Asin(Vector3.Dot(a, outc));
        var fr = Dir(P(e, Hb(l, "LowerArm")), P(e, Hb(l, "Hand"))); m[l + "_cotovelo_flex"] = Ang(a, fr);
        Frame(e, Hb(l, "LowerArm"), out var ffa, out var rfa, out _);
        var md = e[Hb(l, "MiddleProximal")]; var hd = md != null ? Dir(P(e, Hb(l, "Hand")), md.position) : fr; float angp = Ang(fr, hd);
        var db = hd - fr * Vector3.Dot(fr, hd);
        if (db.magnitude > 1e-6f) { db.Normalize(); m[l + "_punho"] = angp * Vector3.Dot(db, ffa); m[l + "_punho_lat"] = angp * Vector3.Dot(db, rfa) * sg; }
        else { m[l + "_punho"] = 0f; m[l + "_punho_lat"] = 0f; }
      }
      return m;
    }
    static HumanBodyBones Hb(string lado, string parte) => (HumanBodyBones)System.Enum.Parse(typeof(HumanBodyBones), lado + parte);
    public Dictionary<string, float> Medir(Esq e) {
      var b = Bruto(e); var m = new Dictionary<string, float>();
      foreach (var kv in b) {
        string k = kv.Key, bs = Base(k); float v = kv.Value;
        if (bs == "tornozelo") m[k] = -(v - rest[k]);
        else if (bs == "punho" || bs == "punho_lat" || bs == "joelho_rot") m[k] = v - rest[k];
        else if (bs == "joelho_flex" || bs == "cotovelo_flex") m[k] = Mathf.Max(0f, v - rest[k]);
        else m[k] = v;
      }
      return m;
    }
  }
  static Bio BIO;

  // ---------- medidas do ciclo ----------
  class Ciclo { public string nome; public Vector3[] te, td, quad, xe, xd; public Vector3[][] pe, pd, me, md; public float[] t; public Dictionary<string, float>[] bio; }
  static Vector3 FWD = Vector3.forward;
  static Vector3 Hor(Vector3 v) { v.y = 0; return v; }
  static Ciclo Novo(string nome, int N) => new Ciclo { nome = nome, te = new Vector3[N + 1], td = new Vector3[N + 1], quad = new Vector3[N + 1], xe = new Vector3[N + 1], xd = new Vector3[N + 1],
    pe = new Vector3[N + 1][], pd = new Vector3[N + 1][], me = new Vector3[N + 1][], md = new Vector3[N + 1][], t = new float[N + 1], bio = new Dictionary<string, float>[N + 1] };
  static int MinApoio => Mathf.Max(6, Mathf.RoundToInt(0.05f * FPS));
  static List<(int i0, int j, bool ponta)> Apoios(Ciclo c, int k, int n) {
    var a = k == 0 ? c.te : c.td; var x = k == 0 ? c.xe : c.xd; var r = new List<(int, int, bool)>();
    foreach (var b in new[] { a, x }) { if (r.Count > 0) break;
      var y = Enumerable.Range(0, n).Select(i => b[i].y).ToArray(); float mn = y.Min();
      int voltas = LACO ? 2 : 1; var ap = new bool[voltas * n]; for (int i = 0; i < voltas * n; i++) ap[i] = y[i % n] <= mn + 0.006f;
      int i0 = 0;
      while (i0 < voltas * n) {
        if (!ap[i0]) { i0++; continue; }
        int j = i0; while (j < voltas * n && ap[j]) j++;
        if (i0 > 0 && j < voltas * n && j - i0 >= MinApoio && i0 < n) r.Add((i0, j, b == x));
        i0 = j;
      } }
    return r;
  }
  static string Medir(Ciclo c, out float cE, out float cD, out float dsMax, out float hq) {
    var sb = new StringBuilder(); cE = cD = 0; dsMax = 0; hq = c.quad.Take(NC).Average(v => v.y);
    for (int k = 0; k < 2; k++) {
      var a = k == 0 ? c.te : c.td; int n = NC;
      var u = Enumerable.Range(0, n).Select(i => Vector3.Dot(Hor(a[i] - c.quad[i]), FWD)).ToArray();
      float cen = (u.Max() + u.Min()) / 2, amp = u.Max() - u.Min(); if (k == 0) cE = cen; else cD = cen;
      var ds = new List<string>();
      if (LACO) foreach (var (i0, j, ponta) in Apoios(c, k, n)) {
        var b = ponta ? (k == 0 ? c.xe : c.xd) : a;
        float u0 = Vector3.Dot(Hor(b[i0 % n]), FWD), u1 = Vector3.Dot(Hor(b[(j - 1) % n]), FWD);
        float d = (u1 - u0) + V * (j - 1 - i0) / FPS; dsMax = Mathf.Max(dsMax, Mathf.Abs(d)); ds.Add($"{d * 100:+0.0;-0.0} cm ({(j - i0)} q{(ponta ? ", ponta" : "")})");
      }
      sb.Append($"   {c.nome} pé {(k == 0 ? "esq" : "dir")}: centro do vaivém {F(cen)} m, amplitude {amp:0.000} m" + (LACO ? $"; deslize por apoio a {V:0.00} m/s: {(ds.Count > 0 ? string.Join(", ", ds) : "nenhum apoio achado")}" : "") + "\n");
      if (LACO && ds.Count == 0) dsMax = 9f;
    }
    sb.Append($"   {c.nome} quadril: altura média {hq:0.000} m");
    return sb.ToString();
  }
  static float VelocidadeNatural(Ciclo c, int n) {
    float soma = 0; int q = 0;
    for (int k = 0; k < 2; k++) foreach (var (i0, j, ponta) in Apoios(c, k, n)) {
      var b = ponta ? (k == 0 ? c.xe : c.xd) : (k == 0 ? c.te : c.td);
      float u0 = Vector3.Dot(Hor(b[i0 % n] - c.quad[i0 % n]), FWD), u1 = Vector3.Dot(Hor(b[(j - 1) % n] - c.quad[(j - 1) % n]), FWD);
      soma += -(u1 - u0) / ((j - 1 - i0) / FPS); q++;
    }
    return q > 0 ? soma / q : 0f;
  }
  // erro máximo nos quadros medidos (laço: sem o último, que no jogo é o primeiro)
  static float ErroCiclo(Ciclo c, Ciclo r, bool maos, int[] so = null) {
    var w = maos ? null : joelhoLivre ? W_PERNA_SEMJOELHO : null;
    float m = 0; for (int i = 0; i < NC; i++) m = Mathf.Max(m, maos ? Mathf.Max(ErroMax(c.me[i], r.me[i]), ErroMax(c.md[i], r.md[i])) : Mathf.Max(ErroMax(c.pe[i], r.pe[i], w, so), ErroMax(c.pd[i], r.pd[i], w, so)));
    return m;
  }
  static readonly int[] CONTATO = { 1, 4 };   // tornozelo e ponta

  // ---------- tocar um clipe humanoide no avatar (igual ao jogo: PlayableGraph, sem Foot IK) ----------
  static Ciclo Tocar(string nome, Esq e, AnimationClip clip, int N, bool comBio) {
    var an = e.go.GetComponent<Animator>(); an.applyRootMotion = false; an.enabled = true;
    var g = PlayableGraph.Create("t17_" + nome); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
    var o = AnimationPlayableOutput.Create(g, "a", an); var cp = AnimationClipPlayable.Create(g, clip);
    cp.SetApplyFootIK(false); cp.SetApplyPlayableIK(false); o.SetSourcePlayable(cp); g.Play();
    var c = Novo(nome, N);
    for (int i = 0; i <= N; i++) {
      float t = Mathf.Min(i / FPS, clip.length); cp.SetTime(t); cp.SetTime(t); g.Evaluate(0f);
      Gravar(c, e, i, t, comBio);
    }
    g.Destroy();
    bool mexeu = c.te.Take(N).Max(v => (v - c.te[0]).magnitude) > 0.02f || c.pe.Take(N).Max(p => ErroMax(p, c.pe[0])) > 0.02f;
    if (!mexeu) {
      for (int i = 0; i <= N; i++) { float t = Mathf.Min(i / FPS, clip.length); clip.SampleAnimation(e.go, t); Gravar(c, e, i, t, comBio); }
      c.nome += "(SampleAnimation)";
    }
    return c;
  }
  static void Gravar(Ciclo c, Esq e, int i, float t, bool comBio) {
    c.t[i] = t; c.te[i] = e[HumanBodyBones.LeftFoot].position - e.raiz.position; c.td[i] = e[HumanBodyBones.RightFoot].position - e.raiz.position;
    c.quad[i] = e[HumanBodyBones.Hips].position - e.raiz.position; c.pe[i] = Pontos(e, "Left"); c.pd[i] = Pontos(e, "Right");
    c.me[i] = PontosMao(e, "Left"); c.md[i] = PontosMao(e, "Right");
    c.xe[i] = e[HumanBodyBones.LeftToes].position - e.raiz.position; c.xd[i] = e[HumanBodyBones.RightToes].position - e.raiz.position;
    if (comBio && BIO != null) c.bio[i] = BIO.Medir(e);
  }
  // tira a deriva do ciclo (laço): posições absolutas menos (deslocamento do ciclo)·i/N — o clipe do jogo fica no lugar
  static void TirarDeriva(Ciclo c, Vector3 der, int N) {
    for (int i = 0; i <= N; i++) { var d = der * ((float)i / N); c.quad[i] -= d; c.te[i] -= d; c.td[i] -= d; c.xe[i] -= d; c.xd[i] -= d; }
  }

  static string AttrMusculo(string mn) {
    var p = mn.Split(' ');
    if (p.Length >= 3 && (p[0] == "Left" || p[0] == "Right") && DEDOS.Contains(p[1])) return p[0] + "Hand." + p[1] + "." + string.Join(" ", p.Skip(2));
    return mn;
  }

  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "T17_GERADOR=ERRO Play/compilando: nada feito";
    Directory.CreateDirectory(PASTA); LOG.Clear(); FWD = Vector3.forward; V = 0f; joelhoLivre = false; BIO = null;
    Scene cena = default; bool temCena = false; string fim;
    try {
      fim = Gerar(ref cena, ref temCena);
    } catch (System.Exception ex) { fim = (MODO == "medir" ? "T17_DIAG=ERRO" : "T17_GERADOR=ERRO") + " exceção " + ex; }
    finally {
      if (temCena) EditorSceneManager.ClosePreviewScene(cena);
      if (AssetDatabase.IsValidFolder(TMP_DIR)) AssetDatabase.DeleteAsset(TMP_DIR);
    }
    if (AssetDatabase.IsValidFolder(TMP_DIR)) fim += " | AVISO: " + TMP_DIR + " não foi apagada";
    L(fim);
    File.WriteAllText(PASTA + (MODO == "medir" ? "diag_" : "gerador_") + NOME + ".txt", LOG.ToString());
    return fim;
  }

  static string Gerar(ref Scene cena, ref bool temCena) {
    string ERR = MODO == "medir" ? "T17_DIAG=ERRO " : "T17_GERADOR=ERRO ";
    L($"t17 rodada12 {MODO} {NOME} ({FBX}) {System.DateTime.Now:dd/MM HH:mm:ss}");
    var antigo = AssetDatabase.LoadAssetAtPath<AnimationClip>(ANIM); if (antigo == null) return ERR + "sem " + ANIM;
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB); if (prefab == null) return ERR + "sem " + PREFAB;
    var avReal = prefab.GetComponent<Animator>() != null ? prefab.GetComponent<Animator>().avatar : null;
    if (avReal == null || !avReal.isHuman) return ERR + "avatar do EsqueletoAvatar.prefab inválido";
    if (AssetDatabase.LoadAssetAtPath<GameObject>(FBX) == null) return ERR + "sem " + FBX;
    L($"avatar REAL: {avReal.name} ({AssetDatabase.GetAssetPath(avReal)}) no {PREFAB}");
    var hdReal = avReal.humanDescription;
    var mapa = hdReal.human.ToDictionary(x => x.humanName, x => x.boneName);
    var cfg = AnimationUtility.GetAnimationClipSettings(antigo);
    LACO = cfg.loopTime;
    L($"clipe atual: laço={LACO}, loop pose={cfg.loopBlend}, raiz assada na pose: giro={cfg.loopBlendOrientation} Y={cfg.loopBlendPositionY} XZ={cfg.loopBlendPositionXZ}");

    // 1) cópia generic do FBX
    if (AssetDatabase.IsValidFolder(TMP_DIR)) AssetDatabase.DeleteAsset(TMP_DIR);
    AssetDatabase.CreateFolder(TMP_PAI, "t17_tmp_" + NOME);
    if (!AssetDatabase.CopyAsset(FBX, TMP)) return ERR + "não copiou o FBX";
    var mi = (ModelImporter)AssetImporter.GetAtPath(TMP);
    mi.animationType = ModelImporterAnimationType.Generic; mi.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
    mi.importAnimation = true; mi.resampleCurves = true; mi.animationCompression = ModelImporterAnimationCompression.Off;
    mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.clipAnimations = new ModelImporterClipAnimation[0];
    mi.SaveAndReimport();
    var srcModelo = AssetDatabase.LoadAssetAtPath<GameObject>(TMP);
    var srcClip = AssetDatabase.LoadAllAssetsAtPath(TMP).OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview__"));
    if (srcModelo == null || srcClip == null) return ERR + "cópia generic sem modelo/clipe";
    FPS = Mathf.Round(antigo.frameRate > 1f ? antigo.frameRate : srcClip.frameRate > 1f ? srcClip.frameRate : 60f);
    int N = Mathf.RoundToInt(srcClip.length * FPS); NC = LACO ? N : N + 1;
    L($"FBX generic: clipe '{srcClip.name}' {srcClip.length:0.0000} s = {N} quadros a {FPS:0}/s; clipe atual {antigo.length:0.0000} s; quadros medidos {NC}{(LACO ? " (laço: o último = o primeiro no jogo)" : "")}");
    if (Mathf.Abs(antigo.length - N / FPS) > 0.6f / FPS) return ERR + "duração diferente do clipe atual";

    cena = EditorSceneManager.NewPreviewScene(); temCena = true;
    var src = new Esq(Object.Instantiate(srcModelo), mapa); SceneManager.MoveGameObjectToScene(src.go, cena);
    var tgt = new Esq((GameObject)Object.Instantiate(prefab), mapa); SceneManager.MoveGameObjectToScene(tgt.go, cena);
    var chk = new Esq((GameObject)Object.Instantiate(prefab), mapa); SceneManager.MoveGameObjectToScene(chk.go, cena);
    foreach (var e in new[] { src, tgt, chk }) { e.raiz.position = Vector3.zero; e.raiz.rotation = Quaternion.identity; e.raiz.localScale = Vector3.one; }
    for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
      if (tgt.h[i] != null && src.h[i] == null && i <= (int)HumanBodyBones.RightToes) return ERR + "osso do corpo ausente no FBX: " + tgt.h[i].name;

    var tpose = hdReal.skeleton.GroupBy(s => s.name).ToDictionary(gp => gp.Key, gp => gp.First());
    System.Action<Esq> TPose = e => { foreach (var kv in e.por) if (kv.Value != e.raiz && tpose.ContainsKey(kv.Key)) { var s = tpose[kv.Key]; kv.Value.localPosition = s.position; kv.Value.localRotation = s.rotation; kv.Value.localScale = s.scale; } };
    TPose(tgt); TPose(chk);
    BIO = new Bio(chk);

    srcClip.SampleAnimation(src.go, 0f);
    float dComp = 0; string piorComp = "";
    for (int i = 0; i <= (int)HumanBodyBones.RightToes; i++) {
      var a = src.h[i]; var b = tgt.h[i]; if (a == null || b == null || i == (int)HumanBodyBones.Hips) continue;
      float d = Mathf.Abs(a.localPosition.magnitude - b.localPosition.magnitude); if (d > dComp) { dComp = d; piorComp = b.name; }
    }
    L($"esqueleto FBX × avatar real (quadro 0): maior diferença de comprimento de osso {dComp * 1000:0.00} mm ({piorComp})");

    var avFbx = AssetDatabase.LoadAllAssetsAtPath(FBX).OfType<Avatar>().FirstOrDefault();

    // 2) quadro a quadro: Blender → esqueleto real (cópia das rotações) → músculos
    bool rr = src.por.ContainsKey("Root") && tgt.por.ContainsKey("Root");
    var srcRoot = rr ? src.por["Root"] : src.raiz; var tgtRoot = rr ? tgt.por["Root"] : tgt.raiz;
    var ordem = tgt.por.Values.Where(t => t != tgt.raiz).OrderBy(t => Prof(t)).ToList();
    System.Action<int> Copiar = i => {
      float t = Mathf.Min(i / FPS, srcClip.length); srcClip.SampleAnimation(src.go, t); TPose(tgt);
      foreach (var tt in ordem) { Transform s; if (tt.name != "Root" && src.por.TryGetValue(tt.name, out s) && s != src.raiz) tt.localRotation = s.localRotation; }
      var rc = tgtRoot.rotation * Quaternion.Inverse(srcRoot.rotation);
      var sh = src[HumanBodyBones.Hips]; var th = tgt[HumanBodyBones.Hips];
      th.position = tgtRoot.position + rc * (sh.position - srcRoot.position); th.rotation = rc * sh.rotation;
    };
    // 2a) a cópia só-rotação bate com o Blender? (não bate = osso com translação animada no FBX → alvo = o pé do Blender, joelho livre)
    float errCopia = 0; var transl = new Dictionary<string, float>();
    for (int i = 0; i <= N; i++) {
      Copiar(i);
      errCopia = Mathf.Max(errCopia, Mathf.Max(ErroMax(Pontos(tgt, "Left"), Pontos(src, "Left")), ErroMax(Pontos(tgt, "Right"), Pontos(src, "Right"))));
      for (int b = 0; b <= (int)HumanBodyBones.RightToes; b++) {
        var sb2 = src.h[b]; if (sb2 == null || b == (int)HumanBodyBones.Hips || !tpose.ContainsKey(sb2.name)) continue;
        float d = (sb2.localPosition - tpose[sb2.name].position).magnitude; if (d > 0.002f) transl[sb2.name] = Mathf.Max(transl.TryGetValue(sb2.name, out var v0) ? v0 : 0f, d);
      }
    }
    joelhoLivre = errCopia > 0.002f;
    L($"cópia só-rotação Blender → esqueleto real: diferença máx. dos pontos da perna {errCopia * 1000:0.00} mm" +
      (transl.Count > 0 ? $"; ossos com TRANSLAÇÃO animada no FBX (o humanoide não tem): {string.Join(", ", transl.Select(kv => $"{kv.Key} até {kv.Value * 1000:0} mm"))}" : "") +
      (joelhoLivre ? " → alvo das pernas = o PÉ do Blender (tornozelo, ponta, orientação), joelho livre, músculos das pernas em ±1" : ""));

    var hph = new HumanPoseHandler(avReal, tgt.raiz); var hpc = new HumanPoseHandler(avReal, chk.raiz);
    var mus = new float[N + 1][]; var bpos = new Vector3[N + 1]; var brot = new Quaternion[N + 1];
    var alvoE = new Vector3[N + 1][]; var alvoD = new Vector3[N + 1][]; var alvoME = new Vector3[N + 1][]; var alvoMD = new Vector3[N + 1][];
    var alvoQP = new Vector3[N + 1]; var alvoQR = new Quaternion[N + 1];
    var bl = Novo("BLENDER (FBX generic)", N);
    for (int i = 0; i <= N; i++) {
      Copiar(i); float t = Mathf.Min(i / FPS, srcClip.length);
      var th = tgt[HumanBodyBones.Hips];
      alvoE[i] = joelhoLivre ? Pontos(src, "Left") : Pontos(tgt, "Left"); alvoD[i] = joelhoLivre ? Pontos(src, "Right") : Pontos(tgt, "Right");
      alvoME[i] = PontosMao(tgt, "Left"); alvoMD[i] = PontosMao(tgt, "Right"); alvoQP[i] = th.position; alvoQR[i] = th.rotation;
      Gravar(bl, tgt, i, t, true);   // pose do Blender no esqueleto real (biomecânica: as rotações aprovadas)
      if (joelhoLivre) { bl.pe[i] = alvoE[i]; bl.pd[i] = alvoD[i]; bl.te[i] = src[HumanBodyBones.LeftFoot].position; bl.td[i] = src[HumanBodyBones.RightFoot].position; bl.xe[i] = src[HumanBodyBones.LeftToes].position; bl.xd[i] = src[HumanBodyBones.RightToes].position; }
      var hp = new HumanPose(); hph.GetHumanPose(ref hp);
      mus[i] = hp.muscles; bpos[i] = hp.bodyPosition; brot[i] = hp.bodyRotation;
    }
    // deriva do ciclo (laço): o Blender anda, o clipe do jogo fica no lugar (raiz assada + loop pose, como o antigo)
    var deriva = LACO ? bl.quad[N] - bl.quad[0] : Vector3.zero;
    if (LACO) {
      L($"deriva do ciclo no Blender (quadril do último − do primeiro quadro): {deriva.ToString("F3")} m ({deriva.magnitude:0.000} m) → tirada linearmente: o clipe fica no lugar");
      TirarDeriva(bl, deriva, N);
      for (int i = 0; i <= N; i++) alvoQP[i] -= deriva * ((float)i / N);
      float cosP = Mathf.Max(ErroMax(alvoE[N], alvoE[0]), ErroMax(alvoD[N], alvoD[0])), cosM = Mathf.Max(ErroMax(alvoME[N], alvoME[0]), ErroMax(alvoMD[N], alvoMD[0]));
      L($"costura do laço no Blender (último × primeiro quadro, referencial do quadril): pernas {cosP * 1000:0.0} mm, mãos {cosM * 1000:0.0} mm — no jogo o último quadro = o primeiro (fica fora das medidas)");
    }
    int nC = LACO ? N : N + 1;
    if (LACO) {
      Vector3 vel = Vector3.zero;
      foreach (var b in new[] { bl.te, bl.xe, bl.td, bl.xd }) { if (vel.sqrMagnitude > 1e-8f) break;
        var y = b.Take(N).Select(v => v.y).ToArray(); float mn = y.Min();
        for (int i = 0; i < N; i++) if (y[i] <= mn + 0.006f && y[(i + 1) % N] <= mn + 0.006f) vel += Hor(b[(i + 1) % N] - b[i]); }
      if (vel.sqrMagnitude > 1e-8f) FWD = -vel.normalized;
      V = VelocidadeNatural(bl, N);
      L($"frente do ciclo (mundo do Unity, sem a deriva): {FWD}; velocidade natural do ciclo no Blender (pé apoiado × quadril): {V:0.000} m/s");
    }
    float cEb, cDb, dsb, hqb; L(Medir(bl, out cEb, out cDb, out dsb, out hqb));

    // 3) o clipe ATUAL no avatar real e no avatar do FBX (diagnóstico; o modo "medir" para aqui)
    TPose(chk); var ca = Tocar("ATUAL no avatar real", chk, antigo, N, false);
    float cEa, cDa, dsa, hqa; L(Medir(ca, out cEa, out cDa, out dsa, out hqa));
    float eAp = ErroCiclo(ca, bl, false), eAm = ErroCiclo(ca, bl, true);
    L($"   ATUAL no avatar real × Blender: pernas {eAp * 1000:0.0} mm, mãos {eAm * 1000:0.0} mm (referencial do quadril)");
    float eFp = -1, eFm = -1;
    if (avFbx != null) {
      var fbxModelo = AssetDatabase.LoadAssetAtPath<GameObject>(FBX);
      var fe = new Esq(Object.Instantiate(fbxModelo), avFbx.humanDescription.human.ToDictionary(x => x.humanName, x => x.boneName));
      SceneManager.MoveGameObjectToScene(fe.go, cena); fe.raiz.position = Vector3.zero; fe.raiz.rotation = Quaternion.identity;
      var an = fe.go.GetComponent<Animator>(); if (an == null) an = fe.go.AddComponent<Animator>(); an.avatar = avFbx;
      var cf = Tocar("ATUAL no avatar do FBX", fe, antigo, N, false); float a1, a2, a3, a4; L(Medir(cf, out a1, out a2, out a3, out a4));
      eFp = ErroCiclo(cf, bl, false); eFm = ErroCiclo(cf, bl, true);
      L($"   ATUAL no avatar do FBX × Blender: pernas {eFp * 1000:0.0} mm, mãos {eFm * 1000:0.0} mm");
    }
    if (MODO == "medir") {
      hph.Dispose(); hpc.Dispose();
      bool def = Mathf.Max(eAp, eAm) > TOL_ERRO && (eFp < 0 || Mathf.Max(eAp, eAm) > Mathf.Max(eFp, eFm) + 0.005f);
      return $"T17_DIAG={(def ? "DEFEITO" : "OK")} {NOME}: no avatar real × Blender pernas {eAp * 1000:0} mm, mãos {eAm * 1000:0} mm; no avatar do FBX {eFp * 1000:0}/{eFm * 1000:0} mm" +
             (LACO ? $"; centros real {F(cEa)}/{F(cDa)} × Blender {F(cEb)}/{F(cDb)}; deslize real {dsa * 100:0.0} cm × Blender {dsb * 100:0.0} cm" : "");
    }

    // 4) ajuste fino: corpo (quadril no lugar do Blender sem deriva) + 8 músculos de cada perna + 9 de cada braço; correção de cada volta =
    //    (pose do SetHumanPose − clipe tocado), sem acumular o que o humanoide não alcança
    var idx = LADOS.ToDictionary(l => l, l => MUSC_PERNA.Select(m => System.Array.IndexOf(HumanTrait.MuscleName, l + " " + m)).ToArray());
    var idxB = LADOS.ToDictionary(l => l, l => MUSC_BRACO.Select(m => System.Array.IndexOf(HumanTrait.MuscleName, l + " " + m)).ToArray());
    if (idx.Values.Any(a => a.Any(x => x < 0))) return ERR + "nome de músculo da perna não achado";
    if (idxB.Values.Any(a => a.Any(x => x < 0))) return ERR + "nome de músculo do braço não achado";
    var wP = joelhoLivre ? W_PERNA_SEMJOELHO : W_PERNA;
    var corrE = new Vector3[N + 1][]; var corrD = new Vector3[N + 1][]; var corrME = new Vector3[N + 1][]; var corrMD = new Vector3[N + 1][]; var corrQ = new Vector3[N + 1];
    var spE = new Vector3[N + 1][]; var spD = new Vector3[N + 1][]; var spME = new Vector3[N + 1][]; var spMD = new Vector3[N + 1][]; var spQ = new Vector3[N + 1];
    for (int i = 0; i <= N; i++) { corrE[i] = new Vector3[6]; corrD[i] = new Vector3[6]; corrME[i] = new Vector3[4]; corrMD[i] = new Vector3[4]; }
    AnimationClip novo = null; Ciclo cn = null; float errMax = 0, alcP = 0, alcC = 0, alcM = 0;
    for (int volta = 0; volta < 4; volta++) {
      float errSet = 0;
      for (int i = 0; i <= N; i++) {
        var aE = alvoE[i].Select((p, k) => p + corrE[i][k]).ToArray(); var aD = alvoD[i].Select((p, k) => p + corrD[i][k]).ToArray();
        var aME = alvoME[i].Select((p, k) => p + corrME[i][k]).ToArray(); var aMD = alvoMD[i].Select((p, k) => p + corrMD[i][k]).ToArray();
        AjustarCorpo(hpc, chk, ref bpos[i], ref brot[i], mus[i], alvoQP[i] + corrQ[i], alvoQR[i]);
        Ajustar(hpc, chk, bpos[i], brot[i], mus[i], idx["Left"], e => Pontos(e, "Left"), aE, wP, joelhoLivre);
        Ajustar(hpc, chk, bpos[i], brot[i], mus[i], idx["Right"], e => Pontos(e, "Right"), aD, wP, joelhoLivre);
        Ajustar(hpc, chk, bpos[i], brot[i], mus[i], idxB["Left"], e => PontosMao(e, "Left"), aME, W_MAO, false);
        Ajustar(hpc, chk, bpos[i], brot[i], mus[i], idxB["Right"], e => PontosMao(e, "Right"), aMD, W_MAO, false);
        AjustarCorpo(hpc, chk, ref bpos[i], ref brot[i], mus[i], alvoQP[i] + corrQ[i], alvoQR[i]);
        spE[i] = Pontos(chk, "Left"); spD[i] = Pontos(chk, "Right"); spME[i] = PontosMao(chk, "Left"); spMD[i] = PontosMao(chk, "Right"); spQ[i] = chk[HumanBodyBones.Hips].position;
        if (i < nC) errSet = Mathf.Max(errSet, Mathf.Max(ErroMax(spE[i], aE, wP), ErroMax(spD[i], aD, wP)));
      }
      if (volta == 0) {   // o que o humanoide ALCANÇA da pose do Blender (sem correção)
        for (int i = 0; i < nC; i++) {
          alcP = Mathf.Max(alcP, Mathf.Max(ErroMax(spE[i], alvoE[i], wP), ErroMax(spD[i], alvoD[i], wP)));
          alcC = Mathf.Max(alcC, Mathf.Max(ErroMax(spE[i], alvoE[i], null, CONTATO), ErroMax(spD[i], alvoD[i], null, CONTATO)));
          alcM = Mathf.Max(alcM, Mathf.Max(ErroMax(spME[i], alvoME[i]), ErroMax(spMD[i], alvoMD[i])));
        }
        L($"alcance do humanoide (SetHumanPose × Blender, volta 0): pernas {alcP * 1000:0.0} mm (contato {alcC * 1000:0.0} mm), mãos {alcM * 1000:0.0} mm");
      }
      novo = MontarClipe(antigo, N, mus, bpos, brot);
      TPose(chk); cn = Tocar("NOVO volta" + volta, chk, novo, N, false);
      errMax = 0;
      for (int i = 0; i <= N; i++) {
        if (i < nC) errMax = Mathf.Max(errMax, Mathf.Max(ErroMax(cn.pe[i], alvoE[i], wP), ErroMax(cn.pd[i], alvoD[i], wP)));
        for (int k = 0; k < 6; k++) { corrE[i][k] = spE[i][k] - cn.pe[i][k]; corrD[i][k] = spD[i][k] - cn.pd[i][k]; }
        for (int k = 0; k < 4; k++) { corrME[i][k] = spME[i][k] - cn.me[i][k]; corrMD[i][k] = spMD[i][k] - cn.md[i][k]; }
        corrQ[i] = spQ[i] - cn.quad[i];
      }
      L($"volta {volta}: erro dos pontos da perna (SetHumanPose × alvo corrigido) {errSet * 1000:0.0} mm; no clipe tocado × Blender {errMax * 1000:0.0} mm");
      if (errMax <= 0.002f) break;
    }
    hph.Dispose(); hpc.Dispose();
    TPose(chk); cn = Tocar("NOVO", chk, novo, N, true);

    float cEn, cDn, dsn, hqn; L(Medir(cn, out cEn, out cDn, out dsn, out hqn));
    float errQ = 0; for (int i = 0; i < nC; i++) errQ = Mathf.Max(errQ, (cn.quad[i] - bl.quad[i]).magnitude);
    float errMao = ErroCiclo(cn, bl, true), errP = ErroCiclo(cn, bl, false), errC = ErroCiclo(cn, bl, false, CONTATO);
    float errJ = 0; if (joelhoLivre) for (int i = 0; i < nC; i++) errJ = Mathf.Max(errJ, Mathf.Max((cn.pe[i][0] - bl.pe[i][0]).magnitude, (cn.pd[i][0] - bl.pd[i][0]).magnitude));
    L($"NOVO: pernas × Blender {errP * 1000:0.0} mm (contato tornozelo/ponta {errC * 1000:0.0} mm{(joelhoLivre ? $"; joelho livre, fora do portão: {errJ * 1000:0.0} mm" : "")}); mãos {errMao * 1000:0.0} mm (antes {eAm * 1000:0.0}); quadril × Blender{(LACO ? " sem a deriva" : "")} {errQ * 1000:0.0} mm; músculos fora de ±1: {mus.SelectMany(m => m).Count(v => Mathf.Abs(v) > 1f)}");
    MaioresMudancas(antigo, novo);

    // biomecânica do clipe NOVO tocado no avatar real × limites (e × o Blender aprovado, se ele mesmo estiver fora)
    var bioPior = new Dictionary<string, (float v, int q)>(); var bioFalhas = new List<string>(); int bioFora = 0;
    for (int i = 0; i < nC; i++) {
      if (cn.bio[i] == null) continue;
      foreach (var kv in cn.bio[i]) {
        if (!bioPior.ContainsKey(kv.Key) || Mathf.Abs(kv.Value) > Mathf.Abs(bioPior[kv.Key].v)) bioPior[kv.Key] = (kv.Value, i);
        if (!Fora(kv.Key, kv.Value)) continue;
        float vb = bl.bio[i] != null && bl.bio[i].TryGetValue(kv.Key, out var x) ? x : float.NaN;
        bool blFora = !float.IsNaN(vb) && Fora(kv.Key, vb);
        if (!blFora || Mathf.Abs(kv.Value - vb) > 3f) { bioFora++; if (bioFalhas.Count < 8) bioFalhas.Add($"{kv.Key} {kv.Value:+0;-0}° q{i} (limite {LIMITES[Base(kv.Key)].x:0}…{LIMITES[Base(kv.Key)].y:0}; Blender {vb:+0;-0}°)"); }
      }
    }
    L($"BIOMECÂNICA (clipe novo no avatar real, {nC} quadros): {(bioFora == 0 ? "nenhuma junta fora" : $"{bioFora} fora: {string.Join("; ", bioFalhas)}")}; pior de cada: " +
      string.Join(", ", bioPior.OrderBy(k => k.Key).Select(kv => $"{kv.Key} {kv.Value.v:+0;-0}°")));

    // 5) portões
    var falhas = new List<string>();
    float tolP = Mathf.Max(TOL_ERRO, alcP + FOLGA_ALC), tolM = Mathf.Max(TOL_MAO, alcM + FOLGA_ALC);
    if (errC > TOL_ERRO) falhas.Add($"contato (tornozelo/ponta) {errC * 1000:0.0} mm > {TOL_ERRO * 1000} mm");
    if (alcP > TETO) falhas.Add($"o humanoide não alcança a pose do Blender: {alcP * 1000:0.0} mm > {TETO * 1000} mm (pose a rever no Blender)");
    if (errP > tolP) falhas.Add($"pernas {errP * 1000:0.0} mm > {tolP * 1000:0.0} mm");
    if (alcM > TETO) falhas.Add($"o humanoide não alcança as mãos do Blender: {alcM * 1000:0.0} mm > {TETO * 1000} mm");
    if (errMao > tolM) falhas.Add($"mãos {errMao * 1000:0.0} mm > {tolM * 1000:0.0} mm");
    if (errQ > TOL_QUADRIL) falhas.Add($"quadril {errQ * 1000:0.0} mm > {TOL_QUADRIL * 1000} mm");
    if (bioFora > 0) falhas.Add($"biomecânica: {bioFora} junta(s)×quadro fora do limite");
    float tolDs = Mathf.Max(TOL_DESLIZE, dsb + 0.003f);
    if (LACO) {
      if (Mathf.Abs(cEn - cEb) > TOL_CENTRO || Mathf.Abs(cDn - cDb) > TOL_CENTRO) falhas.Add($"centros {F(cEn)}/{F(cDn)} × Blender {F(cEb)}/{F(cDb)}");
      if (dsn > tolDs) falhas.Add($"deslize {dsn * 100:0.0} cm > {tolDs * 100:0.0} cm (Blender {dsb * 100:0.0} cm)");
      if (Mathf.Abs(hqn - hqb) > TOL_QUADRIL) falhas.Add($"altura do quadril {hqn:0.000} × {hqb:0.000} m");
    }
    L($"portões: contato ≤ {TOL_ERRO * 1000:0} mm; pernas ≤ {tolP * 1000:0.0} mm; mãos ≤ {tolM * 1000:0.0} mm; quadril ≤ {TOL_QUADRIL * 1000:0} mm; alcance ≤ {TETO * 1000:0} mm" + (LACO ? $"; centros ≤ {TOL_CENTRO * 1000:0} mm; deslize ≤ {tolDs * 100:0.0} cm" : ""));
    if (falhas.Count > 0) return "T17_GERADOR=ERRO portões: " + string.Join("; ", falhas) + " (nada gravado)";

    // 6) grava no MESMO asset (GUID igual) e confere o que ficou no disco
    novo.name = NOME; EditorUtility.CopySerialized(novo, antigo); antigo.name = NOME;
    EditorUtility.SetDirty(antigo); AssetDatabase.SaveAssets(); AssetDatabase.ImportAsset(ANIM, ImportAssetOptions.ForceSynchronousImport);
    var gravado = AssetDatabase.LoadAssetAtPath<AnimationClip>(ANIM);
    TPose(chk); var cg = Tocar("GRAVADO", chk, gravado, N, false); float g1, g2, g3, g4; L(Medir(cg, out g1, out g2, out g3, out g4));
    float eg = ErroCiclo(cg, bl, false), egc = ErroCiclo(cg, bl, false, CONTATO);
    if (eg > tolP + 0.001f || egc > TOL_ERRO || (LACO && (Mathf.Abs(g1 - cEb) > TOL_CENTRO || Mathf.Abs(g2 - cDb) > TOL_CENTRO || g3 > tolDs))) return "T17_GERADOR=ERRO o asset gravado não confere (desfazer!)";
    return $"T17_GERADOR=OK {NOME}.anim regerado no avatar {avReal.name}: pernas × Blender {eg * 1000:0.0} mm (contato {egc * 1000:0.0}; antes {eAp * 1000:0.0}), mãos {errMao * 1000:0.0} mm (antes {eAm * 1000:0.0}), quadril {errQ * 1000:0.0} mm, biomecânica ok" +
           (LACO ? $", centros {F(g1)}/{F(g2)} m (Blender {F(cEb)}/{F(cDb)}; antes {F(cEa)}/{F(cDa)}), deslize máx {g3 * 100:0.0} cm a {V:0.00} m/s (antes {dsa * 100:0.0})" : "");
  }

  static int Prof(Transform t) { int d = 0; while (t.parent != null) { d++; t = t.parent; } return d; }

  static void Aplicar(HumanPoseHandler h, Vector3 bp, Quaternion br, float[] m) { var hp = new HumanPose { bodyPosition = bp, bodyRotation = br, muscles = m }; h.SetHumanPose(ref hp); }

  static void AjustarCorpo(HumanPoseHandler h, Esq e, ref Vector3 bp, ref Quaternion br, float[] m, Vector3 qp, Quaternion qr) {
    for (int it = 0; it < 6; it++) {
      Aplicar(h, bp, br, m); var q = e[HumanBodyBones.Hips];
      br = (qr * Quaternion.Inverse(q.rotation)) * br; br.Normalize();
      Aplicar(h, bp, br, m); var p0 = q.position; var d = qp - p0; if (d.magnitude < 0.0002f) break;
      Aplicar(h, bp + d, br, m); var p1 = q.position; float s = Vector3.Dot(p1 - p0, d) / Mathf.Max(1e-9f, d.sqrMagnitude);
      bp += d / Mathf.Clamp(s, 0.2f, 5f);
    }
    Aplicar(h, bp, br, m);
  }

  // Levenberg–Marquardt com peso por ponto; prender = músculos em ±1 (amplitude humana do avatar)
  static float Ajustar(HumanPoseHandler h, Esq e, Vector3 bp, Quaternion br, float[] m, int[] ix, System.Func<Esq, Vector3[]> pts, Vector3[] alvo, float[] w, bool prender) {
    int P = ix.Length, R = alvo.Length * 3; float lam = 1e-3f, hd = 0.002f;
    if (prender) foreach (var x in ix) m[x] = Mathf.Clamp(m[x], -1f, 1f);
    System.Func<float[]> Res = () => { Aplicar(h, bp, br, m); var p = pts(e); var r = new float[R]; for (int k = 0; k < alvo.Length; k++) { var d = (alvo[k] - p[k]) * w[k]; r[3 * k] = d.x; r[3 * k + 1] = d.y; r[3 * k + 2] = d.z; } return r; };
    System.Func<float[], float> Q = r => r.Sum(x => x * x);
    var r0 = Res(); float e0 = Q(r0);
    for (int it = 0; it < 60 && Mathf.Sqrt(e0) > 0.0003f; it++) {
      var J = new float[R, P];
      for (int j = 0; j < P; j++) { float v = m[ix[j]]; m[ix[j]] = v + hd; var r1 = Res(); m[ix[j]] = v; for (int k = 0; k < R; k++) J[k, j] = -(r1[k] - r0[k]) / hd; }
      var A = new double[P, P + 1];
      for (int a = 0; a < P; a++) { for (int b = 0; b < P; b++) { double s = 0; for (int k = 0; k < R; k++) s += J[k, a] * J[k, b]; A[a, b] = s + (a == b ? lam * (1 + s) : 0); } double g = 0; for (int k = 0; k < R; k++) g -= J[k, a] * r0[k]; A[a, P] = g; }
      var dx = Resolver(A, P); var velho = ix.Select(x => m[x]).ToArray();
      for (int j = 0; j < P; j++) { m[ix[j]] += (float)dx[j]; if (prender) m[ix[j]] = Mathf.Clamp(m[ix[j]], -1f, 1f); }
      var r2 = Res(); float e2 = Q(r2);
      if (e2 < e0) { r0 = r2; e0 = e2; lam = Mathf.Max(1e-6f, lam * 0.3f); }
      else { for (int j = 0; j < P; j++) m[ix[j]] = velho[j]; lam *= 10f; Res(); if (lam > 1e4f) break; }
    }
    Res(); return ErroMax(pts(e), alvo, w);
  }

  static double[] Resolver(double[,] A, int n) {
    for (int c = 0; c < n; c++) {
      int p = c; for (int r = c + 1; r < n; r++) if (System.Math.Abs(A[r, c]) > System.Math.Abs(A[p, c])) p = r;
      for (int k = 0; k <= n; k++) { var t = A[c, k]; A[c, k] = A[p, k]; A[p, k] = t; }
      if (System.Math.Abs(A[c, c]) < 1e-12) A[c, c] = 1e-12;
      for (int r = 0; r < n; r++) if (r != c) { double f = A[r, c] / A[c, c]; for (int k = c; k <= n; k++) A[r, k] -= f * A[c, k]; }
    }
    var x = new double[n]; for (int i = 0; i < n; i++) x[i] = A[i, n] / A[i, i]; return x;
  }

  static AnimationClip MontarClipe(AnimationClip antigo, int N, float[][] mus, Vector3[] bp, Quaternion[] br) {
    var c = new AnimationClip { frameRate = FPS, name = NOME };
    var feitos = new HashSet<string>();
    float dur = antigo.length;
    System.Action<string, System.Func<int, float>> Curva = (attr, f) => {
      var k = new Keyframe[N + 1]; for (int i = 0; i <= N; i++) k[i] = new Keyframe(Mathf.Min(i / FPS, dur), f(i));
      var ac = new AnimationCurve(k);
      for (int i = 0; i <= N; i++) { AnimationUtility.SetKeyLeftTangentMode(ac, i, AnimationUtility.TangentMode.ClampedAuto); AnimationUtility.SetKeyRightTangentMode(ac, i, AnimationUtility.TangentMode.ClampedAuto); }
      AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve("", typeof(Animator), attr), ac); feitos.Add(attr);
    };
    for (int i = 1; i <= N; i++) if (Quaternion.Dot(br[i], br[i - 1]) < 0) br[i] = new Quaternion(-br[i].x, -br[i].y, -br[i].z, -br[i].w);
    if (LACO) { mus[N] = (float[])mus[0].Clone(); bp[N] = bp[0]; br[N] = br[0]; }
    Curva("RootT.x", i => bp[i].x); Curva("RootT.y", i => bp[i].y); Curva("RootT.z", i => bp[i].z);
    Curva("RootQ.x", i => br[i].x); Curva("RootQ.y", i => br[i].y); Curva("RootQ.z", i => br[i].z); Curva("RootQ.w", i => br[i].w);
    for (int m = 0; m < HumanTrait.MuscleCount; m++) { int mm = m; Curva(AttrMusculo(HumanTrait.MuscleName[m]), i => mus[i][mm]); }
    foreach (var b in AnimationUtility.GetCurveBindings(antigo))
      if (!feitos.Contains(b.propertyName)) AnimationUtility.SetEditorCurve(c, b, AnimationUtility.GetEditorCurve(antigo, b));
    foreach (var b in AnimationUtility.GetObjectReferenceCurveBindings(antigo))
      AnimationUtility.SetObjectReferenceCurve(c, b, AnimationUtility.GetObjectReferenceCurve(antigo, b));
    AnimationUtility.SetAnimationClipSettings(c, AnimationUtility.GetAnimationClipSettings(antigo));
    AnimationUtility.SetAnimationEvents(c, AnimationUtility.GetAnimationEvents(antigo));
    return c;
  }

  static void MaioresMudancas(AnimationClip a, AnimationClip b) {
    var l = new List<(float d, string n)>();
    foreach (var bb in AnimationUtility.GetCurveBindings(b)) {
      var ca = AnimationUtility.GetEditorCurve(a, bb); var cb = AnimationUtility.GetEditorCurve(b, bb); if (ca == null || cb == null) continue;
      float d = 0; for (int i = 0; i <= Mathf.RoundToInt(b.length * FPS); i++) { float t = Mathf.Min(i / FPS, b.length); d = Mathf.Max(d, Mathf.Abs(ca.Evaluate(t) - cb.Evaluate(t))); }
      l.Add((d, bb.propertyName));
    }
    L("curvas que mais mudaram (atual → novo, diferença máx.): " + string.Join(", ", l.OrderByDescending(x => x.d).Take(10).Select(x => $"{x.n} {x.d:0.000}")));
  }
}
