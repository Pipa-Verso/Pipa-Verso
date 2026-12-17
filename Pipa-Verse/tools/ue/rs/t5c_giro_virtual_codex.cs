// T5 CORRETOR (pedido 12/12b, espelho vibrando) â€” prova independente, roda DENTRO de um Play jÃ¡ aberto (quarto). NÃ£o grava nada no projeto.
// Diferente da sonda do fazedor (que escrevia Slider.value): aqui o controle Ã© ARRASTADO PELO MOUSE do Input System (estado escrito no
// update Dynamic, como t6_mouse_prova.cs/a9_zb.cs) â†’ EventSystem â†’ Slider.OnPointerDown/OnDrag, o mesmo caminho da mÃ£o do Eduardo.
// abrir:
//   "abrir"                      abre "O espelho" (Jogo.AbrirGuardaRoupa(false, â€¦, completa:true)), Rosto > Olhos
//   "arrastar <tag> <subs,...>"  em cada sub-aba (medidas,olhos,sobrancelhas,nariz,boca,queixo), cada controle: 15 quadros parado,
//                                aperta na bolinha, arrasta atÃ© âˆ’1 (30 q), atÃ© +1 (60 q), atÃ© +0,6 (20 q), segura 5 q, solta, 25 q solto.
//                                Registro quadro a quadro (depois do desenho): mouseÃ—bolinha, valor, atributo, dt, cÃ¢mera da prÃ©via,
//                                raiz, quadril, cabeÃ§a, pÃ©; cabeÃ§a/pÃ© projetados na cÃ¢mera da prÃ©via (px da prÃ©via). CSV por traÃ§o.
//   "fotos <tag> <sub> <traÃ§o>"  mesmo arraste, foto da tela a cada 3 quadros
//   "botoes"                     A6: âˆ’ e + (2Ã— cada, pelo clique do EventSystem) num traÃ§o de cada sub-aba
//   "aleatorio"                  A7: 3 cliques no AleatÃ³rio (EventSystem), lÃª controles Ã— atributos, fotos
//   "confirmar"                  A8: 3 controles arrastados pelo mouse, "Era eu mesmo", lÃª o avatar do jogador depois de fechar
// SaÃ­da: tools/pedidos_2026-12-12b/t5_espelho/cq/saida/
using System; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text;
using UnityEngine; using UnityEngine.UI; using UnityEngine.EventSystems; using UnityEditor;
using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
using IC = System.Globalization.CultureInfo;
public static class Script {
  const BindingFlags P = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  const string Pasta = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t5_espelho/cq/saida/";
  static PipaVerse.Jogo jogo; static PipaVerse.Demo.CriacaoGenies cri; static Camera cam; static PipaVerse.Avatares.AvatarJogador av;
  static Type T = typeof(PipaVerse.Demo.CriacaoGenies);
  static bool mouseOn, esq; static Vector2 pos, rolar, ultimaPos;
  static StringBuilder log = new StringBuilder(); static int erros, avisos; static List<string> msgs = new List<string>();

  static void Antes() {
    if (!Application.isPlaying) { InputSystem.onBeforeUpdate -= Antes; return; }
    if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
    var m = Mouse.current; if (m != null && mouseOn) { InputState.Change(m, new MouseState { position = pos, delta = pos - ultimaPos, scroll = rolar }.WithButton(MouseButton.Left, esq), InputUpdateType.Dynamic); ultimaPos = pos; }
  }
  static void Log(string c, string s, LogType t) {
    if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { erros++; msgs.Add(t + ": " + c); }
    else if (t == LogType.Warning) { avisos++; msgs.Add("Warning: " + c); }
  }
  static string F(float f) => f.ToString("F5", IC.InvariantCulture);
  static string V(Vector3 v) => F(v.x) + ";" + F(v.y) + ";" + F(v.z);
  static string E(Quaternion q) { var e = q.eulerAngles; return F(e.x) + ";" + F(e.y) + ";" + F(e.z); }

