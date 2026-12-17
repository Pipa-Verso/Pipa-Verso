// T5 (pedido 12/12b, espelho vibrando) — SONDA só de leitura, roda DENTRO de um Play já aberto (quarto). Nada é gravado no projeto.
// Fases pelo @ARG@ (uma por chamada):
//   "abrir"            abre "O espelho" pelo caminho do jogo (Jogo.AbrirGuardaRoupa(false, completa: true)), aba Rosto > Olhos
//   "sub <id>"         troca a sub-aba (olhos, sobrancelhas, nariz, boca, queixo) ou "corpo medidas"
//   "medir <tag> <traço> [fotos]"   30 quadros parado + arraste −1 → +1 → 0 em 120 quadros (um passo por quadro, no Update, como o
//                      EventSystem faz no arrastar) + 20 quadros depois de soltar. Por quadro grava em 3 pontos (A = logo depois do evento
//                      do controle; B = depois do LateUpdate; C = no desenho da câmera da prévia): valor, alturaCache, câmera da prévia,
//                      Hips/Head (mundo), Hips local, escala da raiz e do olho, topo das malhas (e de quem), dt. Volta o traço ao valor
//                      de antes no fim. CSV em tools/pedidos_2026-12-12b/t5_espelho/sonda/<tag>_<traço>.csv. "fotos" = print a cada 4 quadros.
//   "todos <tag>"      mede todos os traços da sub-aba aberta, um depois do outro (sem fotos)
//   "fechar"           Voltar (o jogo devolve o visual de antes)
using System; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.UI;
using UnityEngine.LowLevel; using UnityEngine.PlayerLoop; using UnityEditor;
public static class Script {
  const BindingFlags P = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  const string Pasta = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t5_espelho/sonda/";
  static PipaVerse.Demo.CriacaoGenies cri; static Camera cam; static PipaVerse.Avatares.AvatarJogador av;
  static List<(string tag, string id, Slider s)> fila = new List<(string, string, Slider)>();
  static Slider sl; static string tag, id; static bool fotos; static float vAntes; static int k; static StringBuilder csv;
  static PlayerLoopSystem original; static bool ligado; static string linhaA, linhaB;
  static string F(Vector3 v) => $"{v.x:F5};{v.y:F5};{v.z:F5}";
  static string R(Quaternion q) { var e = q.eulerAngles; return $"{e.x:F3};{e.y:F3};{e.z:F3}"; }

  public static string Run() {
    if (!EditorApplication.isPlaying) return "só no Play";
    var a = "@ARG@".Trim().Split(' ');
    var jogo = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    cri = (PipaVerse.Demo.CriacaoGenies)typeof(PipaVerse.Jogo).GetField("criacaoGenies", P).GetValue(jogo);
    var T = typeof(PipaVerse.Demo.CriacaoGenies);
    cam = (Camera)T.GetField("camPreview", P).GetValue(cri); av = (PipaVerse.Avatares.AvatarJogador)T.GetField("avatar", P).GetValue(cri);
    switch (a[0]) {
      case "abrir": {
        var ab = typeof(PipaVerse.Jogo).GetMethod("AbrirGuardaRoupa", P);
        var ok = (bool)ab.Invoke(jogo, new object[] { false, null, (Action)(() => { }), true });
        if (!ok) return "não abriu (avatar montando ou já aberto?) aberto=" + cri.Aberto;
        var tAba = T.GetNestedType("Aba", BindingFlags.NonPublic);
        T.GetMethod("MudarAba", P).Invoke(cri, new[] { Enum.ToObject(tAba, 3) });
        T.GetMethod("MudarSub", P).Invoke(cri, new object[] { "olhos" });
        return "espelho aberto=" + cri.Aberto + " (Rosto > Olhos; os controles nascem no próximo quadro)";
      }
      case "sub": {
        var tAba = T.GetNestedType("Aba", BindingFlags.NonPublic);
        if (a[1] == "medidas") T.GetMethod("MudarAba", P).Invoke(cri, new[] { Enum.ToObject(tAba, 0) });
        else T.GetMethod("MudarAba", P).Invoke(cri, new[] { Enum.ToObject(tAba, 3) });
        T.GetMethod("MudarSub", P).Invoke(cri, new object[] { a[1] });
        return "sub=" + a[1];
      }
      case "fechar": T.GetMethod("Voltar", P).Invoke(cri, null); return "voltou; aberto=" + cri.Aberto;
      case "medir": case "todos": {
        if (ligado) return "já medindo";
        var sls = UnityEngine.Object.FindObjectsByType<Slider>(FindObjectsSortMode.None).Where(s => s.name == "deslizante" && s.isActiveAndEnabled)
                  .OrderBy(s => -s.transform.position.y).ToList();
        fila.Clear();
        foreach (var s in sls) {
          var tid = s.transform.parent.name.Replace("traco_", "");
          if (a[0] == "todos" || tid == a[2]) fila.Add((a[1], tid, s));
        }
        if (fila.Count == 0) return "nenhum controle (" + string.Join(",", sls.Select(s => s.transform.parent.name)) + ")";
        fotos = a.Length > 3 && a[3] == "fotos";
        System.IO.Directory.CreateDirectory(Pasta);
        Ligar(); Proximo();
        return $"medindo {fila.Count + 1} traço(s): {id}... (≈{(fila.Count + 1) * 3} s); CSV em {Pasta}";
      }
    }
    return "fase? " + a[0];
  }

