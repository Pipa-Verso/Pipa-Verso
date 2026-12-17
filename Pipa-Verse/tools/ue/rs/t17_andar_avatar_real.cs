// t17 rodada9 (15/11/2026) — REGERA as curvas de músculo do andar_jogador.anim para o AVATAR REAL do jogo.
// Causa: o clipe foi convertido em músculos pelo avatar que o Unity montou do PRÓPRIO FBX (genies_andar_jogador.fbx, só armature, sem
// malha/bind pose → "T-pose" = pose do quadro 0, no meio do passo). O jogador do jogo usa outro avatar: EsqueletoAvatar_Humanoide
// (Assets/PipaVerse/AvatarProprio/EsqueletoAvatar_Humanoide.asset, no Animator do Resources/AvatarProprio/EsqueletoAvatar.prefab, o
// "esqueleto" do Resources/AvatarProprio/Catalogo.asset que o MontadorAvatar instancia). Músculo → osso nesse avatar ≠ osso → músculo no
// avatar do FBX → cada perna fica girada (centro do vaivém −0,113 / +0,110 m × Blender −0,03) e o pé escorrega.
// O que faz (um script só, FORA do Play; não toca em cena, .cs nem no FBX):
//  1. Cópia TEMPORÁRIA do FBX importada como GENERIC (t17_tmp/, apagada no fim): dá a rotação de CADA osso como no Blender, sem avatar.
//  2. Esqueleto real (instância do EsqueletoAvatar.prefab numa cena de pré-visualização) na T-pose do avatar real; a cada quadro (60/s,
//     0…34) copia do Blender: Hips (mundo, pelo osso Root) e a rotação local de todos os ossos de mesmo nome (o esqueleto é o mesmo
//     Genies: o script mede e exige comprimentos iguais ≤ 1 mm).
//  3. HumanPoseHandler(avatar REAL).GetHumanPose → músculos; depois ajuste fino (Levenberg-Marquardt) dos 8 músculos de cada perna para
//     joelho, tornozelo, planta e ponta do pé caírem onde o Blender põe (≤ 1 mm), e do corpo para o quadril ficar onde o Blender põe.
//  4. Monta o clipe novo (RootT/RootQ + 95 músculos; alvos de IK e ajustes de laço/bake copiados do clipe atual), toca ele no avatar
//     real por PlayableGraph (igual ao Personagem.cs, sem Foot IK) e mede: erro dos pontos × Blender, centro do vaivém, deslize por apoio
//     a 2,6 m/s. Também mede o clipe ATUAL no avatar real (deve repetir o defeito do Play) e no avatar do FBX (diagnóstico).
//  5. Só grava (mesmo asset/GUID, EditorUtility.CopySerialized) se: erro ≤ 10 mm, centros a ≤ 1,5 cm do Blender, deslize ≤ 1 cm,
//     altura do quadril ≤ 1 cm. Relê o asset gravado e mede de novo. Linha final T17_GERADOR=OK ou T17_GERADOR=ERRO.
// Uso: bash rs.sh t17_andar_avatar_real.cs 300   (o aplicar.sh da rodada9 faz isso). Saída: rodada9_andar/gerador9.txt
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using UnityEngine.Playables; using UnityEngine.Animations;
using System.Collections.Generic; using System.Linq; using System.Text; using System.IO; using System.Globalization;
public static class Script {
  const string FBX = "Assets/PipaVerse/Animacoes/Genies/genies_andar_jogador.fbx";
  const string TMP_DIR = "Assets/PipaVerse/Animacoes/Genies/t17_tmp";
  const string TMP = TMP_DIR + "/genies_andar_jogador_generico.fbx";
  const string ANIM = "Assets/PipaVerse/Resources/AnimacoesJogadorGenies/andar_jogador.anim";
  const string PREFAB = "Assets/PipaVerse/Resources/AvatarProprio/EsqueletoAvatar.prefab";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t17_andar/rodada9_andar/";
  const float V = 2.6f, FPS = 60f;
  const float TOL_ERRO = 0.010f, TOL_CENTRO = 0.015f, TOL_DESLIZE = 0.010f, TOL_QUADRIL = 0.010f;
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
  static float ErroMax(Vector3[] a, Vector3[] b) { float m = 0; for (int i = 0; i < a.Length; i++) m = Mathf.Max(m, (a[i] - b[i]).magnitude); return m; }