  public static string Run() { if (Mouse.current == null) InputSystem.AddDevice<Mouse>();
    if (!EditorApplication.isPlaying) return "sÃ³ no Play";
    jogo = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    cri = (PipaVerse.Demo.CriacaoGenies)typeof(PipaVerse.Jogo).GetField("criacaoGenies", P).GetValue(jogo);
    cam = (Camera)T.GetField("camPreview", P).GetValue(cri); av = (PipaVerse.Avatares.AvatarJogador)T.GetField("avatar", P).GetValue(cri);
    System.IO.Directory.CreateDirectory(Pasta);
    InputSystem.onBeforeUpdate -= Antes; InputSystem.onBeforeUpdate += Antes;
    Application.logMessageReceived -= Log; Application.logMessageReceived += Log;
    var a = "giro".Trim().Split(' ');
    if (a[0] == "abrir") {
      var ok = (bool)typeof(PipaVerse.Jogo).GetMethod("AbrirGuardaRoupa", P).Invoke(jogo, new object[] { false, (Action)(() => Debug.Log("[t5c] confirmou")), (Action)(() => { }), true });
      if (!ok) return "nÃ£o abriu; aberto=" + cri.Aberto;
      Sub("olhos"); return "espelho aberto (Rosto > Olhos)";
    }
    if (!cri.Aberto && a[0] != "confirmar") return "espelho fechado";
    if (a[0] == "zoom") { T.GetField("zoomAlvo", P).SetValue(cri, float.Parse(a[1], IC.InvariantCulture)); return "zoomAlvo=" + a[1] + " (como a roda do mouse)"; }
    System.IO.File.Delete(Pasta + "FIM_" + a[0] + ".txt");
    jogo.StartCoroutine(Rodar(a));
    return "iniciado " + string.Join(" ", a);
  }

