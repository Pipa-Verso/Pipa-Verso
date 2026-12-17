// 28/11 BUG2 prova (cabeca2 = cabeca.cs sem o conflito de nome T e com fotos da câmera do jogo nos quadros 30/90/150/210)
// BUG1C (b) cabeça no carretel: por N quadros (com teclas opcionais, como o gravador), lista os renderizadores do avatar do jogador
// VISÍVEIS (enabled, !forceRenderingOff, sombra != ShadowsOnly) com a caixa a < 0,35 m da câmera, e as peças escondidas da cabeça.
// ARG = "rotulo teclas quadros"  (teclas: "nada" ou "Z:0-40,F:0-30"). Saída: tools/pedidos_2026-11-28/bug1c_digo_unity/cabeca_<rotulo>.txt
using System.Reflection; using System.Text; using System.Collections.Generic; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) { if (o == null) return null; for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return null; }
  static int quadro, total, tq; static string rotulo; static List<(Key k, int a, int b)> teclas = new List<(Key, int, int)>(); static StringBuilder sb;
  static PipaVerse.Jogo jogo; static Component av; static Dictionary<string, int> perto = new Dictionary<string, int>(); static int quadrosFP;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var p = ARG.Split(' '); rotulo = p[0]; total = int.Parse(p[2]); teclas.Clear();
    if (p[1] != "nada") foreach (var t in p[1].Split(',')) { var a = t.Split(':'); var r = a[1].Split('-'); teclas.Add(((Key)System.Enum.Parse(typeof(Key), a[0]), int.Parse(r[0]), int.Parse(r[1]))); }
    jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); av = G(jogo, "avatarJogador") as Component; if (av == null) return "sem avatarJogador";
    sb = new StringBuilder(); quadro = 0; tq = -1; perto.Clear(); quadrosFP = 0;
    var TJ = typeof(PipaVerse.Jogo); var est = G(jogo, "estado") as PipaVerse.Demo.EstadoDemo; bool pode = PipaVerse.Demo.Equip.PodeEmpinar(est.equip, out var motivo);
    var jog = G(jogo, "jogador") as PipaVerse.Jogador; var dlg = G(jogo, "dialogo") as PipaVerse.Demo.Dialogo;
    sb.AppendLine($"[{rotulo}] PodeEmpinar={pode} '{motivo}' PipaLiberada={TJ.GetMethod("PipaLiberada", F).Invoke(jogo, null)} emPrologo={G(jogo, "emPrologo")} EmCena={PipaVerse.Historia.MotorHistoria.EmCena} EmMissao={PipaVerse.Historia.MotorHistoria.EmMissao} dlg={(dlg != null && dlg.Ativo)} escolha={PipaVerse.Historia.EscolhaUI.AlgumaAtiva} grounded={jog.grounded} tela={G(jogo, "tela")} pipa={G(G(jogo, "pipa"), "state")} loja={G(jogo, "DentroDeLoja")}");
    Application.onBeforeRender -= Q; Application.onBeforeRender += Q; InputSystem.onBeforeUpdate -= T; if (teclas.Count > 0) InputSystem.onBeforeUpdate += T;
    return "cabeça " + ARG;
  }
  static void T() {
    if (InputState.currentUpdateType != InputUpdateType.Dynamic) return; var kb = Keyboard.current; if (kb == null || tq == quadro) return; tq = quadro;
    var on = new List<Key>(); foreach (var t in teclas) if (quadro >= t.a && quadro < t.b) on.Add(t.k); InputState.Change(kb, new KeyboardState(on.ToArray()));
  }
  static void Q() {
    if (!Application.isPlaying || av == null) { Application.onBeforeRender -= Q; return; }
    var cam = Camera.main; var rig = G(jogo, "rig"); bool fp = (bool)G(rig, "primeiraPessoa"); var raiz = G(av, "Raiz") as Transform;
    var pipa = G(jogo, "pipa"); bool emp = (bool)G(jogo, "empinando");
    var lista = new List<string>();
    if (cam != null && raiz != null)
      foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) {
        if (!r.enabled || !r.gameObject.activeInHierarchy || r.forceRenderingOff || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
        float d = Vector3.Distance(r.bounds.ClosestPoint(cam.transform.position), cam.transform.position);
        if (d < 0.35f) lista.Add($"{r.name}({d:F2})");
      }
    if (fp) { quadrosFP++; foreach (var n in lista) { var k = n.Substring(0, n.IndexOf('(')); perto[k] = (perto.TryGetValue(k, out var c) ? c : 0) + 1; } }
    var oc = G(av, "cabecaOculta") as System.Collections.IList; var nomesOc = new List<string>(); if (oc != null) foreach (Renderer r in oc) if (r != null) nomesOc.Add(r.name);
    var kb = Keyboard.current;
    sb.AppendLine($"f{quadro:D3} teclas={(kb != null && kb.zKey.isPressed ? "Z" : "")}{(kb != null && kb.fKey.isPressed ? "F" : "")} fp={fp} empinando={emp} pipa={G(pipa, "state")} cabecaEscondida={G(av, "CabecaEscondida")} corpoNaFoto={G(jogo, "CorpoNaFoto")} visiveis<0,35m=[{string.Join(", ", lista)}] escondidas={nomesOc.Count}");
    if (quadro == 0 || quadro == total - 1) sb.AppendLine("   escondidas: " + string.Join(", ", nomesOc));
    if (quadro == 10 || quadro == 40 || quadro == 80 || quadro == 120) ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-28/bug2_cabeca_camera/prova_play/" + rotulo + "_f" + quadro.ToString("D3") + ".png");
    quadro++;
    if (quadro >= total) {
      Application.onBeforeRender -= Q; InputSystem.onBeforeUpdate -= T; if (teclas.Count > 0 && Keyboard.current != null) InputState.Change(Keyboard.current, new KeyboardState());
      sb.AppendLine($"RESUMO quadros em 1ª pessoa={quadrosFP}; peças visíveis a < 0,35 m da câmera em 1ª pessoa (quadros): " + (perto.Count == 0 ? "NENHUMA" : string.Join(", ", perto)));
      System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-28/bug1c_digo_unity/cabeca_" + rotulo + ".txt", sb.ToString());
    }
  }
}
