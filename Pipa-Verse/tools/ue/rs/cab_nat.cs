// Remove registros antigos e registra UMA correção de torção controlada por AppDomain "torcao_on". Depois: par de fotos (on/off) no mesmo lugar.
using UnityEngine; using UnityEngine.Rendering; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections; using System.Collections.Generic;
public static class Script { static List<(Transform t, Quaternion h, bool ancora)> ps; static double t0; static int etapa, ang; static float yaw0, f0; static PipaVerse.CameraRig rig; static PipaVerse.Jogador j; static List<UnityEngine.UIElements.UIDocument> ds;
  public static string Run() { if (!Application.isPlaying) return "fora";
    ang = int.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_modo.txt").Trim());
    var ev = typeof(RenderPipelineManager).GetField("beginContextRendering", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
    int rem = 0; if (ev != null && ev.GetValue(null) is System.Delegate dl) foreach (var d in dl.GetInvocationList()) if (d.Method.Name == "Corrigir") { RenderPipelineManager.beginContextRendering -= (System.Action<ScriptableRenderContext, List<Camera>>)d; rem++; }
    var tipo = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Genies.Components.Dynamics.DynamicsStructure")).First(t => t != null);
    var F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance; ps = new List<(Transform, Quaternion, bool)>();
    foreach (Behaviour e in Object.FindObjectsByType(tipo, FindObjectsSortMode.None))
      foreach (var p in (IList)tipo.GetField("Particles", F).GetValue(e)) ps.Add((((Component)p).transform, (Quaternion)p.GetType().GetField("LocalHomeRotation", F).GetValue(p), (float)p.GetType().GetField("RotationAnchor", F).GetValue(p) >= 1f));
    System.AppDomain.CurrentDomain.SetData("torcao_on", true); RenderPipelineManager.beginContextRendering += Corrigir;
    var jd = Object.FindFirstObjectByType<PipaVerse.Jogo>(); j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); rig = jd.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jd) as PipaVerse.CameraRig;
    var f = PipaVerse.Tri.Frente(j.facing); yaw0 = Mathf.Atan2(f.x, -f.z); f0 = j.facing; etapa = 0; Time.timeScale = 1f;
    ds = Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsSortMode.None).Where(d => d.rootVisualElement != null).ToList();
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return $"removidos {rem} registros antigos, {ps.Count} ossos"; }
  static void Corrigir(ScriptableRenderContext c, List<Camera> cams) { if (!(System.AppDomain.CurrentDomain.GetData("torcao_on") is bool b && b)) return;
    foreach (var (t, h, anc) in ps) { if (t == null || anc) continue;
      var d = Quaternion.Inverse(h) * t.localRotation; var tw = new Quaternion(d.x, 0, 0, d.w); float m = Mathf.Sqrt(tw.x * tw.x + tw.w * tw.w); if (m < 1e-5f) continue;
      tw = new Quaternion(tw.x / m, 0, 0, tw.w / m); t.localRotation = h * (d * Quaternion.Inverse(tw)); } }
  static void Ui(bool v) { foreach (var d in ds) if (d && d.rootVisualElement != null) d.rootVisualElement.style.display = v ? UnityEngine.UIElements.DisplayStyle.Flex : UnityEngine.UIElements.DisplayStyle.None; }
  static void T() { double t = EditorApplication.timeSinceStartup - t0;
    rig.yaw = yaw0; rig.distancia = 2.6f; rig.pitch = -0.35f; j.facing = f0 + 0.6f * ang;
    var dir = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/";
    if (etapa == 0 && t > 1.2) { Ui(false); etapa = 1; }
    else if (etapa == 1 && t > 1.4) { ScreenCapture.CaptureScreenshot(dir + $"nat_on_{ang}.png", 1); etapa = 2; }
    else if (etapa == 2 && t > 1.7) { System.AppDomain.CurrentDomain.SetData("torcao_on", false); etapa = 3; }
    else if (etapa == 3 && t > 2.0) { ScreenCapture.CaptureScreenshot(dir + $"nat_off_{ang}.png", 1); etapa = 4; }
    else if (etapa == 4 && t > 2.3) { System.AppDomain.CurrentDomain.SetData("torcao_on", true); Ui(true); EditorApplication.update -= T; } } }
