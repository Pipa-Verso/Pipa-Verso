// 26/11/2026 (TORNOZELO_JOGADOR): o JOGADOR andando e correndo em RAMPA e em ESCADA, para a classe Biomecanica (0 fora) e o tornozelo −35…+20 em todos os quadros.
// Gerado do jb_medir.cs (mesmos ossos, mesmo csv): grava por quadro, na pose final, os ossos que a classe usa; a conta é do jb_analisar.py.
// x = "<tag>". Trechos (o jogador é levado por Jogo.DirTeste/CorrerTeste, em linha reta):
//   rampa (Rampa_LN_Sul, x −60, z 165 -> 175, 0 -> 25 cm): sobe andando, desce andando, sobe correndo, desce correndo;
//   escada (o lance de 3 degraus ou mais mais perto da rampa, PipaVerse.Escadas.Todas): sobe andando, desce andando, sobe correndo, desce correndo.
// Depois de cada teleporte espera 3 s; se o jogador não estiver no chão (área não carregada) o trecho é PULADO e o .fim diz.
// Saída: medidas/jb_<tag>.csv e medidas/jb_<tag>.fim (quadros por trecho e o que foi pulado).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization; using System.Reflection; using System.Text;
public static class Script { const string ARG = "x";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static readonly CultureInfo CI = CultureInfo.InvariantCulture;
  const float DUR = 8f, RAIO = 10f;
  // nome na classe Biomecanica -> osso humanoide (Spine2 = peito: UpperChest, senão Chest — igual à porta p04_biomec.cs)
  static readonly (string nome, HumanBodyBones hb)[] OS = {
    ("Hips", HumanBodyBones.Hips), ("Spine2", HumanBodyBones.UpperChest), ("Neck", HumanBodyBones.Neck), ("Head", HumanBodyBones.Head),
    ("RightUpLeg", HumanBodyBones.RightUpperLeg), ("RightLeg", HumanBodyBones.RightLowerLeg), ("RightFoot", HumanBodyBones.RightFoot), ("RightToeBase", HumanBodyBones.RightToes),
    ("LeftUpLeg", HumanBodyBones.LeftUpperLeg), ("LeftLeg", HumanBodyBones.LeftLowerLeg), ("LeftFoot", HumanBodyBones.LeftFoot), ("LeftToeBase", HumanBodyBones.LeftToes),
    ("RightArm", HumanBodyBones.RightUpperArm), ("RightForeArm", HumanBodyBones.RightLowerArm), ("RightHand", HumanBodyBones.RightHand), ("RightHandMiddle1", HumanBodyBones.RightMiddleProximal),
    ("LeftArm", HumanBodyBones.LeftUpperArm), ("LeftForeArm", HumanBodyBones.LeftLowerArm), ("LeftHand", HumanBodyBones.LeftHand), ("LeftHandMiddle1", HumanBodyBones.LeftMiddleProximal) };
  static readonly string[] FASES = { "andar_sem_pipa", "correr", "empinar_parado", "puxar_linha", "andar_com_pipa", "andar_forcado" };   // andar_forcado: TemAndarNovo desligado no teste -> o jogador toca "andar"
  static readonly float[] AQUECE = { 2.5f, 2.5f, 7f, 1.5f, 2.5f, 3f };

