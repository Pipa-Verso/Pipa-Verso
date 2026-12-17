// 08/12/2026 lista de 5 — sonda no Play: (2c) dar linha sem girar, (4) puxão pelo ritmo dos toques, (2b/3b/4) recolher rápido,
// (3a) personagem e pipa juntos no quadro da 3ª pessoa. Grava em sonda_voo6.txt.
using System.Reflection; using UnityEngine; using UnityEditor; using PipaVerse;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object Get(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  static void Set(object o, string n, object v) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) { f.SetValue(o, v); return; } } }
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-08/lista5/play/sonda_voo6.txt";
  static void Log(string s) { System.IO.File.AppendAllText(ARQ, $"{Time.time - t0:0.00} {s}\n"); }
  static int amRec, foraRec, sobHud, sobHudRec, pesBaixo; static float fovMax; static bool fotoRec; static float vSoma, vPico; static int vN; static float t0, tf, prox, hAnt, giroTotal, hMax, d0, l0; static int passo, foraJog, foraPipa, amostras; static float minPesY = 9f, maxPipaY = -9f;
  static Jogo j; static Pipa p; static Jogador jog; static CameraRig rig; static EditorApplication.CallbackFunction cb;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    j = Object.FindFirstObjectByType<Jogo>(); jog = Object.FindFirstObjectByType<Jogador>(); p = (Pipa)Get(j, "pipa");
    rig = (CameraRig)Get(j, "rig") ?? (CameraRig)Get(j, "cameraRig");
    if (rig != null) rig.primeiraPessoa = false;
    Jogo.PilotoTeste = false; Jogo.SoltarTeste = null; Jogo.PuxarTeste = null; Jogo.RecolherSegurandoTeste = null;
    System.IO.File.WriteAllText(ARQ, $"velRecolherJogador={AjustesCorteLinha.Atual.velRecolherJogador} puxaoAcel={AjustesCorteLinha.Atual.puxaoAcel} ritmoAcel={AjustesCorteLinha.Atual.puxaoRitmoAcel} ritmoMax={AjustesCorteLinha.Atual.puxaoRitmoAcelMax} tetoToques={AjustesCorteLinha.Atual.espacoMaxPuxoes} autoSpin={p.autoSpin} rig={(rig != null)}\n");
    { var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;   // FecharFala: a fala aberta cobre o personagem na foto
      foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) { var fm = typeof(PipaVerse.Demo.Dialogo).GetField("mostrando", BF); var pr = typeof(PipaVerse.Demo.Dialogo).GetMethod("Proxima", BF); for (int i = 0; i < 20 && (bool)fm.GetValue(d); i++) pr.Invoke(d, new object[] { true }); } }
    t0 = Time.time; passo = 0;
    if (cb != null) EditorApplication.update -= cb; cb = Passo; EditorApplication.update += cb;
    return "sonda voo instalada";
  }
  static void Camera3P() {
    var cam = Camera.main; if (Time.time - t0 < 0.5f) return; if (cam == null || (p.state != EstadoPipa.Voando && p.state != EstadoPipa.Recolhendo) || passo == 10 || passo == 11) return; bool rec = p.state == EstadoPipa.Recolhendo; if (rec) amRec++;
    var pes = cam.WorldToViewportPoint(jog.transform.position + Vector3.up * 0.1f); var cab = cam.WorldToViewportPoint(jog.transform.position + Vector3.up * 1.7f);
    var pp = cam.WorldToViewportPoint(p.position);
    amostras++; minPesY = Mathf.Min(minPesY, pes.y); maxPipaY = Mathf.Max(maxPipaY, pp.y);
    if (pes.z < 0f || pes.y < 0f || pes.y > 1f || cab.y > 1f) { foraJog++; Log($"  PERSONAGEM FORA passo={passo} pés y={pes.y:0.00} z={pes.z:0.0} cabeça y={cab.y:0.00} fov={cam.fieldOfView:0}"); }
    if (pp.z < 0f || pp.y < 0f || pp.y > 1f || pp.x < 0f || pp.x > 1f) { foraPipa++; if (rec) foraRec++; } if (pp.y > 0.86f) { Log($"  SOB O HUD passo={passo} pipa y={pp.y:0.00} el={Mathf.Atan2(p.position.y - jog.transform.position.y - 1.6f, Vector2.Distance(new Vector2(p.position.x, p.position.z), new Vector2(jog.transform.position.x, jog.transform.position.z))) * Mathf.Rad2Deg:0}° fov={cam.fieldOfView:0} dist={(rig != null ? rig.DistPipa3P : 0):0.0}"); sobHud++; if (rec) sobHudRec++; } if (pes.y < 0.07f) pesBaixo++; fovMax = Mathf.Max(fovMax, cam.fieldOfView);
  }
  static string Cam() { var cam = Camera.main; var pes = cam.WorldToViewportPoint(jog.transform.position + Vector3.up * 0.1f); var pp = cam.WorldToViewportPoint(p.position);
    float el = Mathf.Atan2(p.position.y - jog.transform.position.y - 1.6f, Vector2.Distance(new Vector2(p.position.x, p.position.z), new Vector2(jog.transform.position.x, jog.transform.position.z))) * Mathf.Rad2Deg;
    return $"[cam] pés na tela y={pes.y:0.00} pipa x={pp.x:0.00} y={pp.y:0.00} elevPipa={el:0}° dist={(rig != null ? rig.DistPipa3P : 0):0.0} fov={cam.fieldOfView:0} 1ªp={(rig != null && rig.primeiraPessoa)}"; }
  static float Dist() => Vector3.Distance(p.position, p.Ancora);
  static void Passo() {
    if (!Application.isPlaying || p == null) { EditorApplication.update -= cb; cb = null; return; }
    float t = Time.time - t0; bool meio = ((int)(t * 2)) != ((int)((t - Time.deltaTime) * 2));
    if (rig != null) rig.primeiraPessoa = false;
    Camera3P();
    switch (passo) {
      case 0: if (p.state != EstadoPipa.Voando) { if (p.state != EstadoPipa.Guardada) p.Guardar(); p.Lancar(jog.PosicaoMao()); Set(j, "empinando", true); } Jogo.SoltarTeste = true; passo = 1; break;
      case 1: Jogo.PilotoTeste = true; Jogo.AlvoPilotoTeste = null; if (meio) Log($"subindo linha={p.lineLength:0} alt={p.position.y - jog.transform.position.y:0.0} " + Cam());
        if ((p.lineLength >= 30f && p.position.y - jog.transform.position.y > 12f) || t >= 45f) { Jogo.SoltarTeste = null; Jogo.PilotoTeste = false; tf = t; passo = 2; } break;
      case 2: if (t - tf >= 0.3f) { ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/lista5_2026-12-08/camera_3p_pipa_alta.png"); Log("ANTES DE DAR LINHA heading=" + (p.heading * Mathf.Rad2Deg).ToString("0") + "° " + Cam()); hAnt = p.heading; giroTotal = 0; hMax = 0; tf = t; Jogo.SoltarTeste = true; passo = 3; } break;
      case 3: { float dh = Mathf.DeltaAngle(hAnt * Mathf.Rad2Deg, p.heading * Mathf.Rad2Deg); giroTotal += Mathf.Abs(dh); hAnt = p.heading; hMax = Mathf.Max(hMax, Mathf.Abs(Mathf.DeltaAngle(0f, p.heading * Mathf.Rad2Deg)));
        if (meio) Log($"dando linha: linha={p.lineLength:0.0} heading={p.heading * Mathf.Rad2Deg:0}° giroSoltar={p.giroSoltar:0.00} taut={p.taut:0.00}");
        if (t - tf >= 4f) { Jogo.SoltarTeste = null; Log($"DAR LINHA 4 s: bico girou no total {giroTotal:0}° (máx. fora do prumo {hMax:0}°), voltas={giroTotal / 360f:0.00} " + Cam()); tf = t; passo = 4; } break; }
      case 4: Jogo.PilotoTeste = t - tf < 5f; if (t - tf >= 5.3f) { Jogo.PilotoTeste = false; tf = t; prox = t; d0 = Dist(); l0 = p.lineLength; passo = 5; vSoma = vPico = 0; vN = 0; Log("PUXÃO 2 toques/s, 3 s: dist=" + d0.ToString("0.0") + " alt=" + (p.position.y - jog.transform.position.y).ToString("0.0") + " estado=" + p.state); } break;
      case 5: case 7: { float hz = passo == 5 ? 2f : 6f; if (p.state != EstadoPipa.Voando) {}
        if (t >= prox && p.state == EstadoPipa.Voando) { Jogo.ToqueEspacoTeste = true; prox += 1f / hz; } if (t - tf > 0.5f && p.state == EstadoPipa.Voando) { vSoma += p.velocity.magnitude; vN++; vPico = Mathf.Max(vPico, p.velocity.magnitude); }
        if (meio) Log($"  {hz} toques/s: vel={p.velocity.magnitude:0.0} m/s freq={p.frequenciaPuxoes:0.0} dist={Dist():0.0} linha={p.lineLength:0.0}");
        if (t - tf >= 2f || p.state != EstadoPipa.Voando) { Log($"{hz} TOQUES/S (2 s, como o desbicar; {t - tf:0.0} s no ar): vel. média {vSoma / Mathf.Max(1, vN):0.0} m/s pico {vPico:0.0} m/s (depois do 1º s); aproximou {(d0 - Dist()) / Mathf.Max(0.1f, t - tf):0.00} m/s, linha {l0:0.0}->{p.lineLength:0.0} " + Cam()); tf = t; passo++; } break; }
      case 6: Jogo.PilotoTeste = t - tf < 5f; if (t - tf >= 5.3f) { Jogo.PilotoTeste = false; tf = t; prox = t; d0 = Dist(); l0 = p.lineLength; vSoma = vPico = 0; vN = 0; Log("PUXÃO 6 toques/s, 3 s: dist=" + d0.ToString("0.0") + " alt=" + (p.position.y - jog.transform.position.y).ToString("0.0")); passo = 7; } break;
      case 8: Jogo.PilotoTeste = t - tf < 5f; if (t - tf >= 5.3f) { Jogo.PilotoTeste = false; tf = t; l0 = p.lineLength; Jogo.RecolherSegurandoTeste = true; Jogo.ToqueEspacoTeste = true; Log("RECOLHER segurando: linha=" + l0.ToString("0.0")); passo = 9; } break;
      case 9: if (!fotoRec && p.lineLength < l0 - 8f) { fotoRec = true; { var BF2 = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; foreach (var d in Object.FindObjectsByType<PipaVerse.Demo.Dialogo>(FindObjectsSortMode.None)) { var fm = typeof(PipaVerse.Demo.Dialogo).GetField("mostrando", BF2); var pr = typeof(PipaVerse.Demo.Dialogo).GetMethod("Proxima", BF2); for (int i = 0; i < 20 && (bool)fm.GetValue(d); i++) pr.Invoke(d, new object[] { true }); } } ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/lista5_2026-12-08/camera_3p_recolhendo.png"); Log("foto do recolher " + Cam()); } if (meio) Log($"  recolhendo linha={p.lineLength:0.0} estado={p.state} " + Cam());
        if (t - tf >= 2f || p.state != EstadoPipa.Voando && p.state != EstadoPipa.Recolhendo) { Log($"RECOLHER: {(l0 - p.lineLength) / (t - tf):0.0} m/s em {t - tf:0.0} s (estado {p.state})"); Jogo.RecolherSegurandoTeste = null; tf = t; passo = 10; } break;
      case 10: Jogo.PilotoTeste = true; if (t - tf >= 0f && p.state != EstadoPipa.Voando) { if (p.state != EstadoPipa.Guardada) p.Guardar(); p.Lancar(jog.PosicaoMao()); Set(j, "empinando", true); } tf = t; passo = 11; break;
      case 11: Jogo.PilotoTeste = true; if (t - tf >= 8f) { Jogo.PilotoTeste = false; Jogo.BaixarTeste = true; vSoma = vPico = 0; vN = 0; tf = t; Log("DESBICAR (referência) alt=" + (p.position.y - jog.transform.position.y).ToString("0.0")); passo = 12; } break;
      case 12: if (t - tf > 0.5f) { vSoma += p.velocity.magnitude; vN++; vPico = Mathf.Max(vPico, p.velocity.magnitude); }
        if (t - tf >= 2f || p.state != EstadoPipa.Voando) { Jogo.BaixarTeste = false; Log($"DESBICAR: vel. média {vSoma / Mathf.Max(1, vN):0.0} m/s pico {vPico:0.0} m/s"); passo = 13; } break;
      case 13: Log($"CÂMERA 3ª pessoa: {amostras} quadros, personagem fora do quadro {foraJog}, pipa fora {foraPipa} (no recolher {foraRec} de {amRec}); pipa sob o HUD de cima (y>0,86) {sobHud} (no recolher {sobHudRec}); pés abaixo de y=0,07 {pesBaixo}; FOV máx {fovMax:0}; pés mais baixos y={minPesY:0.00}, pipa mais alta y={maxPipaY:0.00}"); Jogo.PilotoTeste = false; Log("FIM"); EditorApplication.update -= cb; cb = null; break;
    }
  }
}
