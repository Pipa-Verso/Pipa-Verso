// T8 18/11 (base: t1pl_foto.cs): fotos no Play sem câmera nova — a Camera.main vai ao ponto só na hora de renderizar. @ARG@:
//   perto I D       -> segue a I-ésima pipa-modelo de NPC montada mais perto do jogador, a D m dela (do lado de onde a câmera está)
//   foto NOME       -> grava a Game view em production/qa/evidence/pedidos_2026-11-18/t8_NOME.png
//   fim             -> a câmera volta ao jogador
using UnityEngine; using UnityEngine.Rendering; using System.Globalization; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection;
public static class Script {
  const string CHAVE = "t8_foto_cb";
  const BindingFlags BF = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    string arg = "@ARG@";
    var velho = System.AppDomain.CurrentDomain.GetData(CHAVE) as System.Action<ScriptableRenderContext, Camera>;
    if (arg.StartsWith("perto") || arg == "fim") { if (velho != null) RenderPipelineManager.beginCameraRendering -= velho; System.AppDomain.CurrentDomain.SetData(CHAVE, null); }
    if (arg == "fim") { { var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jg != null) typeof(PipaVerse.Jogo).GetField("revisaoFotos", BF).SetValue(jg, false); } foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (cv.name == "Menus") cv.enabled = true; return "callback tirado"; }
    if (arg.StartsWith("foto")) {
      var hud = Object.FindFirstObjectByType<PipaVerse.UI.HudUI>();
      var st = hud != null ? typeof(PipaVerse.UI.HudUI).GetField("start", BF)?.GetValue(hud) as Component : null; if (st != null) st.gameObject.SetActive(false); if (hud != null) hud.EsconderInicio = true;
      foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (cv.name == "Menus") cv.enabled = false;
      var p = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18/t8_" + arg.Substring(5).Trim() + ".png"; ScreenCapture.CaptureScreenshot(p); return "foto " + p; }
    var v = arg.Split(' '); bool mesma = v[1] == "m"; int idx = mesma ? 0 : int.Parse(v[1]); float dist = float.Parse(v[2], CultureInfo.InvariantCulture);
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); if (mis == null) return "sem Missao";
    var lista = (IList)typeof(PipaVerse.Demo.Missao).GetField("praca_", BF).GetValue(mis);
    var cam = Camera.main; var cp = cam.transform.position;
    var ks = new List<PipaVerse.Pipa>();
    foreach (var e in lista) { var k = (PipaVerse.Pipa)e.GetType().GetField("kite", BF).GetValue(e); var raiz = k != null && k.Linha != null ? k.Linha.transform.parent : null;
      if (raiz == null || k.Descarregada || !k.Active || raiz.GetComponentInChildren<LODGroup>(false) == null) continue; ks.Add(k); }
    if (ks.Count == 0) return "nenhuma pipa montada no ar";
    ks = ks.OrderBy(k => Vector3.Distance(cp, k.position)).ToList(); idx = Mathf.Clamp(idx, 0, ks.Count - 1);
    var kite = mesma && System.AppDomain.CurrentDomain.GetData("t8_alvo") is PipaVerse.Pipa ka && ks.Contains(ka) ? ka : ks[idx]; System.AppDomain.CurrentDomain.SetData("t8_alvo", kite); var raizK = kite.Linha.transform.parent;
    var lg0 = raizK.GetComponentInChildren<LODGroup>(false); var corpo = lg0.transform.parent;
    // câmera na frente da pipa (Corpo: frente +Z, virada para quem empina), um pouco abaixo, como o jogador a vê do chão
    var frente = corpo.forward; frente.y = 0; if (frente.sqrMagnitude < 0.01f) frente = Vector3.forward; frente.Normalize();
    var dirF = (frente + Vector3.down * 0.35f).normalized;
    { var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jg != null) typeof(PipaVerse.Jogo).GetField("revisaoFotos", BF).SetValue(jg, true); }
    string modelo = "?"; foreach (var r in lg0.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m != null && modelo == "?" && !m.name.StartsWith("Ref_") && !m.name.StartsWith("Pipa_")) modelo = m.name;
    System.Action<ScriptableRenderContext, Camera> cb = (ctx, c) => { if (c != Camera.main || kite == null) return;
      var lg = raizK != null ? raizK.GetComponentInChildren<LODGroup>(false) : null; var cen = lg != null ? lg.transform.TransformPoint(lg.localReferencePoint) : kite.position;
      var pos = cen + dirF * dist; c.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(cen - pos)); };
    RenderPipelineManager.beginCameraRendering += cb; System.AppDomain.CurrentDomain.SetData(CHAVE, cb);
    return string.Format(CultureInfo.InvariantCulture, "seguindo pipa {0} (material {1}) a {2:0} m; está a {3:0} m da câmera", idx, modelo, dist, Vector3.Distance(cp, kite.position));
  }
}