  static Animator an; static Transform raiz; static Transform[] T; static PipaVerse.Jogador jog; static PipaVerse.Jogo jogo; static object pipa, entrada;
  static PropertyInfo pTem; static MethodInfo mAcao; static FieldInfo fEstadoPipa, fEmpinando;
  static StringBuilder sb; static string tag, id; static int ultimo, iFase, passada, nPassadas; static float tFase, ang; static bool gravando, proto; static PipaVerse.LimiteTornozeloJogador lim; static FieldInfo fAndarNovo;
  static readonly Dictionary<string, int> conta = new Dictionary<string, int>(); static string erro = "";
  // ---- repouso do Avatar (mesma conta da porta p04_biomec.cs)
  static Vector3[] P0; static Quaternion[] R0; static Vector3 f0, r0, u0;
  static void Repouso() {
    var sk = new Dictionary<string, SkeletonBone>(); foreach (var b in an.avatar.humanDescription.skeleton) sk[b.name] = b;
    P0 = new Vector3[T.Length]; R0 = new Quaternion[T.Length];
    for (int k = 0; k < T.Length; k++) { if (T[k] == null) continue; var c = new List<Transform>(); for (var x = T[k]; x != null && x != raiz; x = x.parent) c.Add(x);
      var m = Matrix4x4.identity; for (int i = c.Count - 1; i >= 0; i--) { var x = c[i]; m = sk.TryGetValue(x.name, out var s) ? m * Matrix4x4.TRS(s.position, s.rotation, s.scale) : m * Matrix4x4.TRS(x.localPosition, x.localRotation, x.localScale); }
      P0[k] = m.GetColumn(3); R0[k] = m.rotation; }
    u0 = (P0[2] - P0[0]).normalized; r0 = P0[4] - P0[8]; r0 = (r0 - u0 * Vector3.Dot(r0, u0)).normalized; f0 = Vector3.Cross(r0, u0).normalized;
    if (Vector3.Dot(P0[7] - P0[6], f0) < 0) { f0 = -f0; r0 = -r0; }
  }
  static object Get(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  static string N(float v) => v.ToString("0.#####", CI);
  static void Linha(string fase, bool repouso) {
    sb.Append(Time.frameCount).Append(';').Append(N(Time.time)).Append(';').Append(fase).Append(';');
    if (repouso) sb.Append("-;-;0;0;-;0;0;-;-;");
    else { string anim = jog.personagem != null ? jog.personagem.Animacao : "-"; object ac = "-"; try { ac = mAcao != null ? mAcao.Invoke(jogo, null) : "-"; } catch { }
      object tem = "?"; try { tem = pTem != null ? pTem.GetValue(null) : "?"; } catch { }
      sb.Append(string.IsNullOrEmpty(anim) ? "-" : anim).Append(';').Append(string.IsNullOrEmpty(jog.PoseClipe) ? "-" : jog.PoseClipe).Append(';').Append(N(jog.PosePeso)).Append(';').Append(N(jog.PosePesoPernas)).Append(';')
        .Append(tem).Append(';').Append(N(jog.speed)).Append(';').Append(jog.grounded ? 1 : 0).Append(';').Append(ac).Append(';').Append(fEstadoPipa != null && pipa != null ? fEstadoPipa.GetValue(pipa) : "-").Append(';'); }
    var ri = Quaternion.Inverse(raiz.rotation);
    for (int k = 0; k < T.Length; k++) { Vector3 p; Quaternion q;
      if (T[k] == null) { sb.Append("nan;nan;nan;nan;nan;nan;nan;"); continue; }
      if (repouso) { p = P0[k]; q = R0[k]; } else { p = raiz.InverseTransformPoint(T[k].position); q = ri * T[k].rotation; }
      sb.Append(N(p.x)).Append(';').Append(N(p.y)).Append(';').Append(N(p.z)).Append(';').Append(N(q.x)).Append(';').Append(N(q.y)).Append(';').Append(N(q.z)).Append(';').Append(N(q.w)).Append(';'); }
    // mundo: raiz e altura dos pés/dedos (para ver se a correção tira o pé do chão)
    if (repouso) sb.Append("0;0;0;0;0;0;0");
    else { var rp = raiz.position; sb.Append(N(rp.x)).Append(';').Append(N(rp.y)).Append(';').Append(N(rp.z)).Append(';').Append(N(T[6].position.y)).Append(';').Append(N(T[7].position.y)).Append(';').Append(N(T[10].position.y)).Append(';').Append(N(T[11].position.y)); }
    sb.Append('\n');
  }
  // ---------------------------------------------------------------- NPCs humanos perto tocando "andar" (ordem do coordenador: 3 NPCs ao vivo)
  class Npc { public string nome; public PipaVerse.Personagem p; public Animator an; public Transform raiz; public Transform[] T; public int n; }
  static readonly List<Npc> npcs = new List<Npc>(); static StringBuilder sbN; static float tBusca; static readonly HashSet<int> vistos = new HashSet<int>();
  static void BuscarNpcs() {
    foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
      if (p == null || p == jog.personagem || vistos.Contains(p.GetInstanceID()) || npcs.Count >= 16) continue;
      if ((p.transform.position - jog.transform.position).sqrMagnitude > 60f * 60f) continue;
      var mor = p.GetComponentInParent<PipaVerse.Morador>(); var pes = mor != null ? mor.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>() : p.GetComponentInParent<PipaVerse.Avatares.PesNoChaoNpc>();
      var f = pes != null ? pes.GetType().GetField("anim", BindingFlags.NonPublic | BindingFlags.Instance) : null; var a = (f != null ? f.GetValue(pes) as Animator : null) ?? p.Animator;
      if (a == null || a.avatar == null || !a.avatar.isHuman) continue;
      var n = new Npc { nome = p.name.Replace(';', ','), p = p, an = a, raiz = a.transform, T = new Transform[OS.Length] }; bool ok = true;
      for (int k = 0; k < OS.Length; k++) n.T[k] = a.GetBoneTransform(OS[k].hb); if (n.T[1] == null) n.T[1] = a.GetBoneTransform(HumanBodyBones.Chest);
      for (int k = 0; k < OS.Length; k++) if (k != 15 && k != 19 && n.T[k] == null) ok = false; if (!ok) continue;
      // repouso do Avatar deste NPC
      var sk = new Dictionary<string, SkeletonBone>(); foreach (var b in a.avatar.humanDescription.skeleton) sk[b.name] = b;
      sbN.Append(Time.frameCount).Append(';').Append(N(Time.time)).Append(";REST:").Append(n.nome).Append(";-;-;0;0;-;0;0;-;-;");
      for (int k = 0; k < OS.Length; k++) { if (n.T[k] == null) { sbN.Append("nan;nan;nan;nan;nan;nan;nan;"); continue; } var c = new List<Transform>(); for (var x = n.T[k]; x != null && x != n.raiz; x = x.parent) c.Add(x);
        var m = Matrix4x4.identity; for (int i = c.Count - 1; i >= 0; i--) { var x = c[i]; m = sk.TryGetValue(x.name, out var sb2) ? m * Matrix4x4.TRS(sb2.position, sb2.rotation, sb2.scale) : m * Matrix4x4.TRS(x.localPosition, x.localRotation, x.localScale); }
        Vector3 p0 = m.GetColumn(3); var q0 = m.rotation; sbN.Append(N(p0.x)).Append(';').Append(N(p0.y)).Append(';').Append(N(p0.z)).Append(';').Append(N(q0.x)).Append(';').Append(N(q0.y)).Append(';').Append(N(q0.z)).Append(';').Append(N(q0.w)).Append(';'); }
      sbN.Append("0;0;0;0;0;0;0\n"); npcs.Add(n); vistos.Add(p.GetInstanceID()); }
  }
  static void GravarNpcs() {
    if (Time.time - tBusca > 2f) { tBusca = Time.time; try { BuscarNpcs(); } catch (System.Exception x) { erro = "npcs: " + x.Message; } }
    foreach (var n in npcs) { if (n.p == null || n.an == null || !n.an.isActiveAndEnabled || n.n >= 500) continue; var anim = n.p.Animacao; if (string.IsNullOrEmpty(anim) || !anim.StartsWith("andar")) continue;
      n.n++; sbN.Append(Time.frameCount).Append(';').Append(N(Time.time)).Append(";npc:").Append(n.nome).Append(';').Append(anim).Append(";-;0;0;-;0;1;-;-;"); var ri = Quaternion.Inverse(n.raiz.rotation);
      for (int k = 0; k < OS.Length; k++) { if (n.T[k] == null) { sbN.Append("nan;nan;nan;nan;nan;nan;nan;"); continue; } var p = n.raiz.InverseTransformPoint(n.T[k].position); var q = ri * n.T[k].rotation;
        sbN.Append(N(p.x)).Append(';').Append(N(p.y)).Append(';').Append(N(p.z)).Append(';').Append(N(q.x)).Append(';').Append(N(q.y)).Append(';').Append(N(q.z)).Append(';').Append(N(q.w)).Append(';'); }
      var rp = n.raiz.position; sbN.Append(N(rp.x)).Append(';').Append(N(rp.y)).Append(';').Append(N(rp.z)).Append(';').Append(N(n.T[6].position.y)).Append(';').Append(N(n.T[7].position.y)).Append(';').Append(N(n.T[10].position.y)).Append(';').Append(N(n.T[11].position.y)).Append('\n'); }
  }
  class Seg { public string nome; public Vector3 S, dir; public float dur; public bool correr, tp; }
  static readonly List<Seg> SEG = new List<Seg>(); static int iSeg; static float tSeg; static int estado; static string relT = "";
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    tag = ARG.Split(' ')[0]; erro = ""; relT = "";
    jog = PipaVerse.Jogador.Atual; jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jog == null || jogo == null) return "sem Jogador/Jogo";
    var avj = Get(jogo, "avatarJogador") as PipaVerse.Avatares.AvatarJogador;
    an = avj != null ? avj.AnimatorVisivel : null; if (an == null || an.avatar == null || !an.avatar.isHuman) return "sem o avatar visível humanoide do jogador";
    if (jog.personagem == null || jog.personagem.Animator != an) return "o Animator visível NÃO é o do Personagem do jogador";
    raiz = an.transform; T = new Transform[OS.Length];
    for (int k = 0; k < OS.Length; k++) T[k] = an.GetBoneTransform(OS[k].hb);
    if (T[1] == null) T[1] = an.GetBoneTransform(HumanBodyBones.Chest);
    for (int k = 0; k < OS.Length; k++) if (k != 15 && k != 19 && T[k] == null) return "esqueleto incompleto: falta " + OS[k].nome;
    Repouso();
    pTem = typeof(PipaVerse.Jogador).GetProperty("TemAndarNovo", F); mAcao = typeof(PipaVerse.Jogo).GetMethod("AcaoPipa", F, null, System.Type.EmptyTypes, null);
    pipa = Get(jogo, "pipa"); fEstadoPipa = pipa != null ? pipa.GetType().GetField("state", F) : null;
    sb = new StringBuilder("quadro;t;fase;anim;pose_clipe;pose_peso;pose_peso_pernas;tem_andar_novo;vel;no_chao;acao_pipa;estado_pipa;");
    foreach (var o in OS) foreach (var s in new[] { "px", "py", "pz", "qx", "qy", "qz", "qw" }) sb.Append(o.nome).Append('_').Append(s).Append(';');
    sb.Append("raiz_x;raiz_y;raiz_z;RightFoot_y;RightToeBase_y;LeftFoot_y;LeftToeBase_y\n");
    Linha("REST", true);
    SEG.Clear(); conta.Clear();
    var r0 = new Vector3(-60f, 0.6f, 165f);
    SEG.Add(new Seg { nome = "rampa_sobe_andando", S = r0, dir = Vector3.forward, dur = 3.8f, tp = true });
    SEG.Add(new Seg { nome = "rampa_desce_andando", dir = Vector3.back, dur = 3.8f });
    SEG.Add(new Seg { nome = "rampa_sobe_correndo", dir = Vector3.forward, dur = 1.6f, correr = true });
    SEG.Add(new Seg { nome = "rampa_desce_correndo", dir = Vector3.back, dur = 1.6f, correr = true });
    string esc = "sem escada (Escadas.Todas vazio)";
    try { var e = PipaVerse.Escadas.Todas.Where(x => x.degraus >= 3).OrderBy(x => (x.Ponto((x.sIni + x.sFim) * 0.5f, 0f, x.baseY) - r0).sqrMagnitude).FirstOrDefault();
      if (e != null) { float L = (e.sFim - e.sIni) + 3f; var pe = e.Ponto(e.sIni - 1.5f, 0f, e.baseY + 0.3f); var topo = e.Ponto(e.sFim + 1.5f, 0f, e.Topo + 0.3f); var d = e.Dir.normalized;
        esc = $"lance {e.id}, {e.degraus} degraus, pé em {pe:F1}, {L:F1} m";
        SEG.Add(new Seg { nome = "escada_sobe_andando", S = pe, dir = d, dur = Mathf.Min(12f, L / 0.55f), tp = true });
        SEG.Add(new Seg { nome = "escada_desce_andando", S = topo, dir = -d, dur = Mathf.Min(12f, L / 0.55f), tp = true });
        SEG.Add(new Seg { nome = "escada_sobe_correndo", S = pe, dir = d, dur = Mathf.Min(8f, L / 1.2f), correr = true, tp = true });
        SEG.Add(new Seg { nome = "escada_desce_correndo", S = topo, dir = -d, dur = Mathf.Min(8f, L / 1.2f), correr = true, tp = true }); } }
    catch (System.Exception x) { esc = "escada: " + x.Message; }
    iSeg = -1; estado = 0; id = System.Guid.NewGuid().ToString(); SessionState.SetString("jb_terreno", id);
    System.IO.File.Delete(PASTA + "jb_" + tag + ".fim");
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return $"jb_terreno {tag}: {SEG.Count} trechos; rampa em {r0:F0}; {esc}";
  }
  static void Parar() { PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false; Time.timeScale = 1f; }
  static void Fim() {
    EditorApplication.update -= Tick; Parar();
    System.IO.File.WriteAllText(PASTA + "jb_" + tag + ".csv", sb.ToString());
    System.IO.File.WriteAllText(PASTA + "jb_" + tag + ".fim", "quadros por trecho (com andar/correr tocando e o corpo a mais de 0,3 m/s): " + string.Join(", ", conta.Select(kv => kv.Key + "=" + kv.Value)) + (relT != "" ? " | " + relT : "") + (erro != "" ? " | ERRO: " + erro : "") + "\n");
  }
  // 26/11 02:15: no Play das 02:02 o jogador ficou PARADO na rampa (5 de 72 quadros andando: a direção fixa batia em alguma coisa). Agora, em cada trecho:
  //  - o jogo roda em câmera lenta (0,35× andando, 0,2× correndo) para dar 70 quadros ou mais mesmo num trecho de 4 m;
  //  - se em 1,2 s reais o corpo não passar de 0,4 m/s, a direção gira 90° (até 3 vezes) e o .fim diz qual serviu;
  //  - o trecho só fecha com 70 quadros VÁLIDOS (clipe andar*/correr* tocando e corpo a mais de 0,3 m/s) ou no teto de 14 s reais; a subida/descida em Y fica no .fim.
  static double tReal, tDir; static int giros, validos; static Vector3 dirAgora; static float yMin, yMax;
  static void Tick() {
    if (SessionState.GetString("jb_terreno", "") != id || !EditorApplication.isPlaying) { EditorApplication.update -= Tick; Parar(); return; }
    if (Time.frameCount == ultimo) return; ultimo = Time.frameCount;
    if (an == null || jog == null) { erro = "avatar sumiu"; Fim(); return; }
    double agora = EditorApplication.timeSinceStartup;
    if (estado == 0) {   // próximo trecho
      iSeg++; if (iSeg >= SEG.Count) { Fim(); return; }
      var s = SEG[iSeg]; Parar(); tReal = agora;
      if (s.tp) { jog.Teleportar(s.S); estado = 1; } else { estado = 2; Comecar(s, agora); }
      return; }
    var seg = SEG[iSeg];
    if (estado == 1) {   // depois do teleporte: 3 s reais para o chão carregar
      if (agora - tReal < 3.0) return;
      if (!jog.grounded || (jog.transform.position - seg.S).magnitude > 6f) { relT += $"PULADO {seg.nome}: sem chão em {seg.S:F1} (jogador em {jog.transform.position:F1}, no chão={jog.grounded}); "; estado = 0; return; }
      estado = 2; Comecar(seg, agora); return; }
    Time.timeScale = seg.correr ? 0.2f : 0.35f;
    PipaVerse.Jogo.DirTeste = dirAgora; PipaVerse.Jogo.CorrerTeste = seg.correr;
    string anim = jog.personagem != null ? (jog.personagem.Animacao ?? "") : ""; bool valido = jog.speed > 0.3f && (anim.StartsWith("andar") || anim.StartsWith("correr"));
    Linha(seg.nome, false); float y = jog.transform.position.y; if (y < yMin) yMin = y; if (y > yMax) yMax = y;
    if (valido) { validos++; conta[seg.nome] = validos; }
    if (!seg.nome.StartsWith("escada") && agora - tDir > 1.2 && jog.speed < 0.4f && giros < 3) { giros++; dirAgora = Quaternion.AngleAxis(90f, Vector3.up) * dirAgora; tDir = agora; relT += $"{seg.nome}: girei a direção ({giros}×); "; }
    if (validos >= 70 || agora - tReal > 14.0) { relT += $"{seg.nome}: {validos} quadros válidos, direção ({dirAgora.x:F0}; {dirAgora.z:F0}), Y de {yMin:F2} a {yMax:F2} m; "; estado = 0; }
  }
  static void Comecar(Seg s, double agora) { tReal = agora; tDir = agora; giros = 0; validos = 0; dirAgora = s.dir; yMin = float.MaxValue; yMax = float.MinValue; if (!conta.ContainsKey(s.nome)) conta[s.nome] = 0; }
}
