// BUG1C (28/11/2026, 2º agente, grava3 = + chão sob o jogador por raio: perto [pés+0,5 m, 3 m] e do alto [pés+60 m, 120 m], nome@y; ABAIXO quando y<-1; + emPrologo, PipaLiberada, escolha aberta, pipa, escalando, altura do chão, última fala): gravador quadro a quadro + tecla de verdade pelo Input System. ARG = "rotulo tecla quadros"
// (tecla = E | Space | Enter | nada). A tecla é apertada no quadro 3 e solta no 5 (wasPressedThisFrame dispara uma vez).
// Grava em tools/pedidos_2026-11-28/bug1c_digo_unity/log_<rotulo>.txt: posição, deslocamento, velocidade, grounded, cc,
// vSpeed, Planador (estado), diálogo (ativo, fila, texto), prompt do HUD, Digo, bike/skate/pipa. Marca SALTO quando o jogador
// anda mais que a velocidade do CharacterController explica (alguém mexeu no transform).
using System.Reflection; using System.Text; using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class Script {
  const string ARG = "@ARG@";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) { if (o == null) return null; for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return null; }
  static int quadro, total; static string rotulo; static System.Collections.Generic.List<(Key k,int a,int b)> teclas = new System.Collections.Generic.List<(Key,int,int)>(); static bool temTecla; static StringBuilder sb; static Vector3 ant;
  static PipaVerse.Jogo jogo; static PipaVerse.Jogador jog; static CharacterController cc; static Component plan;
  static InputSettings.EditorInputBehaviorInPlayMode antesIn; static InputSettings.BackgroundBehavior antesBg;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var p = ARG.Split(' '); rotulo = p[0]; temTecla = p[1] != "nada"; teclas.Clear(); if (temTecla) foreach (var t in p[1].Split(',')) { var a = t.Split(':'); var r = a.Length > 1 ? a[1].Split('-') : new[] { "3", "5" }; teclas.Add(((Key)System.Enum.Parse(typeof(Key), a[0]), int.Parse(r[0]), int.Parse(r[1]))); } total = int.Parse(p[2]);
    jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
    jog = (PipaVerse.Jogador)G(jogo, "jogador"); cc = jog.GetComponent<CharacterController>(); plan = jog.GetComponent<PipaVerse.Planador>();
    sb = new StringBuilder(); quadro = 0; tq = -1; teclaLog = ""; ant = jog.transform.position;
    // o que o E faria AGORA (mesmas contas do JogoDemo.DemoDepoisDaEntrada)
    var perto = typeof(PipaVerse.Jogo).GetMethod("InterativoDoE", F).Invoke(jogo, null) as PipaVerse.Demo.Interativo;
    var ped = G(jogo, "pedalar") as PipaVerse.Pedalar; var sk = G(jogo, "skate") as PipaVerse.Skate;
    float dB = ped != null ? ped.DistanciaBike() : -1, dS = sk != null ? sk.DistanciaSkate() : -1;
    var c = (G(jogo, "estado") as PipaVerse.Demo.EstadoDemo)?.campanha;
    sb.AppendLine($"[{rotulo}] tecla={p[1]} t={Time.time:F2} missao={c?.capitulo}/{c?.missao}/{c?.passo} perto={(perto != null ? perto.name + " '" + perto.rotulo + "' d=" + Vector3.Distance(perto.transform.position, jog.Posicao).ToString("F2") : "null")} dBike={dB:F2} dSkate={dS:F2} prompt='{Prompt()}'");
    var mis = G(jogo, "missao") as PipaVerse.Demo.Missao; var dg = mis != null ? mis.digo : null;
    if (dg != null) { var dcol = dg.GetComponent<Collider>(); sb.AppendLine($"  Digo ativo={dg.gameObject.activeInHierarchy} pos={dg.transform.position:F2} camada={dg.gameObject.layer} colisor={(dcol != null ? dcol.GetType().Name + " trigger=" + dcol.isTrigger + " " + dcol.bounds.size.ToString("F2") : "nenhum")} jogador camada={jog.gameObject.layer} cc r={cc.radius:F2} h={cc.height:F2} step={cc.stepOffset:F2}"); }
    antesIn = InputSystem.settings.editorInputBehaviorInPlayMode; antesBg = InputSystem.settings.backgroundBehavior;
    InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
    Application.onBeforeRender -= Q; Application.onBeforeRender += Q;
    InputSystem.onBeforeUpdate -= T; if (temTecla) InputSystem.onBeforeUpdate += T;
    return "gravando " + ARG;
  }
  // tecla escrita no estado do teclado no começo da atualização de entrada do quadro (o Jogo.Update desse quadro lê wasPressedThisFrame)
  static int tq = -1; static string teclaLog = "";
  static void T() {
    if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
    var kb = Keyboard.current; if (kb == null || tq == quadro) return; tq = quadro;
    var on = new System.Collections.Generic.List<Key>(); foreach (var t in teclas) if (quadro >= t.a && quadro < t.b) on.Add(t.k);
    InputState.Change(kb, new KeyboardState(on.ToArray())); teclaLog = string.Join("+", on);
  }
  static string Prompt() { var hud = G(jogo, "hud"); var t = G(hud, "promptTxt") as UnityEngine.UI.Text; return t != null && t.gameObject.activeInHierarchy ? t.text.Replace("\n", " ") : ""; }
  static string Chao(Vector3 o, float dist) { int m = ~(1 << PipaVerse.Tri.CamadaJogador | 1 << PipaVerse.Tri.CamadaPipa); return Physics.Raycast(o, Vector3.down, out var h, dist, m, QueryTriggerInteraction.Ignore) ? h.collider.name + "@" + h.point.y.ToString("F2") : "NADA"; }
  static void Q() {
    if (!Application.isPlaying || jog == null) { Application.onBeforeRender -= Q; return; }
    var kb = Keyboard.current;
    var pos = jog.transform.position; var d = pos - ant; ant = pos;
    float dt = Mathf.Max(Time.deltaTime, 1e-4f); var v = cc.velocity;
    bool salto = d.magnitude > v.magnitude * dt * 1.5f + 0.15f; string chP = Chao(pos + Vector3.up * 0.5f, 3f), chA = Chao(pos + Vector3.up * 60f, 120f);
    var dlg = G(jogo, "dialogo") as PipaVerse.Demo.Dialogo; var fila = G(dlg, "fila") as System.Collections.ICollection; var txt = (G(dlg, "textoCompleto") as string) ?? "";
    var ped = G(jogo, "pedalar") as PipaVerse.Pedalar; var sk = G(jogo, "skate") as PipaVerse.Skate; var pipa = G(jogo, "pipa");
    var mis = G(jogo, "missao") as PipaVerse.Demo.Missao; var dg = mis != null ? mis.digo : null;
    var en = G(jogo, "entrada") as PipaVerse.Entrada; var ac = G(en, "acoes");
    sb.AppendLine($"f{quadro:D3} k={teclaLog} kbE={(kb != null && kb.eKey.isPressed)} t={Time.time:F3} pos={pos:F2} d={d.magnitude:F3}{(salto ? " SALTO" : "")}{(pos.y < -1f ? " ABAIXO" : "")} chao={chP} chaoAlto={chA} v={v:F2} cc.on={cc.enabled} isG={cc.isGrounded} grounded={jog.grounded} vSpeed={(float)G(jog, "verticalSpeed"):F2} congelado={jog.congelado} plan={G(plan, "estado")} podePlanar={G(plan, "podePlanar")} " +
      $"E={G(ac, "interact")} jump={G(ac, "jump")} jumpQ={G(jogo, "jumpQueued")} dlg={(dlg != null && dlg.Ativo)} fila={(fila != null ? fila.Count : -1)} txt='{(txt.Length > 40 ? txt.Substring(0, 40) : txt)}' prompt='{Prompt()}' " +
      $"emPrologo={G(jogo, "emPrologo")} pipaLib={typeof(PipaVerse.Jogo).GetMethod("PipaLiberada", F).Invoke(jogo, null)} escolha={PipaVerse.Historia.EscolhaUI.AlgumaAtiva} pipaEst={G(pipa, "state")} escalando={jog.Escalando} hChao={plan.GetType().GetMethod("AlturaDoChao", F).Invoke(plan, null):F2} desdeFala={Time.time - PipaVerse.Demo.Dialogo.UltimaFala:F2} " +
      $"bike={(ped != null && ped.Ativo)} skate={(sk != null && sk.Ativo)} empinando={G(jogo, "empinando")} pipaInWorld={G(pipa, "InWorld")} digo={(dg != null ? dg.transform.position.ToString("F2") + " dj=" + Vector3.Distance(dg.transform.position, pos).ToString("F2") : "null")}");
    quadro++;
    if (quadro >= total) {
      Application.onBeforeRender -= Q; InputSystem.onBeforeUpdate -= T; if (temTecla && Keyboard.current != null) InputState.Change(Keyboard.current, new KeyboardState());
      InputSystem.settings.editorInputBehaviorInPlayMode = antesIn; InputSystem.settings.backgroundBehavior = antesBg;
      System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-28/bug1c_digo_unity/log_" + rotulo + ".txt", sb.ToString());
    }
  }
}