  static void Sub(string id) {
    var tAba = T.GetNestedType("Aba", BindingFlags.NonPublic);
    T.GetMethod("MudarAba", P).Invoke(cri, new[] { Enum.ToObject(tAba, id == "medidas" ? 0 : 3) });
    T.GetMethod("MudarSub", P).Invoke(cri, new object[] { id });
  }
  static void Sub2(int aba, string id) {
    var tAba = T.GetNestedType("Aba", BindingFlags.NonPublic);
    T.GetMethod("MudarAba", P).Invoke(cri, new[] { Enum.ToObject(tAba, aba) });
    T.GetMethod("MudarSub", P).Invoke(cri, new object[] { id });
  }
  static IEnumerator Foto(string n) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Pasta + n + ".png"); yield return Q(3); }
  static IEnumerator Rolar(float y, int ticks) { var pv = (RectTransform)((Component)T.GetField("preview", P).GetValue(cri)).transform; mouseOn = true; esq = false; pos = Centro(pv); yield return Q(3);
    for (int i = 0; i < ticks; i++) { rolar = new Vector2(0, y); yield return null; rolar = Vector2.zero; yield return Q(2); } }
  static List<Slider> Sliders() => UnityEngine.Object.FindObjectsByType<Slider>(FindObjectsSortMode.None).Where(s => s.name == "deslizante" && s.isActiveAndEnabled).OrderBy(s => -s.transform.position.y).ToList();
  static string Id(Slider s) => s.transform.parent.name.Replace("traco_", "");
  static float Atr(string id) { av.Montado.atributos.TryGetValue(id, out var v); return v; }
  static Camera CamUI(Component c) { var cv = c.GetComponentInParent<Canvas>().rootCanvas; return cv.renderMode == RenderMode.ScreenSpaceOverlay ? null : cv.worldCamera; }
  static Vector2 Tela(RectTransform r, float fx, float fy) {
    var k = new Vector3[4]; r.GetWorldCorners(k);
    var w = Vector3.Lerp(Vector3.Lerp(k[0], k[3], fx), Vector3.Lerp(k[1], k[2], fx), fy);
    return RectTransformUtility.WorldToScreenPoint(CamUI(r), w);
  }
  static Vector2 PontoValor(Slider s, float v) => Tela((RectTransform)s.transform.Find("area"), Mathf.InverseLerp(s.minValue, s.maxValue, v), 0.5f);
  static Vector2 Centro(RectTransform r) => Tela(r, 0.5f, 0.5f);
  static IEnumerator Q(int n) { for (int i = 0; i < n; i++) yield return null; }

  static IEnumerator Rodar(string[] a) {
    log.Clear(); erros = 0; avisos = 0; msgs.Clear();
    log.AppendLine($"{DateTime.Now:HH:mm:ss} t5c {string.Join(" ", a)} | tela {Screen.width}x{Screen.height} | foco={Application.isFocused}");
    switch (a[0]) {
      case "arrastar":
        foreach (var sub in a[2].Split(',')) {
          Sub(sub); yield return Q(6); if (a[1].Contains("z0")) T.GetField("zoomAlvo", P).SetValue(cri, 0f); yield return Q(90);
          foreach (var s in Sliders()) yield return Arrastar(a[1], s, false);
        }
        break;
      case "fotos": Sub(a[2]); yield return Q(6); if (a[1].Contains("z0")) T.GetField("zoomAlvo", P).SetValue(cri, 0f); yield return Q(90); yield return Arrastar(a[1], Sliders().First(x => Id(x) == a[3]), true); break;
      case "a9": {
        var grade = (Transform)T.GetField("grade", P).GetValue(cri);
        foreach (var (aba, sub) in new[] { (3, "cor_olhos"), (3, "cor_sobr"), (1, "tom"), (2, "cabelo"), (2, "cor_cabelo"), (0, "tipo") }) {
          Sub2(aba, sub); yield return Q(20);
          var bts = grade.GetComponentsInChildren<Button>().Where(b => b.isActiveAndEnabled).ToList();
          string antes = av.Definicao(); yield return Foto($"t5c_a9_{sub}_antes");
          if (bts.Count < 5) { log.AppendLine($"{sub}: sÃ³ {bts.Count} opÃ§Ãµes"); continue; }
          string nomeOp = bts[4].name; yield return Clicar((RectTransform)bts[4].transform); yield return Q(45);
          string d1 = av.Definicao();
          yield return Foto($"t5c_a9_{sub}_depois");
          log.AppendLine($"{sub}: opÃ§Ãµes={bts.Count} clicou a 5Âª ('{nomeOp}') â†’ ficha mudou={(d1 != antes)}");
        }
        break;
      }
      case "giro": {
        Sub("olhos"); yield return Q(60);
        var pv = (RectTransform)((Component)T.GetField("preview", P).GetValue(cri)).transform;
        float g0 = (float)T.GetField("giro", P).GetValue(cri); yield return Foto("t5c_a9_giro_antes");
        var et = pv.gameObject.AddComponent<EventTrigger>(); var cont = new Dictionary<EventTriggerType, int>();
        foreach (var ty in new[] { EventTriggerType.PointerDown, EventTriggerType.BeginDrag, EventTriggerType.Drag, EventTriggerType.PointerUp }) {
          var e = new EventTrigger.Entry { eventID = ty }; var t2 = ty; e.callback.AddListener(_ => { cont[t2] = cont.TryGetValue(t2, out var n) ? n + 1 : 1; }); et.triggers.Add(e); }
        var c = Centro(pv); yield return MouseEm(c, false, 3); yield return MouseEm(c, true, 3);
        for (int i = 1; i <= 30; i++) { pos = c + new Vector2(i * 8f, i * 1f); yield return null; yield return null; }
        esq = false; yield return Q(10);
        float g1 = (float)T.GetField("giro", P).GetValue(cri); yield return Foto("t5c_a9_giro_depois");
        log.AppendLine($"giro pelo arrastar na prÃ©via: {g0:F1}Â° â†’ {g1:F1}Â° (240 px para a direita) | eventos na prÃ©via: {string.Join(", ", cont.Select(kv => kv.Key + "=" + kv.Value))}");
        UnityEngine.Object.Destroy(et);
        float z0 = (float)T.GetField("zoomAlvo", P).GetValue(cri);
        yield return Rolar(-120f, 10); yield return Q(90);
        float z1 = (float)T.GetField("zoomAlvo", P).GetValue(cri); yield return Foto("t5c_a9_zoom_afastado");
        log.AppendLine($"roda do mouse para trÃ¡s (10 cliques): zoomAlvo {z0:F2} â†’ {z1:F2}");
        yield return Rolar(120f, 10); yield return Q(90);
        float z2 = (float)T.GetField("zoomAlvo", P).GetValue(cri); yield return Foto("t5c_a9_zoom_perto");
        log.AppendLine($"roda do mouse para frente (10 cliques): zoomAlvo â†’ {z2:F2}");
        // volta o giro ao de antes, arrastando para o outro lado
        yield return MouseEm(c + new Vector2(240, 0), false, 3); yield return MouseEm(c + new Vector2(240, 0), true, 3);
        for (int i = 1; i <= 30; i++) { pos = c + new Vector2(240 - i * 8f, 0); yield return null; }
        esq = false; yield return Q(10);
        log.AppendLine($"giro devolvido: {(float)T.GetField("giro", P).GetValue(cri):F1}Â°");
        break;
      }
      case "gravar": {
        // a vista do vÃ­deo: Rosto > Olhos com o boneco inteiro, afastado pela RODA DO MOUSE (como o jogador faz)
        Sub("olhos"); yield return Q(10); yield return Rolar(-120f, 12); yield return Q(120);
        log.AppendLine($"zoomAlvo={(float)T.GetField("zoomAlvo", P).GetValue(cri):F2}");
        System.IO.File.WriteAllText(Pasta + "GRAVAR_COMECA.txt", DateTime.Now.ToString("HH:mm:ss.fff"));
        foreach (var sl in Sliders()) yield return Arrastar(a[1], sl, false);
        System.IO.File.WriteAllText(Pasta + "GRAVAR_FIM.txt", DateTime.Now.ToString("HH:mm:ss.fff"));
        break;
      }
      case "bracos": {
        for (int r = 1; r <= 3; r++) { Sub("medidas"); yield return Q(90); yield return Arrastar(a[1] + r, Sliders().First(x => Id(x) == "Body_ArmsThickness"), false); }
        break;
      }
      case "botoes":
        foreach (var sub in new[] { "olhos", "sobrancelhas", "nariz", "boca", "queixo", "medidas" }) {
          Sub(sub); yield return Q(6);
          var s = Sliders()[0]; var id = Id(s); float v0 = s.value;
          s.value = 0f; yield return Q(3);
          var seq = new StringBuilder($"{sub}/{id}: inÃ­cio {s.value:F2}");
          foreach (var nome in new[] { "mais", "mais", "menos", "menos" }) {
            yield return Clicar((RectTransform)s.transform.parent.Find(nome));
            seq.Append($" | {nome}â†’ valor {s.value:F2} atributo {Atr(id):F2}");
          }
          log.AppendLine(seq.ToString()); s.value = v0; yield return Q(3);
        }
        break;
      case "aleatorio": {
        var b = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(x => x.name == "aleatorio" && x.isActiveAndEnabled);
        var status = (Text)T.GetField("statusTexto", P).GetValue(cri);
        for (int i = 1; i <= 3; i++) {
          string antes = av.Definicao();
          yield return Clicar((RectTransform)b.transform); yield return Q(40);
          Sub("olhos"); yield return Q(6);
          var dif = Sliders().Select(s => $"{Id(s)} ctrl={s.value:F2} atr={Atr(Id(s)):F2}");
          log.AppendLine($"aleatÃ³rio {i}: ficha mudou={(av.Definicao() != antes)} status='{status.text}' | " + string.Join(" ; ", dif));
          yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Pasta + $"t5c_a7_aleatorio_{i}.png"); yield return Q(3);
        }
        break;
      }
      case "confirmar": {
        Sub("olhos"); yield return Q(6);
        var sl = Sliders(); var alvo = new[] { 0.75f, -0.5f, 0.5f }; var ids = new List<string>();
        for (int i = 0; i < 3; i++) {
          var s = sl[i]; ids.Add(Id(s));
          yield return MouseEm(Centro(s.handleRect.GetChild(0) as RectTransform), false, 3);
          yield return MouseEm(Centro(s.handleRect.GetChild(0) as RectTransform), true, 3);
          var p0 = pos; var p1 = PontoValor(s, alvo[i]);
          for (int k = 1; k <= 20; k++) { pos = Vector2.Lerp(p0, p1, k / 20f); yield return null; }
          yield return Q(3); esq = false; yield return Q(5);
          log.AppendLine($"arrastado {Id(s)} atÃ© {alvo[i]:F2}: controle {s.value:F3} atributo {Atr(Id(s)):F3}");
        }
        yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Pasta + "t5c_a8_antes_confirmar.png"); yield return Q(3);
        var ok = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(x => x.isActiveAndEnabled)
                 .First(x => { var t = x.GetComponentInChildren<Text>(); return t != null && t.text.Contains("Era eu mesmo"); });
        yield return Clicar((RectTransform)ok.transform); yield return Q(60);
        var m = av.Montado;
        log.AppendLine($"depois de 'Era eu mesmo': espelho aberto={cri.Aberto} | " + string.Join(" ; ", ids.Select(id => { m.atributos.TryGetValue(id, out var v); return $"{id}={v:F3}"; })));
        mouseOn = false;
        yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Pasta + "t5c_a8_quarto_depois.png"); yield return Q(3);
        break;
      }
    }
    mouseOn = false; esq = false;
    log.AppendLine($"Console durante a prova: erros={erros} avisos={avisos}"); foreach (var x in msgs.Distinct().Take(20)) log.AppendLine("  " + x);
    System.IO.File.AppendAllText(Pasta + "log_" + a[0] + ".txt", log.ToString());
    System.IO.File.WriteAllText(Pasta + "FIM_" + a[0] + ".txt", DateTime.Now.ToString("s"));
    Application.logMessageReceived -= Log;
  }

  static IEnumerator MouseEm(Vector2 p, bool botao, int n) { mouseOn = true; pos = p; esq = botao; yield return Q(n); }
  static IEnumerator Clicar(RectTransform r) { var p = Centro(r); yield return MouseEm(p, false, 3); yield return MouseEm(p, true, 2); yield return MouseEm(p, false, 4); }

  static IEnumerator Arrastar(string tag, Slider s, bool fotos) {
    var id = Id(s); float v0 = s.value; var pegador = (RectTransform)s.handleRect.GetChild(0);
    // a linha tem de estar VISÃVEL na lista (rolagem), como o Eduardo faria â€” senÃ£o o clique cai em outro botÃ£o
    var sr = s.GetComponentInParent<ScrollRect>();
    if (sr != null) {
      var vp = sr.viewport != null ? sr.viewport : (RectTransform)sr.transform;
      bool Visivel() { var lin = (RectTransform)s.transform.parent; return RectTransformUtility.RectangleContainsScreenPoint(vp, Tela(lin, 0.5f, 0.05f), CamUI(vp)) && RectTransformUtility.RectangleContainsScreenPoint(vp, Tela(lin, 0.5f, 0.95f), CamUI(vp)); }
      for (float n = 1f; n >= -0.01f && !Visivel(); n -= 0.05f) { sr.verticalNormalizedPosition = Mathf.Max(0f, n); Canvas.ForceUpdateCanvases(); }
      yield return Q(3);
      if (!Visivel()) { log.AppendLine($"{tag} {id}: NÃƒO VISÃVEL na lista, pulado"); yield break; }
    }
    var csv = new StringBuilder("k;fase;mouseX;bolinhaX;valor;atributo;dt;camPos;;;camRot;;;raizPos;;;raizRot;;;raizEsc;;;hipsPos;;;hipsRot;;;headPos;;;headRot;;;headVP;;;peVP;;;alturaCache;alturaVista\n");
    var anim = av.AnimatorVisivel; var hips = anim.GetBoneTransform(HumanBodyBones.Hips); var head = anim.GetBoneTransform(HumanBodyBones.Head);
    var pe = anim.GetBoneTransform(HumanBodyBones.LeftFoot); var raiz = av.Raiz;
    var fA = T.GetField("alturaCache", P); var fV = T.GetField("alturaVista", P);
    // roteiro de mouse por quadro
    var rot = new List<(string fase, Vector2 p, bool b)>();
    Vector2 pin = Centro(pegador);
    { var ped = new PointerEventData(EventSystem.current) { position = pin }; var rr = new List<RaycastResult>(); EventSystem.current.RaycastAll(ped, rr);
      if (rr.Count == 0 || !rr[0].gameObject.transform.IsChildOf(s.transform)) { log.AppendLine($"{tag} {id}: clique em {pin} acertaria '{(rr.Count > 0 ? rr[0].gameObject.name : "nada")}', nÃ£o o controle â€” pulado"); yield break; } }
    log.AppendLine($"{tag} {id}: bolinha na tela {pin}, rolagem {(sr != null ? sr.verticalNormalizedPosition.ToString("F2") : "-")}");
    for (int i = 0; i < 15; i++) rot.Add(("parado", pin, false));
    for (int i = 0; i < 3; i++) rot.Add(("aperta", pin, true));
    void Seg(float de, float ate, int n, string f) { for (int i = 1; i <= n; i++) rot.Add((f, Vector2.Lerp(PontoValor(s, de), PontoValor(s, ate), i / (float)n), true)); }
    Seg(v0, -1f, 30, "arraste"); Seg(-1f, 1f, 60, "arraste"); Seg(1f, 0.6f, 20, "arraste");
    for (int i = 0; i < 5; i++) rot.Add(("segura", PontoValor(s, 0.6f), true));
    for (int i = 0; i < 25; i++) rot.Add(("solto", PontoValor(s, 0.6f), false));
    for (int k = 0; k < rot.Count; k++) {
      mouseOn = true; pos = rot[k].p; esq = rot[k].b;
      yield return new WaitForEndOfFrame();
      var hv = cam.WorldToScreenPoint(head.position); var pv = cam.WorldToScreenPoint(pe.position);
      csv.Append($"{k};{rot[k].fase};{F(pos.x)};{F(Centro(pegador).x)};{F(s.value)};{F(Atr(id))};{F(Time.unscaledDeltaTime * 1000f)};{V(cam.transform.position)};{E(cam.transform.rotation)};" +
                 $"{V(raiz.position)};{E(raiz.rotation)};{V(raiz.lossyScale)};{V(hips.position)};{E(hips.rotation)};{V(head.position)};{E(head.rotation)};{V(hv)};{V(pv)};" +
                 $"{F((float)fA.GetValue(cri))};{(fV != null ? F((float)fV.GetValue(cri)) : "-")}\n");
      if (fotos && k % 3 == 0) ScreenCapture.CaptureScreenshot(Pasta + $"{tag}_{id}_{k:000}_{rot[k].fase}.png");
      yield return null;
    }
    mouseOn = false; esq = false;
    System.IO.File.WriteAllText(Pasta + $"{tag}_{id}.csv", csv.ToString());
    log.AppendLine($"{tag} {id}: v0={v0:F2} fim={s.value:F3} atr={Atr(id):F3}");
    s.value = v0; yield return Q(5);
  }
}


