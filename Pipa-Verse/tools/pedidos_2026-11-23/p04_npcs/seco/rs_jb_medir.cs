// 25/11/2026 (JOGADOR-BIO): medidor AO VIVO da biomecânica do JOGADOR (LEI DO EDUARDO, CLAUDE.md; tools/animacao/biomecanica.py).
// Em Play, na cidade, dirige o jogador pelos ganchos de teste do Jogo (DirTeste/CorrerTeste) e grava POR QUADRO, depois de todos os LateUpdate
// (a pose que vai para a tela), a posição e a rotação dos ossos que a classe Biomecanica usa, no referencial da raiz do avatar VISÍVEL, mais:
// fase, clipe do Personagem (Animacao), PoseClipe/PosePeso/PesoPernas (pose calculada do empinar), TemAndarNovo, velocidade, AcaoPipa e estado da pipa.
// A conta dos ângulos NÃO é feita aqui: tools/pedidos_2026-11-23/p04_npcs/jb_analisar.py roda a própria classe Biomecanica sobre este CSV.
// Fases (8 s cada, com aquecimento antes, gravado como "trans:<fase>"): andar_sem_pipa, correr, empinar_parado, puxar_linha, andar_com_pipa.
// x = "<tag> <x> <y> <z> [proto]"  — tp do jogador para (x,y,z) antes de começar. "proto": repete as 5 fases com o limitador de PROTÓTIPO
//         (Application.onBeforeRender, depois de todos os LateUpdate; nada em Assets) para provar a correção antes de escrevê-la no jogo.
// Saída: medidas/jb_<tag>.csv e medidas/jb_<tag>.fim (resumo: quadros por fase). Consultar: ARG "status".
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
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(' ');
    if (a[0] == "status") return $"jb status: tag={tag} passada={passada}/{nPassadas} fase={(iFase < FASES.Length ? FASES[iFase] : "fim")} gravando={gravando} t={Time.time - tFase:F1} erro={erro} fim={System.IO.File.Exists(PASTA + "jb_" + tag + ".fim")}";
    tag = a[0]; proto = a.Length > 4 && a[4] == "proto"; nPassadas = proto ? 2 : 1; erro = "";
    jog = PipaVerse.Jogador.Atual; jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jog == null || jogo == null) return "sem Jogador/Jogo";
    var avj = Get(jogo, "avatarJogador") as PipaVerse.Avatares.AvatarJogador;   // o AvatarJogador do JOGADOR é o do Jogo (JogoDemo.cs:34/147); os NPCs têm o deles
    an = avj != null ? avj.AnimatorVisivel : null; if (an == null || an.avatar == null || !an.avatar.isHuman) return "sem o avatar visível humanoide do jogador";
    if (jog.personagem == null || jog.personagem.Animator != an) return "o Animator visível NÃO é o do Personagem do jogador";
    lim = an.GetComponentInParent<PipaVerse.LimiteTornozeloJogador>(); if (lim == null) lim = avj.Raiz != null ? avj.Raiz.GetComponent<PipaVerse.LimiteTornozeloJogador>() : null;
    raiz = an.transform; T = new Transform[OS.Length];
    for (int k = 0; k < OS.Length; k++) T[k] = an.GetBoneTransform(OS[k].hb);
    if (T[1] == null) T[1] = an.GetBoneTransform(HumanBodyBones.Chest);
    for (int k = 0; k < OS.Length; k++) if (k != 15 && k != 19 && T[k] == null) return "esqueleto incompleto: falta " + OS[k].nome;
    Repouso();
    pTem = typeof(PipaVerse.Jogador).GetProperty("TemAndarNovo", F); mAcao = typeof(PipaVerse.Jogo).GetMethod("AcaoPipa", F, null, System.Type.EmptyTypes, null);
    pipa = Get(jogo, "pipa"); entrada = Get(jogo, "entrada"); fEstadoPipa = pipa != null ? pipa.GetType().GetField("state", F) : null; fEmpinando = typeof(PipaVerse.Jogo).GetField("empinando", F);
    fAndarNovo = typeof(PipaVerse.Jogador).GetField("andarNovo", F);
    PipaVerse.LimiteTornozeloJogador.Ligado = !proto;   // com "proto": 1ª passada com os limites da perna DESLIGADOS (= HEAD), 2ª LIGADOS
    PipaVerse.LimiteTornozeloJogador.CorrecoesQuadrilExt = PipaVerse.LimiteTornozeloJogador.CorrecoesQuadrilRot = PipaVerse.LimiteTornozeloJogador.CorrecoesJoelhoRot = 0; PipaVerse.LimiteTornozeloJogador.CorrecoesComCruDentro = PipaVerse.LimiteTornozeloJogador.SemSolucao = 0;
    jog.Teleportar(new Vector3(float.Parse(a[1], CI), float.Parse(a[2], CI), float.Parse(a[3], CI)));
    sb = new StringBuilder("quadro;t;fase;anim;pose_clipe;pose_peso;pose_peso_pernas;tem_andar_novo;vel;no_chao;acao_pipa;estado_pipa;");
    foreach (var o in OS) foreach (var s in new[] { "px", "py", "pz", "qx", "qy", "qz", "qw" }) sb.Append(o.nome).Append('_').Append(s).Append(';');
    sb.Append("raiz_x;raiz_y;raiz_z;RightFoot_y;RightToeBase_y;LeftFoot_y;LeftToeBase_y\n");
    string cab = sb.ToString(); Linha("REST", true); sbN = new StringBuilder(cab); npcs.Clear(); vistos.Clear(); tBusca = -10f;
    conta.Clear(); passada = 1; iFase = -1; tFase = Time.time; gravando = false; ang = 0f;   // iFase −1: 4 s parado depois do tp (chão carregado)
    id = System.Guid.NewGuid().ToString(); SessionState.SetString("jb_medir", id);
    System.IO.File.Delete(PASTA + "jb_" + tag + ".fim");
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return $"jb {tag}: avatar {an.name}, peito={T[1].name}, antebraço D={T[13].name}, dedo médio D={(T[15] != null ? T[15].name : "NÃO HÁ")}, passadas={nPassadas}, jogador em {jog.transform.position:F1}, TemAndarNovo={(pTem != null ? pTem.GetValue(null) : "?")}, raiz do avatar a {Vector3.Distance(raiz.position, jog.transform.position):F2} m do jogador, limite={(lim != null ? lim.name + " an=" + (lim.an == an) + " pes=" + (lim.pes != null) : "NÃO ACHADO")}";
  }
  static void Soltar() { if (fAndarNovo != null) fAndarNovo.SetValue(null, 1); PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false; Puxar(false); }
  static void Puxar(bool on) { try { var e = entrada as PipaVerse.Entrada; if (e == null) return; if (on) { e.touchMode = true; e.toqueSegurando.Add("puxar"); } else { e.toqueSegurando.Remove("puxar"); e.touchMode = false; } } catch (System.Exception x) { erro = "puxar: " + x.Message; } }
  static void Lancar() { try { var p = pipa as PipaVerse.Pipa; if (p == null) { erro = "sem pipa"; return; } if (!p.Active) { p.Lancar(jog.PosicaoMao()); fEmpinando.SetValue(jogo, true); } } catch (System.Exception x) { erro = "lançar: " + x.Message; } }
  static void Entrar(int i) {   // liga os comandos da fase
    Soltar();
    if (i == 2) Lancar();
    if (i == 3) { Lancar(); Puxar(true); }
    if (i == 4) Lancar();
    if (i == 5) { try { var p = pipa as PipaVerse.Pipa; if (p != null && p.InWorld) p.Guardar(); fEmpinando.SetValue(jogo, false); } catch (System.Exception x) { erro = "guardar: " + x.Message; } fAndarNovo.SetValue(null, 0); }
  }
  static void Tick() {
    if (SessionState.GetString("jb_medir", "") != id || !EditorApplication.isPlaying) { EditorApplication.update -= Tick; Soltar(); PipaVerse.LimiteTornozeloJogador.Ligado = true; return; }
    if (Time.frameCount == ultimo) return; ultimo = Time.frameCount;
    if (an == null || jog == null) { erro = "avatar sumiu"; Fim(); return; }
    if (passada == 1) GravarNpcs();
    float t = Time.time - tFase;
    if (iFase < 0) { if (t >= 3f) { iFase = 0; tFase = Time.time; gravando = false; Entrar(0); } return; }
    // direção: círculo de RAIO m (ω = v / RAIO) nas fases que andam
    if (iFase == 0 || iFase == 1 || iFase == 4 || iFase == 5) { ang += Mathf.Max(jog.speed, 1f) / RAIO * Time.deltaTime; PipaVerse.Jogo.DirTeste = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)); PipaVerse.Jogo.CorrerTeste = iFase == 1; }
    string nome = FASES[iFase] + (passada == 2 ? "+limite" : "");
    if (!gravando) { Linha("trans:" + nome, false); if (t >= AQUECE[iFase]) { gravando = true; tFase = Time.time; } return; }
    Linha(nome, false); conta[nome] = conta.TryGetValue(nome, out var n) ? n + 1 : 1;
    if (t < DUR) return;
    iFase++; tFase = Time.time; gravando = false;
    if (iFase >= FASES.Length) {
      if (passada < nPassadas) {   // 2ª passada: recolhe a pipa (some na hora), liga o protótipo e repete
        passada++; iFase = -1; Soltar(); try { var p = pipa as PipaVerse.Pipa; if (p != null && p.InWorld) p.Guardar(); fEmpinando.SetValue(jogo, false); } catch (System.Exception x) { erro = "guardar: " + x.Message; }
        PipaVerse.LimiteTornozeloJogador.Ligado = true; return; }
      Fim(); return; }
    Entrar(iFase);
  }
  static void Fim() {
    EditorApplication.update -= Tick; Soltar(); PipaVerse.LimiteTornozeloJogador.Ligado = true;
    System.IO.File.WriteAllText(PASTA + "jb_" + tag + ".csv", sb.ToString());
    System.IO.File.WriteAllText(PASTA + "jb_" + tag + "_npcs.csv", sbN.ToString());
    System.IO.File.WriteAllText(PASTA + "jb_" + tag + ".fim", "quadros por fase: " + string.Join(", ", conta.Select(kv => kv.Key + "=" + kv.Value)) + (erro != "" ? " | ERRO: " + erro : "") + " | NPCs com andar: " + string.Join(", ", npcs.Where(x => x.n > 0).Select(x => x.nome + "=" + x.n)) + $" | limite agiu: quadril_ext {PipaVerse.LimiteTornozeloJogador.CorrecoesQuadrilExt}, quadril_rot {PipaVerse.LimiteTornozeloJogador.CorrecoesQuadrilRot}, joelho_rot {PipaVerse.LimiteTornozeloJogador.CorrecoesJoelhoRot}; correções com o valor cru DENTRO da lei {PipaVerse.LimiteTornozeloJogador.CorrecoesComCruDentro}; sem solução {PipaVerse.LimiteTornozeloJogador.SemSolucao}\n");
  }
}
