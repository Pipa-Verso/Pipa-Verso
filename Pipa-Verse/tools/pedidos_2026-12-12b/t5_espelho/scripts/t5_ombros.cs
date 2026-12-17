// T5 (pedido 12/12b), item "Ombros invertido?" — SÓ MEDE no Play (quarto, sem gravar). Não grava nada no projeto.
// Abre "O espelho" (se fechado), Corpo > Medidas, põe "Ombros" (Body_ShoulderBroadness) em −1, 0, +1 e em cada valor mede:
//  distância mundial LeftShoulder↔RightShoulder, LeftArm↔RightArm (UpperArm), mãos; ângulo braço×tronco (UpperArm→ForeArm contra
//  o "para baixo" do tronco); largura da malha do tronco na altura do ombro (vértices fora dos ossos do braço, como o SemPenetracao);
//  estado do SemPenetracao (ativo, pronto, perfil na faixa do ombro e do cotovelo/mão) e quanto ele abre o braço: o mesmo quadro
//  medido com ele ligado e com ele desligado por 3 quadros (só em memória do Play; volta ligado). Foto de frente de cada valor.
// Saída: tools/pedidos_2026-12-12b/t5_espelho/ombros/ombros.txt + ombros_<valor>.png
using System; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.UI; using UnityEditor;
public static class Script {
  const BindingFlags P = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  const string Pasta = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t5_espelho/ombros/";
  const string ID = "Body_ShoulderBroadness";
  static PipaVerse.Demo.CriacaoGenies cri; static PipaVerse.Avatares.AvatarJogador av; static Type T = typeof(PipaVerse.Demo.CriacaoGenies);
  static PipaVerse.Avatares.SemPenetracao sp; static Animator anim;
  static List<(int espera, Action a)> passos = new List<(int, Action)>(); static int conta; static StringBuilder log = new StringBuilder();
  static Dictionary<string, List<float>> amostras = new Dictionary<string, List<float>>();

  static Transform B(HumanBodyBones b) => anim.GetBoneTransform(b);
  static void Sub(string id) {
    var tAba = T.GetNestedType("Aba", BindingFlags.NonPublic);
    T.GetMethod("MudarAba", P).Invoke(cri, new[] { Enum.ToObject(tAba, 0) });
    T.GetMethod("MudarSub", P).Invoke(cri, new object[] { id });
  }
  static Slider Ombros() => UnityEngine.Object.FindObjectsByType<Slider>(FindObjectsSortMode.None)
      .FirstOrDefault(s => s.name == "deslizante" && s.isActiveAndEnabled && s.transform.parent.name == "traco_" + ID);
  static void Passo(int espera, Action a) => passos.Add((espera, a));

