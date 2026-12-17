// t17 rodada11 (15/11/2026) — gerador PARAMETRIZADO (base: t17_andar_avatar_real.cs da rodada 9, que consertou o andar_jogador): regera
// as curvas de músculo de um clipe Genies (FBX do Blender → Resources/AnimacoesJogadorGenies/<NOME>.anim) para o AVATAR REAL do jogo.
// Causa (provada no andar na rodada 9): o ImportarClipesGenies (e o perseg_anim_morador_importar) converte o clipe em músculos pelo avatar
// que o Unity monta do PRÓPRIO FBX (CreateFromThisModel; o FBX é só armature, sem bind pose → "T-pose" = pose do quadro em que foi
// exportado). Jogador e moradores tocam o clipe no EsqueletoAvatar_Humanoide (MontadorAvatar → Catalogo.esqueleto). Músculo→osso nesse
// avatar ≠ osso→músculo no do FBX → membro girado, pé escorregando (andar: centros −0,113/+0,111 × Blender −0,03; morador_correr_pipa:
// passo 2,42 × 2,30 m e pé apoiado 18 cm fora do chão no avatar do jogo, perseguicao/unity_anim/unity_morador_medir.txt).
// Parâmetros (o aplicar.sh troca com sed e grava tools/ue/rs/t17_clipe_<NOME>.cs):
//   @FBX@  arquivo em Assets/PipaVerse/Animacoes/Genies/   @NOME@ nome do .anim (sem extensão)   @MODO@ "gerar" ou "medir"
//   Avatar real: PREFAB abaixo (o mesmo do jogador e dos moradores).
// MODO "medir" (não grava NADA em Assets): mede o clipe ATUAL no avatar real e no avatar do FBX contra o Blender (cópia generic do FBX):
//   erro dos pontos das pernas e das mãos no referencial do quadril; em ciclo, centro do vaivém e deslize. Linha T17_DIAG=DEFEITO|OK.
// MODO "gerar": como a rodada 9 (Blender → esqueleto real → HumanPoseHandler → músculos → ajuste fino das pernas e do quadril → toca no
//   avatar real) e só grava (mesmo asset/GUID) se: erro dos pontos da perna ≤ 10 mm, mãos ≤ 15 mm, quadril ≤ 1 cm; em ciclo também
//   centros ≤ 1,5 cm do Blender e deslize ≤ max(1 cm, Blender + 3 mm). Linha final T17_GERADOR=OK|ERRO.
// A velocidade natural do ciclo (para o deslize) sai do próprio Blender (pé apoiado × quadril), não é chutada.
// Saída: tools/agentes_12-11/t17_andar/rodada11_correr_pipa/gerador_<NOME>.txt (ou diag_<NOME>.txt). Uso: bash aplicar.sh (rodada11).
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
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada11_correr_pipa/";
  const float TOL_ERRO = 0.010f, TOL_MAO = 0.015f, TOL_CENTRO = 0.015f, TOL_DESLIZE = 0.010f, TOL_QUADRIL = 0.010f;
  static float FPS = 60f, V = 0f; static bool LACO;
  static readonly CultureInfo CI = CultureInfo.InvariantCulture;
  static readonly StringBuilder LOG = new StringBuilder();
  static void L(string s) { LOG.AppendLine(s); }
  static string F(float v) => v.ToString("+0.000;-0.000", CI);
  static readonly string[] LADOS = { "Left", "Right" };
  static readonly string[] MUSC_PERNA = { "Upper Leg Front-Back", "Upper Leg In-Out", "Upper Leg Twist In-Out", "Lower Leg Stretch",
                                          "Lower Leg Twist In-Out", "Foot Up-Down", "Foot Twist In-Out", "Toes Up-Down" };
  static readonly string[] DEDOS = { "Thumb", "Index", "Middle", "Ring", "Little" };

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
  // pontos da perna no referencial do quadril: joelho, tornozelo, tornozelo+X, tornozelo+Z, ponta (Toes), ponta+Y
  static Vector3[] Pontos(Esq e, string lado) {
    var q = e[HumanBodyBones.Hips]; var j = B(e, lado, "LowerLeg"); var p = B(e, lado, "Foot"); var d = B(e, lado, "Toes");
    var w = new[] { j.position, p.position, p.TransformPoint(0.05f, 0, 0), p.TransformPoint(0, 0, 0.05f), d.position, d.TransformPoint(0, 0.04f, 0) };
    for (int i = 0; i < w.Length; i++) w[i] = q.InverseTransformPoint(w[i]);
    return w;
  }
  // mão no referencial do quadril: cotovelo, punho, nó do médio, nó do mindinho (a pipa vai pelo referencial da mão)
  static Vector3[] PontosMao(Esq e, string lado) {
    var q = e[HumanBodyBones.Hips]; var c = B(e, lado, "LowerArm"); var m = B(e, lado, "Hand");
    var md = B(e, lado, "MiddleProximal") ?? m; var mi = B(e, lado, "LittleProximal") ?? m;
    var w = new[] { c.position, m.position, md.position, mi.position };
    for (int i = 0; i < w.Length; i++) w[i] = q.InverseTransformPoint(w[i]);
    return w;
  }
  static float ErroMax(Vector3[] a, Vector3[] b) { float m = 0; for (int i = 0; i < a.Length; i++) m = Mathf.Max(m, (a[i] - b[i]).magnitude); return m; }

  // ---------- medidas do ciclo (tornozelo = osso Foot, como a prova8) ----------
  class Ciclo { public string nome; public Vector3[] te, td, quad, xe, xd; public Vector3[][] pe, pd, me, md; public float[] t; }
  static Vector3 FWD = Vector3.forward;
  static Vector3 Hor(Vector3 v) { v.y = 0; return v; }
  static Ciclo Novo(string nome, int N) => new Ciclo { nome = nome, te = new Vector3[N + 1], td = new Vector3[N + 1], quad = new Vector3[N + 1], xe = new Vector3[N + 1], xd = new Vector3[N + 1],
    pe = new Vector3[N + 1][], pd = new Vector3[N + 1][], me = new Vector3[N + 1][], md = new Vector3[N + 1][], t = new float[N + 1] };
  static int MinApoio => Mathf.Max(6, Mathf.RoundToInt(0.05f * FPS));
  // janelas de apoio: tornozelo (ou, se não achar, a ponta) na altura mínima ±6 mm por ≥ 0,05 s (laço: 2 voltas)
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
    var sb = new StringBuilder(); cE = cD = 0; dsMax = 0; hq = c.quad.Average(v => v.y);
    for (int k = 0; k < 2; k++) {
      var a = k == 0 ? c.te : c.td; int n = LACO ? a.Length - 1 : a.Length;   // laço: último = primeiro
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
  // velocidade natural do ciclo: quanto o pé apoiado recua (em relação ao quadril) por segundo, média dos apoios dos 2 pés no Blender
  static float VelocidadeNatural(Ciclo c, int n) {
    float soma = 0; int q = 0;
    for (int k = 0; k < 2; k++) foreach (var (i0, j, ponta) in Apoios(c, k, n)) {
      var b = ponta ? (k == 0 ? c.xe : c.xd) : (k == 0 ? c.te : c.td);
      float u0 = Vector3.Dot(Hor(b[i0 % n] - c.quad[i0 % n]), FWD), u1 = Vector3.Dot(Hor(b[(j - 1) % n] - c.quad[(j - 1) % n]), FWD);
      soma += -(u1 - u0) / ((j - 1 - i0) / FPS); q++;
    }
    return q > 0 ? soma / q : 0f;
  }
  static float ErroCiclo(Ciclo c, Ciclo r, bool maos) {
    float m = 0; for (int i = 0; i < c.t.Length; i++) m = Mathf.Max(m, maos ? Mathf.Max(ErroMax(c.me[i], r.me[i]), ErroMax(c.md[i], r.md[i])) : Mathf.Max(ErroMax(c.pe[i], r.pe[i]), ErroMax(c.pd[i], r.pd[i])));
    return m;
  }

  // ---------- tocar um clipe humanoide no avatar (igual ao jogo: PlayableGraph, sem Foot IK) ----------
  static Ciclo Tocar(string nome, Esq e, AnimationClip clip, int N) {
    var an = e.go.GetComponent<Animator>(); an.applyRootMotion = false; an.enabled = true;
    var g = PlayableGraph.Create("t17_" + nome); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
    var o = AnimationPlayableOutput.Create(g, "a", an); var cp = AnimationClipPlayable.Create(g, clip);
    cp.SetApplyFootIK(false); cp.SetApplyPlayableIK(false); o.SetSourcePlayable(cp); g.Play();
    var c = Novo(nome, N);
    for (int i = 0; i <= N; i++) {
      float t = Mathf.Min(i / FPS, clip.length); cp.SetTime(t); cp.SetTime(t); g.Evaluate(0f);
      Gravar(c, e, i, t);
    }
    g.Destroy();
    bool mexeu = c.te.Take(N).Max(v => (v - c.te[0]).magnitude) > 0.02f || c.pe.Take(N).Max(p => ErroMax(p, c.pe[0])) > 0.02f;
    if (!mexeu) {   // reserva: SampleAnimation (se o grafo não avaliou fora do Play)
      for (int i = 0; i <= N; i++) { float t = Mathf.Min(i / FPS, clip.length); clip.SampleAnimation(e.go, t); Gravar(c, e, i, t); }
      c.nome += "(SampleAnimation)";
    }
    return c;
  }
  static void Gravar(Ciclo c, Esq e, int i, float t) {
    c.t[i] = t; c.te[i] = e[HumanBodyBones.LeftFoot].position - e.raiz.position; c.td[i] = e[HumanBodyBones.RightFoot].position - e.raiz.position;
    c.quad[i] = e[HumanBodyBones.Hips].position - e.raiz.position; c.pe[i] = Pontos(e, "Left"); c.pd[i] = Pontos(e, "Right");
    c.me[i] = PontosMao(e, "Left"); c.md[i] = PontosMao(e, "Right");
    c.xe[i] = e[HumanBodyBones.LeftToes].position - e.raiz.position; c.xd[i] = e[HumanBodyBones.RightToes].position - e.raiz.position;
  }

  static string AttrMusculo(string mn) {
    var p = mn.Split(' ');
    if (p.Length >= 3 && (p[0] == "Left" || p[0] == "Right") && DEDOS.Contains(p[1])) return p[0] + "Hand." + p[1] + "." + string.Join(" ", p.Skip(2));
    return mn;
  }

  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "T17_GERADOR=ERRO Play/compilando: nada feito";
    Directory.CreateDirectory(PASTA); LOG.Clear(); FWD = Vector3.forward; V = 0f;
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
    L($"t17 rodada11 {MODO} {NOME} ({FBX}) {System.DateTime.Now:dd/MM HH:mm:ss}");
    var antigo = AssetDatabase.LoadAssetAtPath<AnimationClip>(ANIM); if (antigo == null) return ERR + "sem " + ANIM;
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB); if (prefab == null) return ERR + "sem " + PREFAB;
    var avReal = prefab.GetComponent<Animator>() != null ? prefab.GetComponent<Animator>().avatar : null;
    if (avReal == null || !avReal.isHuman) return ERR + "avatar do EsqueletoAvatar.prefab inválido";
    if (AssetDatabase.LoadAssetAtPath<GameObject>(FBX) == null) return ERR + "sem " + FBX;
    L($"avatar REAL: {avReal.name} ({AssetDatabase.GetAssetPath(avReal)}) no {PREFAB}");
    var hdReal = avReal.humanDescription;
    var mapa = hdReal.human.ToDictionary(x => x.humanName, x => x.boneName);
    LACO = AnimationUtility.GetAnimationClipSettings(antigo).loopTime;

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
    int N = Mathf.RoundToInt(srcClip.length * FPS);
    L($"FBX generic: clipe '{srcClip.name}' {srcClip.length:0.0000} s = {N} quadros a {FPS:0}/s; clipe atual {antigo.length:0.0000} s, laço={LACO}");
    if (Mathf.Abs(antigo.length - N / FPS) > 0.6f / FPS) return ERR + "duração diferente do clipe atual";

    cena = EditorSceneManager.NewPreviewScene(); temCena = true;
    var src = new Esq(Object.Instantiate(srcModelo), mapa); SceneManager.MoveGameObjectToScene(src.go, cena);
    var tgt = new Esq((GameObject)Object.Instantiate(prefab), mapa); SceneManager.MoveGameObjectToScene(tgt.go, cena);
    var chk = new Esq((GameObject)Object.Instantiate(prefab), mapa); SceneManager.MoveGameObjectToScene(chk.go, cena);
    foreach (var e in new[] { src, tgt, chk }) { e.raiz.position = Vector3.zero; e.raiz.rotation = Quaternion.identity; e.raiz.localScale = Vector3.one; }
    for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
      if (tgt.h[i] != null && src.h[i] == null && i <= (int)HumanBodyBones.RightToes) return ERR + "osso do corpo ausente no FBX: " + tgt.h[i].name;

    // T-pose do avatar real nos esqueletos-alvo
    var tpose = hdReal.skeleton.GroupBy(s => s.name).ToDictionary(gp => gp.Key, gp => gp.First());
    System.Action<Esq> TPose = e => { foreach (var kv in e.por) if (kv.Value != e.raiz && tpose.ContainsKey(kv.Key)) { var s = tpose[kv.Key]; kv.Value.localPosition = s.position; kv.Value.localRotation = s.rotation; kv.Value.localScale = s.scale; } };
    TPose(tgt); TPose(chk);

    // mesmo esqueleto? (comprimento dos ossos do corpo: FBX × avatar real)
    srcClip.SampleAnimation(src.go, 0f);
    float dComp = 0; string piorComp = "";
    for (int i = 0; i <= (int)HumanBodyBones.RightToes; i++) {
      var a = src.h[i]; var b = tgt.h[i]; if (a == null || b == null || i == (int)HumanBodyBones.Hips) continue;
      float d = Mathf.Abs(a.localPosition.magnitude - b.localPosition.magnitude); if (d > dComp) { dComp = d; piorComp = b.name; }
    }
    L($"esqueleto FBX × avatar real: maior diferença de comprimento de osso {dComp * 1000:0.00} mm ({piorComp})");
    if (dComp > 0.001f) return ERR + "esqueletos diferentes (comprimento > 1 mm)";

    // diagnóstico: T-pose do avatar do FBX × avatar real
    var avFbx = AssetDatabase.LoadAllAssetsAtPath(FBX).OfType<Avatar>().FirstOrDefault();
    if (avFbx != null) {
      var tf = avFbx.humanDescription.skeleton.GroupBy(s => s.name).ToDictionary(gp => gp.Key, gp => gp.First());
      var sb = new StringBuilder();
      foreach (var hn in new[] { "Hips", "LeftUpperLeg", "RightUpperLeg", "LeftLowerLeg", "RightLowerLeg", "LeftFoot", "RightFoot", "LeftUpperArm", "RightUpperArm", "LeftLowerArm", "RightLowerArm", "LeftHand", "RightHand" }) {
        string bn; if (!mapa.TryGetValue(hn, out bn) || !tf.ContainsKey(bn) || !tpose.ContainsKey(bn)) continue;
        sb.Append($"{hn} {Quaternion.Angle(tf[bn].rotation, tpose[bn].rotation):0.0}°  ");
      }
      L($"T-pose do avatar do FBX ({avFbx.name}) × avatar real, rotação local: {sb}");
    }

    // 2) quadro a quadro: Blender → esqueleto real → músculos
    var hph = new HumanPoseHandler(avReal, tgt.raiz); var hpc = new HumanPoseHandler(avReal, chk.raiz);
    var mus = new float[N + 1][]; var bpos = new Vector3[N + 1]; var brot = new Quaternion[N + 1];
    var alvoE = new Vector3[N + 1][]; var alvoD = new Vector3[N + 1][]; var alvoQP = new Vector3[N + 1]; var alvoQR = new Quaternion[N + 1];
    var bl = Novo("BLENDER (FBX generic)", N);
    bool rr = src.por.ContainsKey("Root") && tgt.por.ContainsKey("Root");
    var srcRoot = rr ? src.por["Root"] : src.raiz; var tgtRoot = rr ? tgt.por["Root"] : tgt.raiz;
    float errCopia = 0;
    var ordem = tgt.por.Values.Where(t => t != tgt.raiz).OrderBy(t => Prof(t)).ToList();
    for (int i = 0; i <= N; i++) {
      float t = Mathf.Min(i / FPS, srcClip.length); srcClip.SampleAnimation(src.go, t); TPose(tgt);
      foreach (var tt in ordem) { Transform s; if (tt.name != "Root" && src.por.TryGetValue(tt.name, out s) && s != src.raiz) tt.localRotation = s.localRotation; }
      var rc = tgtRoot.rotation * Quaternion.Inverse(srcRoot.rotation);
      var sh = src[HumanBodyBones.Hips]; var th = tgt[HumanBodyBones.Hips];
      th.position = tgtRoot.position + rc * (sh.position - srcRoot.position); th.rotation = rc * sh.rotation;
      alvoE[i] = Pontos(tgt, "Left"); alvoD[i] = Pontos(tgt, "Right"); alvoQP[i] = th.position; alvoQR[i] = th.rotation;
      Gravar(bl, tgt, i, t);   // pose do Blender no esqueleto real (mundo do alvo)
      errCopia = Mathf.Max(errCopia, Mathf.Max(ErroMax(alvoE[i], Pontos(src, "Left")), ErroMax(alvoD[i], Pontos(src, "Right"))));
      var hp = new HumanPose(); hph.GetHumanPose(ref hp);
      mus[i] = hp.muscles; bpos[i] = hp.bodyPosition; brot[i] = hp.bodyRotation;
    }
    L($"cópia Blender → esqueleto real: diferença máx. dos pontos da perna {errCopia * 1000:0.00} mm (mesmos eixos de osso)");
    if (errCopia > 0.002f) return ERR + "eixos dos ossos do FBX ≠ esqueleto real (cópia > 2 mm)";
    int nC = LACO ? N : N + 1;
    // frente: o pé no apoio recua em relação ao corpo (tornozelo; se não achar apoio, a ponta)
    if (LACO) {
      Vector3 vel = Vector3.zero;
      foreach (var b in new[] { bl.te, bl.xe, bl.td, bl.xd }) { if (vel.sqrMagnitude > 1e-8f) break;
        var y = b.Take(N).Select(v => v.y).ToArray(); float mn = y.Min();
        for (int i = 0; i < N; i++) if (y[i] <= mn + 0.006f && y[(i + 1) % N] <= mn + 0.006f) vel += Hor(b[(i + 1) % N] - b[i]); }
      if (vel.sqrMagnitude > 1e-8f) FWD = -vel.normalized;
      V = VelocidadeNatural(bl, N);
      L($"frente do ciclo (mundo do Unity): {FWD}; velocidade natural do ciclo no Blender (pé apoiado × quadril): {V:0.000} m/s");
    }
    float cEb, cDb, dsb, hqb; L(Medir(bl, out cEb, out cDb, out dsb, out hqb));

    // 3) o clipe ATUAL no avatar real e no avatar do FBX (diagnóstico; o modo "medir" para aqui)
    TPose(chk); var ca = Tocar("ATUAL no avatar real", chk, antigo, N);
    float cEa, cDa, dsa, hqa; L(Medir(ca, out cEa, out cDa, out dsa, out hqa));
    float eAp = ErroCiclo(ca, bl, false), eAm = ErroCiclo(ca, bl, true);
    L($"   ATUAL no avatar real × Blender: pernas {eAp * 1000:0.0} mm, mãos {eAm * 1000:0.0} mm (referencial do quadril)");
    float eFp = -1, eFm = -1;
    if (avFbx != null) {
      var fbxModelo = AssetDatabase.LoadAssetAtPath<GameObject>(FBX);
      var fe = new Esq(Object.Instantiate(fbxModelo), avFbx.humanDescription.human.ToDictionary(x => x.humanName, x => x.boneName));
      SceneManager.MoveGameObjectToScene(fe.go, cena); fe.raiz.position = Vector3.zero; fe.raiz.rotation = Quaternion.identity;
      var an = fe.go.GetComponent<Animator>(); if (an == null) an = fe.go.AddComponent<Animator>(); an.avatar = avFbx;
      var cf = Tocar("ATUAL no avatar do FBX", fe, antigo, N); float a1, a2, a3, a4; L(Medir(cf, out a1, out a2, out a3, out a4));
      eFp = ErroCiclo(cf, bl, false); eFm = ErroCiclo(cf, bl, true);
      L($"   ATUAL no avatar do FBX × Blender: pernas {eFp * 1000:0.0} mm, mãos {eFm * 1000:0.0} mm");
    }
    if (MODO == "medir") {
      hph.Dispose(); hpc.Dispose();
      bool def = Mathf.Max(eAp, eAm) > TOL_ERRO && (eFp < 0 || Mathf.Max(eAp, eAm) > Mathf.Max(eFp, eFm) + 0.005f);
      return $"T17_DIAG={(def ? "DEFEITO" : "OK")} {NOME}: no avatar real × Blender pernas {eAp * 1000:0} mm, mãos {eAm * 1000:0} mm; no avatar do FBX {eFp * 1000:0}/{eFm * 1000:0} mm" +
             (LACO ? $"; centros real {F(cEa)}/{F(cDa)} × Blender {F(cEb)}/{F(cDb)}; deslize real {dsa * 100:0.0} cm × Blender {dsb * 100:0.0} cm" : "");
    }

    // 4) ajuste fino: corpo (quadril no lugar do Blender) + 8 músculos de cada perna (pontos do pé ≤ 1 mm)
    var idx = LADOS.ToDictionary(l => l, l => MUSC_PERNA.Select(m => System.Array.IndexOf(HumanTrait.MuscleName, l + " " + m)).ToArray());
    if (idx.Values.Any(a => a.Any(x => x < 0))) return ERR + "nome de músculo da perna não achado";
    var corrE = new Vector3[N + 1][]; var corrD = new Vector3[N + 1][]; var corrQ = new Vector3[N + 1];
    for (int i = 0; i <= N; i++) { corrE[i] = new Vector3[6]; corrD[i] = new Vector3[6]; }
    AnimationClip novo = null; Ciclo cn = null; float errMax = 0;
    for (int volta = 0; volta < 4; volta++) {
      float errSet = 0;
      for (int i = 0; i <= N; i++) {
        var aE = alvoE[i].Select((p, k) => p + corrE[i][k]).ToArray(); var aD = alvoD[i].Select((p, k) => p + corrD[i][k]).ToArray();
        AjustarCorpo(hpc, chk, ref bpos[i], ref brot[i], mus[i], alvoQP[i] + corrQ[i], alvoQR[i]);
        errSet = Mathf.Max(errSet, AjustarPerna(hpc, chk, bpos[i], brot[i], mus[i], idx["Left"], "Left", aE));
        errSet = Mathf.Max(errSet, AjustarPerna(hpc, chk, bpos[i], brot[i], mus[i], idx["Right"], "Right", aD));
        AjustarCorpo(hpc, chk, ref bpos[i], ref brot[i], mus[i], alvoQP[i] + corrQ[i], alvoQR[i]);
      }
      novo = MontarClipe(antigo, N, mus, bpos, brot);
      TPose(chk); cn = Tocar("NOVO volta" + volta, chk, novo, N);
      errMax = 0;
      for (int i = 0; i <= N; i++) {
        errMax = Mathf.Max(errMax, Mathf.Max(ErroMax(cn.pe[i], alvoE[i]), ErroMax(cn.pd[i], alvoD[i])));
        for (int k = 0; k < 6; k++) { corrE[i][k] += alvoE[i][k] - cn.pe[i][k]; corrD[i][k] += alvoD[i][k] - cn.pd[i][k]; }
        corrQ[i] += alvoQP[i] - cn.quad[i];
      }
      L($"volta {volta}: erro dos pontos da perna (SetHumanPose) {errSet * 1000:0.0} mm; no clipe tocado {errMax * 1000:0.0} mm");
      if (errMax <= 0.002f) break;
    }
    hph.Dispose(); hpc.Dispose();

    float cEn, cDn, dsn, hqn; L(Medir(cn, out cEn, out cDn, out dsn, out hqn));
    float errQ = 0; for (int i = 0; i <= N; i++) errQ = Mathf.Max(errQ, (cn.quad[i] - bl.quad[i]).magnitude);
    float errMao = ErroCiclo(cn, bl, true);
    L($"NOVO: erro máx. dos pontos da perna × Blender {errMax * 1000:0.0} mm; mãos {errMao * 1000:0.0} mm (antes {eAm * 1000:0.0}); quadril × Blender {errQ * 1000:0.0} mm; músculos fora de ±1: {mus.SelectMany(m => m).Count(v => Mathf.Abs(v) > 1f)}");
    MaioresMudancas(antigo, novo);

    // 5) portões
    var falhas = new List<string>();
    if (errMax > TOL_ERRO) falhas.Add($"erro {errMax * 1000:0.0} mm > {TOL_ERRO * 1000} mm");
    if (errMao > TOL_MAO) falhas.Add($"mãos {errMao * 1000:0.0} mm > {TOL_MAO * 1000} mm");
    if (errQ > TOL_QUADRIL) falhas.Add($"quadril {errQ * 1000:0.0} mm > {TOL_QUADRIL * 1000} mm");
    float tolDs = Mathf.Max(TOL_DESLIZE, dsb + 0.003f);   // o próprio Blender medido do mesmo jeito entra na conta
    if (LACO) {
      if (Mathf.Abs(cEn - cEb) > TOL_CENTRO || Mathf.Abs(cDn - cDb) > TOL_CENTRO) falhas.Add($"centros {F(cEn)}/{F(cDn)} × Blender {F(cEb)}/{F(cDb)}");
      if (dsn > tolDs) falhas.Add($"deslize {dsn * 100:0.0} cm > {tolDs * 100:0.0} cm (Blender {dsb * 100:0.0} cm)");
      if (Mathf.Abs(hqn - hqb) > TOL_QUADRIL) falhas.Add($"altura do quadril {hqn:0.000} × {hqb:0.000} m");
    }
    if (falhas.Count > 0) return "T17_GERADOR=ERRO portões: " + string.Join("; ", falhas) + " (nada gravado)";

    // 6) grava no MESMO asset (GUID igual) e confere o que ficou no disco
    novo.name = NOME; EditorUtility.CopySerialized(novo, antigo); antigo.name = NOME;
    EditorUtility.SetDirty(antigo); AssetDatabase.SaveAssets(); AssetDatabase.ImportAsset(ANIM, ImportAssetOptions.ForceSynchronousImport);
    var gravado = AssetDatabase.LoadAssetAtPath<AnimationClip>(ANIM);
    TPose(chk); var cg = Tocar("GRAVADO", chk, gravado, N); float g1, g2, g3, g4; L(Medir(cg, out g1, out g2, out g3, out g4));
    float eg = ErroCiclo(cg, bl, false);
    if (eg > TOL_ERRO || (LACO && (Mathf.Abs(g1 - cEb) > TOL_CENTRO || Mathf.Abs(g2 - cDb) > TOL_CENTRO || g3 > tolDs))) return "T17_GERADOR=ERRO o asset gravado não confere (desfazer!)";
    return $"T17_GERADOR=OK {NOME}.anim regerado no avatar {avReal.name}: pernas × Blender {eg * 1000:0.0} mm (antes {eAp * 1000:0.0}), mãos {errMao * 1000:0.0} mm (antes {eAm * 1000:0.0})" +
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

  static float AjustarPerna(HumanPoseHandler h, Esq e, Vector3 bp, Quaternion br, float[] m, int[] ix, string lado, Vector3[] alvo) {
    int P = ix.Length, R = alvo.Length * 3; float lam = 1e-3f, hd = 0.002f;
    System.Func<float[]> Res = () => { Aplicar(h, bp, br, m); var p = Pontos(e, lado); var r = new float[R]; for (int k = 0; k < alvo.Length; k++) { var d = alvo[k] - p[k]; r[3 * k] = d.x; r[3 * k + 1] = d.y; r[3 * k + 2] = d.z; } return r; };
    System.Func<float[], float> Q = r => r.Sum(x => x * x);
    var r0 = Res(); float e0 = Q(r0);
    for (int it = 0; it < 40 && Mathf.Sqrt(e0) > 0.0003f; it++) {
      var J = new float[R, P];
      for (int j = 0; j < P; j++) { float v = m[ix[j]]; m[ix[j]] = v + hd; var r1 = Res(); m[ix[j]] = v; for (int k = 0; k < R; k++) J[k, j] = -(r1[k] - r0[k]) / hd; }
      var A = new double[P, P + 1];
      for (int a = 0; a < P; a++) { for (int b = 0; b < P; b++) { double s = 0; for (int k = 0; k < R; k++) s += J[k, a] * J[k, b]; A[a, b] = s + (a == b ? lam * (1 + s) : 0); } double g = 0; for (int k = 0; k < R; k++) g -= J[k, a] * r0[k]; A[a, P] = g; }
      var dx = Resolver(A, P); var velho = ix.Select(x => m[x]).ToArray();
      for (int j = 0; j < P; j++) m[ix[j]] += (float)dx[j];
      var r2 = Res(); float e2 = Q(r2);
      if (e2 < e0) { r0 = r2; e0 = e2; lam = Mathf.Max(1e-6f, lam * 0.3f); }
      else { for (int j = 0; j < P; j++) m[ix[j]] = velho[j]; lam *= 10f; Res(); if (lam > 1e4f) break; }
    }
    Res(); return ErroMax(Pontos(e, lado), alvo);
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
    // laço exato: último quadro = primeiro (só em ciclo)
    if (LACO) { mus[N] = (float[])mus[0].Clone(); bp[N] = bp[0]; br[N] = br[0]; }
    Curva("RootT.x", i => bp[i].x); Curva("RootT.y", i => bp[i].y); Curva("RootT.z", i => bp[i].z);
    Curva("RootQ.x", i => br[i].x); Curva("RootQ.y", i => br[i].y); Curva("RootQ.z", i => br[i].z); Curva("RootQ.w", i => br[i].w);
    for (int m = 0; m < HumanTrait.MuscleCount; m++) { int mm = m; Curva(AttrMusculo(HumanTrait.MuscleName[m]), i => mus[i][mm]); }
    foreach (var b in AnimationUtility.GetCurveBindings(antigo))   // alvos de IK (LeftFootT…) e o resto: ficam como estavam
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