  // ---------- medidas do ciclo (tornozelo = osso Foot, como a prova8) ----------
  class Ciclo { public string nome; public Vector3[] te, td, quad, xe, xd; public Vector3[][] pe, pd; public float[] t; }
  static Vector3 FWD = Vector3.forward;
  static Vector3 Hor(Vector3 v) { v.y = 0; return v; }
  static string Medir(Ciclo c, out float cE, out float cD, out float dsMax, out float hq) {
    var sb = new StringBuilder(); cE = cD = 0; dsMax = 0; hq = c.quad.Average(v => v.y);
    for (int k = 0; k < 2; k++) {
      var a = k == 0 ? c.te : c.td; int n = a.Length - 1;   // último = primeiro (laço)
      var u = Enumerable.Range(0, n).Select(i => Vector3.Dot(Hor(a[i] - c.quad[i]), FWD)).ToArray();
      float cen = (u.Max() + u.Min()) / 2, amp = u.Max() - u.Min(); if (k == 0) cE = cen; else cD = cen;
      // apoio: tornozelo na altura mínima ±6 mm por ≥ 6 quadros (laço: 2 voltas); se não achar, a ponta (osso Toes)
      var ds = new List<string>();
      foreach (var b in new[] { a, k == 0 ? c.xe : c.xd }) { if (ds.Count > 0) break;
      var y = Enumerable.Range(0, n).Select(i => b[i].y).ToArray(); float mn = y.Min();
      var ap = new bool[2 * n]; for (int i = 0; i < 2 * n; i++) ap[i] = y[i % n] <= mn + 0.006f;
      int i0 = 0;
      while (i0 < 2 * n) {
        if (!ap[i0]) { i0++; continue; }
        int j = i0; while (j < 2 * n && ap[j]) j++;
        if (i0 > 0 && j < 2 * n && j - i0 >= 6 && i0 < n) {
          float u0 = Vector3.Dot(Hor(b[i0 % n]), FWD), u1 = Vector3.Dot(Hor(b[(j - 1) % n]), FWD);
          float d = (u1 - u0) + V * (j - 1 - i0) / FPS; dsMax = Mathf.Max(dsMax, Mathf.Abs(d)); ds.Add($"{d * 100:+0.0;-0.0} cm ({(j - i0)} q{(b == a ? "" : ", ponta")})");
        }
        i0 = j;
      } }
      sb.Append($"   {c.nome} pé {(k == 0 ? "esq" : "dir")}: centro do vaivém {F(cen)} m, amplitude {amp:0.000} m; deslize por apoio: {(ds.Count > 0 ? string.Join(", ", ds) : "nenhum apoio achado")}\n");
      if (ds.Count == 0) dsMax = 9f;
    }
    sb.Append($"   {c.nome} quadril: altura média {hq:0.000} m");
    return sb.ToString();
  }

