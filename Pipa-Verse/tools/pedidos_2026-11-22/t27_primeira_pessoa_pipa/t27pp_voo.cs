// 23/11/2026 (T27): piloto de voo da prova da primeira pessoa, rodando DENTRO do editor (sem a demora do shell entre comandos).
// Aperta as teclas/botões de verdade no Input System (no passo do jogo) e tira fotos em cada fase:
//  F (soltar) → toques de dar linha até ~45 m, com fotos baixa/média/alta → mouse para a direita → para a esquerda →
//  puxar (botão esquerdo) → recolher (Z) → setas (olhar ao redor) → soltar as setas (a mira volta para a pipa).
// Mede a cada quadro: pipa na tela (viewport), pitch da câmera × elevação da pipa, e a posição da pipa (prova de que os comandos mexem).
// ARG = "nome" (inicia) | "ler nome". Fotos: tools/historia/cap2/missao/fotos/t27pp_<nome>_<fase>.png; medidas: .../t27_primeira_pessoa_pipa/medidas/<nome>.txt
using UnityEngine; using UnityEditor; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using System.Reflection; using System.Text; using PipaVerse;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t27_primeira_pessoa_pipa/medidas/";
  const string FOT = "D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/missao/fotos/t27pp_";
  static string nome; static double t0, tFase; static int fase; static StringBuilder log = new StringBuilder();
  static Key[] teclas = new Key[0]; static bool bL, bR; static float dx;
  static int quadros, comPipa, naTela; static float piorErro; static Vector3 posFase;
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  public static string Run() {
    var a = ARG.Split(' ');
    if (a[0] == "ler") return System.IO.File.Exists(D + a[1] + ".txt") ? System.IO.File.ReadAllText(D + a[1] + ".txt") : "sem log";
    if (!Application.isPlaying) return "fora do Play";
    nome = a[0]; System.IO.Directory.CreateDirectory(D); log.Clear(); fase = 0; quadros = comPipa = naTela = 0; piorErro = 0;
    t0 = tFase = EditorApplication.timeSinceStartup; Cursor.lockState = CursorLockMode.Locked;
    var j = Object.FindFirstObjectByType<Jogo>(); var rig = (CameraRig)G(j, "rig"); rig.primeiraPessoa = true;
    EditorApplication.update -= Q; EditorApplication.update += Q;
    InputSystem.onBeforeUpdate -= B; InputSystem.onBeforeUpdate += B;
    return "voo " + nome;
  }
  static void Soltar() { teclas = new Key[0]; bL = bR = false; dx = 0; }
  static void B() {
    if (!Application.isPlaying) { InputSystem.onBeforeUpdate -= B; return; }
    if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
    var kb = Keyboard.current; var ms = Mouse.current;
    if (kb != null) InputState.Change(kb, new KeyboardState(teclas), InputUpdateType.Dynamic);
    if (ms != null) { var m = new MouseState(); if (bL) m = m.WithButton(MouseButton.Left); if (bR) m = m.WithButton(MouseButton.Right); m.delta = new Vector2(dx, 0); InputState.Change(ms, m, InputUpdateType.Dynamic); }
  }
  static string Medida(Jogo j, out bool ativa, out bool vista, out float erro, out Vector3 p) {
    var rig = (CameraRig)G(j, "rig"); var pj = (Pipa)G(j, "pipa"); var jog = (Jogador)G(j, "jogador"); var cam = rig.camera;
    p = pj.PosicaoVista; var d = p - cam.transform.position; float h = new Vector2(d.x, d.z).magnitude;
    float elev = Mathf.Atan2(d.y, h) * Mathf.Rad2Deg; var vp = cam.WorldToViewportPoint(p);
    vista = vp.z > 0 && vp.x > 0.02f && vp.x < 0.98f && vp.y > 0.02f && vp.y < 0.98f;
    ativa = pj.state == EstadoPipa.Voando || pj.state == EstadoPipa.Caida || pj.state == EstadoPipa.Recolhendo;
    erro = Mathf.Abs(elev - rig.pitch * Mathf.Rad2Deg);
    return $"pipa={pj.state} camPitch={rig.pitch * Mathf.Rad2Deg:F1} elevPipa={elev:F1} camYaw={rig.yaw * Mathf.Rad2Deg:F1} alt={p.y - jog.Posicao.y:F1} linha={pj.lineLength:F1} " +
      $"pos=({p.x:F1},{p.y:F1},{p.z:F1}) tela=({vp.x:F2},{vp.y:F2}) naTela={vista}";
  }
  static void Foto(string f, string s) { ScreenCapture.CaptureScreenshot(FOT + nome + "_" + f + ".png"); log.AppendLine($"FOTO {f} t={EditorApplication.timeSinceStartup - t0:F1}: {s}"); }
  static void Prox() { fase++; tFase = EditorApplication.timeSinceStartup; }
  static void Q() {
    double t = EditorApplication.timeSinceStartup, tf = t - tFase;
    var j = Application.isPlaying ? Object.FindFirstObjectByType<Jogo>() : null;
    if (j == null || fase >= 99 || t - t0 > 200) {
      EditorApplication.update -= Q; Soltar();
      log.Insert(0, $"{System.DateTime.Now:dd/MM HH:mm:ss} {nome}: quadros={quadros} comPipaNoAr={comPipa} pipaNaTela={naTela} ({(comPipa > 0 ? 100f * naTela / comPipa : 0):F1}%) piorErroMira={piorErro:F1} graus\n");
      System.IO.File.WriteAllText(D + nome + ".txt", log.ToString()); return;
    }
    var pj = (Pipa)G(j, "pipa");
    string s = Medida(j, out bool ativa, out bool vista, out float erro, out Vector3 p);
    quadros++; if (ativa && pj.state == EstadoPipa.Voando) { comPipa++; if (vista) naTela++; if (tf > 1.5f && fase >= 2) piorErro = Mathf.Max(piorErro, erro); }
    if (quadros % 10 == 0) log.AppendLine($"{t - t0:F1} f{fase} {s}");
    switch (fase) {
      case 0: if (pj.state == EstadoPipa.Voando) { Prox(); break; } teclas = tf < 0.15 ? new[] { Key.F } : new Key[0]; if (tf > 2.5) tFase = t; break;   // soltar
      case 1: Soltar(); if (tf > 2.5) { Foto("1_soltou_baixa", s); Prox(); } break;
      case 2: // dar linha em toques curtos até 45 m de linha
        bR = (tf % 1.6) < 0.45;
        if (pj.lineLength > 18f && !fotoMedia) { fotoMedia = true; Foto("2_media", s); }
        if (pj.lineLength > 45f || tf > 70) { Soltar(); Prox(); }
        break;
      case 3: if (tf > 3) { Foto("3_alta", s); posFase = p; Prox(); } break;
      case 4: dx = 25; if (tf > 2.5) { Soltar(); Foto("4_mouse_direita", s + $" | moveu {Vector3.Distance(p, posFase):F1} m"); posFase = p; Prox(); } break;
      case 5: dx = -25; if (tf > 3.5) { Soltar(); Foto("5_mouse_esquerda", s + $" | moveu {Vector3.Distance(p, posFase):F1} m"); posFase = p; fase = 50; tFase = t; } break;
      case 50: if (tf > 0.3) { ((CameraRig)G(j, "rig")).primeiraPessoa = false; fase = 51; tFase = t; } break;   // mesma pose em terceira pessoa (a manga)
      case 51: if (tf > 0.4) { Foto("5b_terceira_pessoa", s); fase = 52; tFase = t; } break;
      case 52: if (tf > 0.3) { ((CameraRig)G(j, "rig")).primeiraPessoa = true; fase = 6; tFase = t; } break;
      case 6: bL = true; if (tf > 2) { Soltar(); Foto("6_puxou", s + $" | moveu {Vector3.Distance(p, posFase):F1} m"); posFase = p; Prox(); } break;
      case 7: teclas = new[] { Key.Z }; if (tf > 1.2) { Soltar(); Foto("7_recolheu_Z", s + $" | moveu {Vector3.Distance(p, posFase):F1} m"); Prox(); } break;
      case 8: teclas = new[] { Key.LeftArrow, Key.DownArrow }; if (tf > 1.2) { Foto("8_setas_olhar", s); Soltar(); Prox(); } break;
      case 9: if (tf > 3.5) { Foto("9_mira_voltou", s); Prox(); } break;
      case 10: if (tf > 1) fase = 99; break;
    }
    if (fase != 2) fotoMedia = fotoMedia && fase > 2;
  }
  static bool fotoMedia;
}
