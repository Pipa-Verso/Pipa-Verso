// Desliga a correção de torção de teste e compara, no mesmo lugar: cabelo natural x depois de ResetParticlesToHomeTransforms (física parada).
using UnityEngine; using UnityEngine.Rendering; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script { static double t0; static int etapa; static List<Behaviour> est; static MethodInfo reset; static List<UnityEngine.UIElements.UIDocument> ds; static PipaVerse.CameraRig rig; static float yaw0;
  public static string Run() { if (!Application.isPlaying) return "fora";
    var ev = typeof(RenderPipelineManager).GetField("beginContextRendering", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
    int rem = 0; if (ev != null && ev.GetValue(null) is System.Delegate dl) foreach (var d in dl.GetInvocationList()) if (d.Method.Name == "Corrigir") { RenderPipelineManager.beginContextRendering -= (System.Action<ScriptableRenderContext, List<Camera>>)d; rem++; }
    var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).First(a => a.Raiz != null && a.Raiz.root.name == "Jogador");
    var tipo = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Genies.Components.Dynamics.DynamicsStructure")).First(t => t != null);
    est = av.Raiz.GetComponentsInChildren(tipo, true).Cast<Behaviour>().ToList();
    reset = tipo.GetMethod("ResetParticlesToHomeTransforms", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, System.Type.EmptyTypes, null);
    var cap = Object.FindFirstObjectByType<PipaVerse.CabeloAposPose>(); if (cap) cap.enabled = false;   // não interferir na comparação
    var jd = Object.FindFirstObjectByType<PipaVerse.Jogo>(); rig = jd.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jd) as PipaVerse.CameraRig; yaw0 = rig.yaw;
    ds = Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsSortMode.None).Where(d => d.rootVisualElement != null).ToList();
    etapa = 0; Time.timeScale = 1f; t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return $"torção removida ({rem}); {est.Count} estruturas"; }
  static void Ui(bool v) { foreach (var d in ds) if (d && d.rootVisualElement != null) d.rootVisualElement.style.display = v ? UnityEngine.UIElements.DisplayStyle.Flex : UnityEngine.UIElements.DisplayStyle.None; }
  static void T() { double t = EditorApplication.timeSinceStartup - t0; var dir = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/";
    rig.yaw = yaw0; rig.distancia = 2.6f; rig.pitch = -0.35f;
    if (etapa == 0 && t > 0.8) { Ui(false); etapa = 1; }
    else if (etapa == 1 && t > 1.0) { ScreenCapture.CaptureScreenshot(dir + "rep_natural.png", 1); etapa = 2; }
    else if (etapa == 2 && t > 1.3) { foreach (var b in est) { b.enabled = false; reset.Invoke(b, null); } etapa = 3; }
    else if (etapa == 3 && t > 1.6) { ScreenCapture.CaptureScreenshot(dir + "rep_repouso.png", 1); etapa = 4; }
    else if (etapa == 4 && t > 1.9) { foreach (var b in est) b.enabled = true; Ui(true); var cap = Object.FindFirstObjectByType<PipaVerse.CabeloAposPose>(); if (cap) cap.enabled = true; EditorApplication.update -= T; } } }