  // ---------- tocar um clipe humanoide no avatar (igual ao jogo: PlayableGraph, sem Foot IK) ----------
  static Ciclo Tocar(string nome, Esq e, AnimationClip clip, int N) {
    var an = e.go.GetComponent<Animator>(); an.applyRootMotion = false; an.enabled = true;
    var g = PlayableGraph.Create("t17_" + nome); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
    var o = AnimationPlayableOutput.Create(g, "a", an); var cp = AnimationClipPlayable.Create(g, clip);
    cp.SetApplyFootIK(false); cp.SetApplyPlayableIK(false); o.SetSourcePlayable(cp); g.Play();
    var c = new Ciclo { nome = nome, te = new Vector3[N + 1], td = new Vector3[N + 1], quad = new Vector3[N + 1], pe = new Vector3[N + 1][], pd = new Vector3[N + 1][], t = new float[N + 1] };
    for (int i = 0; i <= N; i++) {
      float t = i / FPS; cp.SetTime(t); cp.SetTime(t); g.Evaluate(0f);
      Gravar(c, e, i, t);
    }
    g.Destroy();
    bool mexeu = c.te.Take(N).Max(v => (v - c.te[0]).magnitude) > 0.05f;
    if (!mexeu) {   // reserva: SampleAnimation (se o grafo não avaliou fora do Play)
      for (int i = 0; i <= N; i++) { float t = i / FPS; clip.SampleAnimation(e.go, t); Gravar(c, e, i, t); }
      c.nome += "(SampleAnimation)";
    }
    return c;
  }
  static void Gravar(Ciclo c, Esq e, int i, float t) {
    c.t[i] = t; c.te[i] = e[HumanBodyBones.LeftFoot].position - e.raiz.position; c.td[i] = e[HumanBodyBones.RightFoot].position - e.raiz.position;
    c.quad[i] = e[HumanBodyBones.Hips].position - e.raiz.position; c.pe[i] = Pontos(e, "Left"); c.pd[i] = Pontos(e, "Right");
    if (c.xe == null) { c.xe = new Vector3[c.te.Length]; c.xd = new Vector3[c.te.Length]; }
    c.xe[i] = e[HumanBodyBones.LeftToes].position - e.raiz.position; c.xd[i] = e[HumanBodyBones.RightToes].position - e.raiz.position;
  }