  // referencial do corpo igual ao do SemPenetracao: X = coxa E → coxa D, Y = quadril → peito (sem X), Z = X × Y
  static void Ref(out Vector3 o, out Vector3 ex, out Vector3 ey, out Vector3 ez) {
    o = B(HumanBodyBones.Hips).position;
    ex = (B(HumanBodyBones.RightUpperLeg).position - B(HumanBodyBones.LeftUpperLeg).position).normalized;
    var peito = B(HumanBodyBones.Chest) ?? B(HumanBodyBones.Spine);
    ey = peito.position - o; ey = (ey - Vector3.Dot(ey, ex) * ex).normalized; ez = Vector3.Cross(ex, ey);
  }
  static float AngBraco(int lado, Vector3 ey) {
    var a = B(lado == 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm).position;
    var c = B(lado == 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm).position;
    return Vector3.Angle(c - a, -ey);
  }
  static void Amostra(string pre) {
    Ref(out var o, out var ex, out var ey, out var ez);
    void Add(string k, float v) { k = pre + k; if (!amostras.TryGetValue(k, out var l)) amostras[k] = l = new List<float>(); l.Add(v); }
    Add("ombro_ombro_mm", 1000f * Vector3.Distance(B(HumanBodyBones.LeftShoulder).position, B(HumanBodyBones.RightShoulder).position));
    Add("braco_braco_mm", 1000f * Vector3.Distance(B(HumanBodyBones.LeftUpperArm).position, B(HumanBodyBones.RightUpperArm).position));
    Add("mao_mao_mm", 1000f * Vector3.Distance(B(HumanBodyBones.LeftHand).position, B(HumanBodyBones.RightHand).position));
    Add("ang_bracoE_graus", AngBraco(0, ey)); Add("ang_bracoD_graus", AngBraco(1, ey));
  }
  static string Resumo(string pre) {
    var sb = new StringBuilder();
    foreach (var kv in amostras.Where(k => k.Key.StartsWith(pre)))
      sb.Append($"  {kv.Key.Substring(pre.Length)}: média {kv.Value.Average():F1} (mín {kv.Value.Min():F1}, máx {kv.Value.Max():F1}, n={kv.Value.Count})\n");
    return sb.ToString();
  }
  // largura da malha do tronco (meia largura E e D e total) numa faixa de ±2,5 cm em torno de uma altura do eixo Y do corpo
  static string LarguraMalha(float hAlvo, string nome) {
    Ref(out var o, out var ex, out var ey, out var ez);
    var braco = new HashSet<Transform>();
    foreach (var s in new[] { B(HumanBodyBones.LeftUpperArm), B(HumanBodyBones.RightUpperArm) }) foreach (var t in s.GetComponentsInChildren<Transform>(true)) braco.Add(t);
    float e = 0f, d = 0f, eSp = 0f, dSp = 0f; int n = 0; var m = new Mesh();
    foreach (var smr in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
      if (!smr.enabled || smr.sharedMesh == null || !smr.sharedMesh.isReadable) continue;
      var ossos = smr.bones; smr.BakeMesh(m, true); var vs = m.vertices; var bw = smr.sharedMesh.boneWeights; if (bw.Length != vs.Length) continue;
      var mat = smr.transform.localToWorldMatrix;
      for (int i = 0; i < vs.Length; i++) {
        int bi = bw[i].boneIndex0; if (bi < 0 || bi >= ossos.Length || ossos[bi] == null || braco.Contains(ossos[bi])) continue;
        var dd = mat.MultiplyPoint3x4(vs[i]) - o; float h = Vector3.Dot(dd, ey); if (Mathf.Abs(h - hAlvo) > 0.025f) continue;
        float px = Vector3.Dot(dd, ex); n++;
        if (px < 0) e = Mathf.Max(e, -px); else d = Mathf.Max(d, px);
        if (ossos[bi].name.StartsWith("Spine")) { if (px < 0) eSp = Mathf.Max(eSp, -px); else dSp = Mathf.Max(dSp, px); }
      }
    }
    UnityEngine.Object.Destroy(m);
    return $"  malha na altura {nome} (h={hAlvo * 1000f:F0} mm do quadril, {n} vértices): tronco+ombro (sem braço) {1000f * (e + d):F1} mm (E {1000f * e:F1} / D {1000f * d:F1}); só Spine* {1000f * (eSp + dSp):F1} mm\n";
  }
  static string Perfil(float h, string nome) {
    var lE = (float[])typeof(PipaVerse.Avatares.SemPenetracao).GetField("larguraE", P).GetValue(sp);
    var lD = (float[])typeof(PipaVerse.Avatares.SemPenetracao).GetField("larguraD", P).GetValue(sp);
    int f = Mathf.Clamp((int)((h - (-0.55f)) / (0.75f + 0.55f) * 24), 0, 23);
    return $"  perfil guardado do SemPenetracao na altura {nome} (faixa {f}): E {1000f * lE[f]:F1} / D {1000f * lD[f]:F1} mm (total {1000f * (lE[f] + lD[f]):F1})\n";
  }
  static float H(HumanBodyBones b) { Ref(out var o, out var ex, out var ey, out var ez); return Vector3.Dot(B(b).position - o, ey); }
  static string EstadoSp() {
    var t = typeof(PipaVerse.Avatares.SemPenetracao);
    return $"  SemPenetracao: existe={sp != null} enabled={sp.enabled} ativo={sp.isActiveAndEnabled} pronto={t.GetField("pronto", P).GetValue(sp)} " +
           $"tentativas={t.GetField("tentativas", P).GetValue(sp)} escalaMedida={t.GetField("escalaMedida", P).GetValue(sp)} " +
           $"medirApos={t.GetField("medirApos", P).GetValue(sp)} raioBraco={t.GetField("raioBraco", P).GetValue(sp)} t={Time.time:F2}\n";
  }