  static void Proximo() {
    var f = fila[0]; fila.RemoveAt(0); tag = f.tag; id = f.id; sl = f.s; vAntes = sl.value; k = 0;
    csv = new StringBuilder("k;fase;valor;ponto;dt;altura;camPos;;;camRot;;;hipsPos;;;hipsRot;;;hipsLocal;;;headPos;;;headRot;;;raizEsc;;;olhoEsc;;;topo;quem;raizPos;;;raizRot;;\n");
  }

  static void Ligar() {
    original = PlayerLoop.GetCurrentPlayerLoop(); var pl = original;
    for (int i = 0; i < pl.subSystemList.Length; i++) {
      var sub = pl.subSystemList[i].subSystemList.ToList();
      if (pl.subSystemList[i].type == typeof(Update)) {
        int j = sub.FindIndex(x => x.type == typeof(Update.ScriptRunBehaviourUpdate));
        sub.Insert(j + 1, new PlayerLoopSystem { type = typeof(Script), updateDelegate = PassoA });
      }
      if (pl.subSystemList[i].type == typeof(PreLateUpdate)) {
        int j = sub.FindIndex(x => x.type == typeof(PreLateUpdate.ScriptRunBehaviourLateUpdate));
        sub.Insert(j + 1, new PlayerLoopSystem { type = typeof(Script), updateDelegate = PassoB });
      }
      pl.subSystemList[i].subSystemList = sub.ToArray();
    }
    PlayerLoop.SetPlayerLoop(pl);
    UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += PassoC; ligado = true;
  }
  static void Desligar() {
    PlayerLoop.SetPlayerLoop(original); UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= PassoC; ligado = false;
  }

  // 30 parado, 120 arrastando (−1 → +1 → 0, começando do valor atual), 20 depois de soltar
  static float Alvo(int q) {
    if (q < 30) return float.NaN; q -= 30;
    if (q < 30) return Mathf.Lerp(vAntes, -1f, (q + 1) / 30f);
    if (q < 90) return Mathf.Lerp(-1f, 1f, (q - 29) / 60f);
    if (q < 120) return Mathf.Lerp(1f, 0f, (q - 89) / 30f);
    return float.NaN;
  }
  static string Fase(int q) => q < 30 ? "parado" : q < 150 ? "arraste" : "solto";

  static string Linha(string ponto) {
    var anim = av.AnimatorVisivel; if (anim == null) return "";
    var hips = anim.GetBoneTransform(HumanBodyBones.Hips); var head = anim.GetBoneTransform(HumanBodyBones.Head);
    Transform olho = null; foreach (var t in av.Raiz.GetComponentsInChildren<Transform>()) if (t.name == "LeftEyeSocketBind") { olho = t; break; }
    float topo = float.MinValue; string quem = "";
    foreach (var r in av.Raiz.GetComponentsInChildren<Renderer>()) { if (!r.enabled) continue; if (r.bounds.max.y > topo) { topo = r.bounds.max.y; quem = r.name; } }
    var alt = (float)typeof(PipaVerse.Demo.CriacaoGenies).GetField("alturaCache", P).GetValue(cri);
    return $"{k};{Fase(k)};{sl.value:F4};{ponto};{Time.unscaledDeltaTime * 1000f:F2};{alt:F5};{F(cam.transform.position)};{R(cam.transform.rotation)};" +
           $"{F(hips.position)};{R(hips.rotation)};{F(hips.localPosition)};{F(head.position)};{R(head.rotation)};{F(av.Raiz.localScale)};" +
           $"{(olho ? F(olho.localScale) : "-;-;-")};{topo:F5};{quem};{F(av.Raiz.position)};{R(av.Raiz.rotation)}\n";
  }

  static void PassoA() {
    if (!ligado || sl == null) return;
    float v = Alvo(k); if (!float.IsNaN(v)) sl.value = v;   // mesmo caminho do arrastar: Slider.Set → onValueChanged → DefinirAtributo
    csv.Append(Linha("A"));
  }
  static void PassoB() { if (ligado && sl != null) csv.Append(Linha("B")); }
  static void PassoC(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera c) {
    if (!ligado || sl == null || c != cam) return;
    csv.Append(Linha("C"));
    if (fotos && k % 4 == 0) ScreenCapture.CaptureScreenshot($"{Pasta}{tag}_{id}_{k:000}.png");
    if (++k < 170) return;
    sl.value = vAntes;
    System.IO.File.WriteAllText($"{Pasta}{tag}_{id}.csv", csv.ToString());
    if (fila.Count > 0) Proximo(); else { Desligar(); sl = null; System.IO.File.WriteAllText($"{Pasta}{tag}_FIM.txt", DateTime.Now.ToString("s")); }
  }
}