  static string AttrMusculo(string mn) {
    var p = mn.Split(' ');
    if (p.Length >= 3 && (p[0] == "Left" || p[0] == "Right") && DEDOS.Contains(p[1])) return p[0] + "Hand." + p[1] + "." + string.Join(" ", p.Skip(2));
    return mn;
  }

  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "T17_GERADOR=ERRO Play/compilando: nada feito";
    Directory.CreateDirectory(PASTA);
    Scene cena = default; bool temCena = false; string fim;
    try {
      fim = Gerar(ref cena, ref temCena);
    } catch (System.Exception ex) { fim = "T17_GERADOR=ERRO exceção " + ex; }
    finally {
      if (temCena) EditorSceneManager.ClosePreviewScene(cena);
      if (AssetDatabase.IsValidFolder(TMP_DIR)) AssetDatabase.DeleteAsset(TMP_DIR);
    }
    if (AssetDatabase.IsValidFolder(TMP_DIR)) fim += " | AVISO: t17_tmp não foi apagada";
    L(fim);
    File.WriteAllText(PASTA + "gerador9.txt", LOG.ToString());
    return fim;
  }

  static string Gerar(ref Scene cena, ref bool temCena) {
    L($"t17 rodada9 gerador {System.DateTime.Now:dd/MM HH:mm:ss}");
    var antigo = AssetDatabase.LoadAssetAtPath<AnimationClip>(ANIM); if (antigo == null) return "T17_GERADOR=ERRO sem " + ANIM;
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB); if (prefab == null) return "T17_GERADOR=ERRO sem " + PREFAB;
    var avReal = prefab.GetComponent<Animator>() != null ? prefab.GetComponent<Animator>().avatar : null;
    if (avReal == null || !avReal.isHuman) return "T17_GERADOR=ERRO avatar do EsqueletoAvatar.prefab inválido";
    L($"avatar REAL: {avReal.name} ({AssetDatabase.GetAssetPath(avReal)}) no {PREFAB}");
    var hdReal = avReal.humanDescription;
    var mapa = hdReal.human.ToDictionary(x => x.humanName, x => x.boneName);

    // 1) cópia generic do FBX
    if (AssetDatabase.IsValidFolder(TMP_DIR)) AssetDatabase.DeleteAsset(TMP_DIR);
    AssetDatabase.CreateFolder("Assets/PipaVerse/Animacoes/Genies", "t17_tmp");
    if (!AssetDatabase.CopyAsset(FBX, TMP)) return "T17_GERADOR=ERRO não copiou o FBX";
    var mi = (ModelImporter)AssetImporter.GetAtPath(TMP);
    mi.animationType = ModelImporterAnimationType.Generic; mi.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
    mi.importAnimation = true; mi.resampleCurves = true; mi.animationCompression = ModelImporterAnimationCompression.Off;
    mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.clipAnimations = new ModelImporterClipAnimation[0];
    mi.SaveAndReimport();
    var srcModelo = AssetDatabase.LoadAssetAtPath<GameObject>(TMP);
    var srcClip = AssetDatabase.LoadAllAssetsAtPath(TMP).OfType<AnimationClip>().FirstOrDefault(x => !x.name.StartsWith("__preview__"));
    if (srcModelo == null || srcClip == null) return "T17_GERADOR=ERRO cópia generic sem modelo/clipe";
    int N = Mathf.RoundToInt(srcClip.length * FPS);
    L($"FBX generic: clipe '{srcClip.name}' {srcClip.length:0.0000} s = {N} quadros a 60/s; clipe atual {antigo.length:0.0000} s");
    if (Mathf.Abs(antigo.length - N / FPS) > 0.002f) return "T17_GERADOR=ERRO duração diferente do clipe atual";

    cena = EditorSceneManager.NewPreviewScene(); temCena = true;
    var src = new Esq(Object.Instantiate(srcModelo), mapa); SceneManager.MoveGameObjectToScene(src.go, cena);
    var tgt = new Esq((GameObject)Object.Instantiate(prefab), mapa); SceneManager.MoveGameObjectToScene(tgt.go, cena);
    var chk = new Esq((GameObject)Object.Instantiate(prefab), mapa); SceneManager.MoveGameObjectToScene(chk.go, cena);
    foreach (var e in new[] { src, tgt, chk }) { e.raiz.position = Vector3.zero; e.raiz.rotation = Quaternion.identity; e.raiz.localScale = Vector3.one; }
    for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
      if (tgt.h[i] != null && src.h[i] == null && i <= (int)HumanBodyBones.RightToes) return "T17_GERADOR=ERRO osso do corpo ausente no FBX: " + tgt.h[i].name;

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
    if (dComp > 0.001f) return "T17_GERADOR=ERRO esqueletos diferentes (comprimento > 1 mm)";

    // diagnóstico: T-pose do avatar do FBX × avatar real (pernas)
    var avFbx = AssetDatabase.LoadAllAssetsAtPath(FBX).OfType<Avatar>().FirstOrDefault();
    if (avFbx != null) {
      var tf = avFbx.humanDescription.skeleton.GroupBy(s => s.name).ToDictionary(gp => gp.Key, gp => gp.First());
      var sb = new StringBuilder();
      foreach (var hn in new[] { "Hips", "LeftUpperLeg", "RightUpperLeg", "LeftLowerLeg", "RightLowerLeg", "LeftFoot", "RightFoot" }) {
        string bn; if (!mapa.TryGetValue(hn, out bn) || !tf.ContainsKey(bn) || !tpose.ContainsKey(bn)) continue;
        sb.Append($"{hn} {Quaternion.Angle(tf[bn].rotation, tpose[bn].rotation):0.0}°  ");
      }
      L($"T-pose do avatar do FBX ({avFbx.name}) × avatar real, rotação local: {sb}");
    }

    // 2) quadro a quadro: Blender → esqueleto real → músculos
    var hph = new HumanPoseHandler(avReal, tgt.raiz); var hpc = new HumanPoseHandler(avReal, chk.raiz);
    int M = HumanTrait.MuscleCount;
    var mus = new float[N + 1][]; var bpos = new Vector3[N + 1]; var brot = new Quaternion[N + 1];
    var alvoE = new Vector3[N + 1][]; var alvoD = new Vector3[N + 1][]; var alvoQP = new Vector3[N + 1]; var alvoQR = new Quaternion[N + 1];
    var bl = new Ciclo { nome = "BLENDER (FBX generic)", te = new Vector3[N + 1], td = new Vector3[N + 1], quad = new Vector3[N + 1], pe = new Vector3[N + 1][], pd = new Vector3[N + 1][], t = new float[N + 1] };
    bool rr = src.por.ContainsKey("Root") && tgt.por.ContainsKey("Root");
    var srcRoot = rr ? src.por["Root"] : src.raiz; var tgtRoot = rr ? tgt.por["Root"] : tgt.raiz;
    float errCopia = 0;
    var ordem = tgt.por.Values.Where(t => t != tgt.raiz).OrderBy(t => Prof(t)).ToList();
    for (int i = 0; i <= N; i++) {
      float t = i / FPS; srcClip.SampleAnimation(src.go, t); TPose(tgt);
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
    if (errCopia > 0.002f) return "T17_GERADOR=ERRO eixos dos ossos do FBX ≠ esqueleto real (cópia > 2 mm)";
    // frente: o pé no apoio recua em relação ao corpo
    {
      var y = bl.te.Take(N).Select(v => v.y).ToArray(); float mn = y.Min(); Vector3 vel = Vector3.zero;
      for (int i = 0; i < N; i++) if (y[i] <= mn + 0.006f && y[(i + 1) % N] <= mn + 0.006f) vel += Hor(bl.te[(i + 1) % N] - bl.te[i]);
      FWD = -vel.normalized; L($"frente do ciclo (mundo do Unity): {FWD}");
    }
    float cEb, cDb, dsb, hqb; L(Medir(bl, out cEb, out cDb, out dsb, out hqb));
    L($"   (blender_ref.json da rodada8: centro esq −0,030, dir −0,033)");

    // 3) ajuste fino: corpo (quadril no lugar do Blender) + 8 músculos de cada perna (pontos do pé ≤ 1 mm)
    var idx = LADOS.ToDictionary(l => l, l => MUSC_PERNA.Select(m => System.Array.IndexOf(HumanTrait.MuscleName, l + " " + m)).ToArray());
    if (idx.Values.Any(a => a.Any(x => x < 0))) return "T17_GERADOR=ERRO nome de músculo da perna não achado";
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

    // 4) medidas: atual × novo no avatar real; atual no avatar do FBX
    TPose(chk); var ca = Tocar("ATUAL no avatar real", chk, antigo, N);
    float cEa, cDa, dsa, hqa; L(Medir(ca, out cEa, out cDa, out dsa, out hqa));
    if (avFbx != null) {
      var fbxModelo = AssetDatabase.LoadAssetAtPath<GameObject>(FBX);
      var fe = new Esq(Object.Instantiate(fbxModelo), avFbx.humanDescription.human.ToDictionary(x => x.humanName, x => x.boneName));
      SceneManager.MoveGameObjectToScene(fe.go, cena); fe.raiz.position = Vector3.zero; fe.raiz.rotation = Quaternion.identity;
      var an = fe.go.GetComponent<Animator>(); if (an == null) an = fe.go.AddComponent<Animator>(); an.avatar = avFbx;
      var cf = Tocar("ATUAL no avatar do FBX", fe, antigo, N); float a1, a2, a3, a4; L(Medir(cf, out a1, out a2, out a3, out a4));
    }
    float cEn, cDn, dsn, hqn; L(Medir(cn, out cEn, out cDn, out dsn, out hqn));
    float errQ = 0; for (int i = 0; i <= N; i++) errQ = Mathf.Max(errQ, (cn.quad[i] - bl.quad[i]).magnitude);
    if (errQ > 0.02f) L($"AVISO: quadril {errQ * 1000:0} mm do Blender");
    L($"NOVO: erro máx. dos pontos da perna × Blender {errMax * 1000:0.0} mm; quadril × Blender {errQ * 1000:0.0} mm; músculos fora de ±1: {mus.SelectMany(m => m).Count(v => Mathf.Abs(v) > 1f)}");
    MaioresMudancas(antigo, novo);

    // 5) portões
    var falhas = new List<string>();
    if (errMax > TOL_ERRO) falhas.Add($"erro {errMax * 1000:0.0} mm > {TOL_ERRO * 1000} mm");
    if (Mathf.Abs(cEn - cEb) > TOL_CENTRO || Mathf.Abs(cDn - cDb) > TOL_CENTRO) falhas.Add($"centros {F(cEn)}/{F(cDn)} × Blender {F(cEb)}/{F(cDb)}");
    float tolDs = Mathf.Max(TOL_DESLIZE, dsb + 0.003f);   // o próprio Blender medido do mesmo jeito (tornozelo ±6 mm) entra na conta
    if (dsn > tolDs) falhas.Add($"deslize {dsn * 100:0.0} cm > {tolDs * 100:0.0} cm (Blender {dsb * 100:0.0} cm)");
    if (Mathf.Abs(hqn - hqb) > TOL_QUADRIL) falhas.Add($"quadril {hqn:0.000} × {hqb:0.000} m");
    if (falhas.Count > 0) return "T17_GERADOR=ERRO portões: " + string.Join("; ", falhas) + " (nada gravado)";

    // 6) grava no MESMO asset (GUID igual) e confere o que ficou no disco
    novo.name = "andar_jogador"; EditorUtility.CopySerialized(novo, antigo); antigo.name = "andar_jogador";
    EditorUtility.SetDirty(antigo); AssetDatabase.SaveAssets(); AssetDatabase.ImportAsset(ANIM, ImportAssetOptions.ForceSynchronousImport);
    var gravado = AssetDatabase.LoadAssetAtPath<AnimationClip>(ANIM);
    TPose(chk); var cg = Tocar("GRAVADO", chk, gravado, N); float g1, g2, g3, g4; L(Medir(cg, out g1, out g2, out g3, out g4));
    if (Mathf.Abs(g1 - cEb) > TOL_CENTRO || Mathf.Abs(g2 - cDb) > TOL_CENTRO || g3 > tolDs) return "T17_GERADOR=ERRO o asset gravado não confere (desfazer!)";
    return $"T17_GERADOR=OK andar_jogador.anim regerado no avatar {avReal.name}: centros {F(g1)}/{F(g2)} m (Blender {F(cEb)}/{F(cDb)}; antes {F(cEa)}/{F(cDa)}), deslize máx {g3 * 100:0.0} cm (antes {dsa * 100:0.0}), erro pés {errMax * 1000:0.0} mm";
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
    var c = new AnimationClip { frameRate = FPS, name = "andar_jogador" };
    var feitos = new HashSet<string>();
    System.Action<string, System.Func<int, float>> Curva = (attr, f) => {
      var k = new Keyframe[N + 1]; for (int i = 0; i <= N; i++) k[i] = new Keyframe(i / FPS, f(i));
      var ac = new AnimationCurve(k);
      for (int i = 0; i <= N; i++) { AnimationUtility.SetKeyLeftTangentMode(ac, i, AnimationUtility.TangentMode.ClampedAuto); AnimationUtility.SetKeyRightTangentMode(ac, i, AnimationUtility.TangentMode.ClampedAuto); }
      AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve("", typeof(Animator), attr), ac); feitos.Add(attr);
    };
    for (int i = 1; i <= N; i++) if (Quaternion.Dot(br[i], br[i - 1]) < 0) br[i] = new Quaternion(-br[i].x, -br[i].y, -br[i].z, -br[i].w);
    // laço exato: último quadro = primeiro
    mus[N] = (float[])mus[0].Clone(); bp[N] = bp[0]; br[N] = br[0];
    Curva("RootT.x", i => bp[i].x); Curva("RootT.y", i => bp[i].y); Curva("RootT.z", i => bp[i].z);
    Curva("RootQ.x", i => br[i].x); Curva("RootQ.y", i => br[i].y); Curva("RootQ.z", i => br[i].z); Curva("RootQ.w", i => br[i].w);
    for (int m = 0; m < HumanTrait.MuscleCount; m++) { int mm = m; Curva(AttrMusculo(HumanTrait.MuscleName[m]), i => mus[i][mm]); }
    foreach (var b in AnimationUtility.GetCurveBindings(antigo))   // alvos de IK (LeftFootT…): o jogo toca sem Foot IK; ficam como estavam
      if (!feitos.Contains(b.propertyName)) AnimationUtility.SetEditorCurve(c, b, AnimationUtility.GetEditorCurve(antigo, b));
    AnimationUtility.SetAnimationClipSettings(c, AnimationUtility.GetAnimationClipSettings(antigo));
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