  public static string Run() {
    if (!EditorApplication.isPlaying) return "só no Play";
    var jogo = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    cri = (PipaVerse.Demo.CriacaoGenies)typeof(PipaVerse.Jogo).GetField("criacaoGenies", P).GetValue(jogo);
    if (!cri.Aberto) {
      var ok = (bool)typeof(PipaVerse.Jogo).GetMethod("AbrirGuardaRoupa", P).Invoke(jogo, new object[] { false, null, (Action)(() => { }), true });
      if (!ok) return "não abriu o espelho";
    }
    av = (PipaVerse.Avatares.AvatarJogador)T.GetField("avatar", P).GetValue(cri);
    System.IO.Directory.CreateDirectory(Pasta); passos.Clear(); log.Clear(); amostras.Clear(); conta = 0;
    Passo(10, () => Sub("medidas"));
    Passo(6, () => {
      anim = av.AnimatorVisivel; sp = av.Raiz.GetComponent<PipaVerse.Avatares.SemPenetracao>();
      log.AppendLine($"boneco do espelho = avatar do jogador ({av.Raiz.name}); Animator humanoide={anim.isHuman}; SemPenetracao no Raiz: {(sp != null)}");
      var s = Ombros(); log.AppendLine($"controle Ombros achado={s != null} valor inicial={(s ? s.value : float.NaN):F2}");
      if (s == null) { passos.Clear(); return; }
      float antes = s.value; log.Append(EstadoSp());
      foreach (var v in new[] { -1f, 0f, 1f }) {
        float vv = v; string nome = vv < 0 ? "menos1" : vv > 0 ? "mais1" : "zero";
        Passo(0, () => s.value = vv);
        Passo(20, () => { log.AppendLine($"\n=== Ombros = {vv:+0;-0;0} (controle {s.value:F2}, atributo {av.Montado.atributos.GetValueOrDefault(ID):F2})"); log.Append(EstadoSp()); });
        for (int i = 0; i < 20; i++) Passo(1, () => Amostra(nome + "_com_"));
        Passo(0, () => {
          float hOmbro = (H(HumanBodyBones.LeftUpperArm) + H(HumanBodyBones.RightUpperArm)) * 0.5f;
          float hCot = (H(HumanBodyBones.LeftLowerArm) + H(HumanBodyBones.RightLowerArm)) * 0.5f;
          float hMao = (H(HumanBodyBones.LeftHand) + H(HumanBodyBones.RightHand)) * 0.5f;
          log.Append(LarguraMalha(hOmbro, "do ombro (UpperArm)")); log.Append(LarguraMalha(hCot, "do cotovelo")); log.Append(LarguraMalha(hMao, "da mão"));
          log.Append(Perfil(hOmbro, "do ombro")); log.Append(Perfil(hCot, "do cotovelo")); log.Append(Perfil(hMao, "da mão"));
          ScreenCapture.CaptureScreenshot(Pasta + "ombros_" + nome + ".png");
        });
        // mesmo valor com o SemPenetracao desligado (só neste Play, por alguns quadros): a diferença é o quanto ele abre o braço
        Passo(4, () => sp.enabled = false);
        for (int i = 0; i < 20; i++) Passo(1, () => Amostra(nome + "_sem_"));
        Passo(0, () => { ScreenCapture.CaptureScreenshot(Pasta + "ombros_" + nome + "_sem_SemPenetracao.png"); });
        Passo(2, () => sp.enabled = true);
        Passo(3, () => log.Append("  COM SemPenetracao:\n" + Resumo(nome + "_com_") + "  SEM SemPenetracao (desligado só neste Play):\n" + Resumo(nome + "_sem_")));
      }
      Passo(2, () => { s.value = antes; log.AppendLine($"\ncontrole devolvido a {antes:F2}; " + EstadoSp().Trim()); });
    });
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return $"rodando ombros (espelho aberto={cri.Aberto})";
  }

  static void Tick() {
    if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
    if (passos.Count == 0) { EditorApplication.update -= Tick; System.IO.File.WriteAllText(Pasta + "ombros.txt", log.ToString()); System.IO.File.WriteAllText(Pasta + "FIM.txt", "ok"); return; }
    if (conta < passos[0].espera) { conta++; return; }
    var p = passos[0]; passos.RemoveAt(0); conta = 0;
    try { p.a(); } catch (Exception e) { log.AppendLine("ERRO: " + e); }
  }
}
