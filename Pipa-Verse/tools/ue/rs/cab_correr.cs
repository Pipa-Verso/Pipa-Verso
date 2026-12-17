// Jogador correndo em círculo 7 s (stick de toque); mede a torção das mechas (0 = certo; 90 = mecha de lado) e tira 4 fotos na resolução da tela.
// cabelo_modo.txt: "com" | "sem" (correção CabeloAposPose)
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections; using System.Collections.Generic;
public static class Script { static List<(Transform t, Quaternion h)> ps; static double t0, ultF; static int nf, ruins, quadros; static float pior; static string modo; static object ent; static FieldInfo fStick, fTouch; static List<UnityEngine.UIElements.UIDocument> ds; static Transform cab; static string pos; static PipaVerse.CameraRig rig; static List<Behaviour> est; static string metodo;
  public static string Run() { if (!Application.isPlaying) return "fora";
    modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_modo.txt").Trim();
    var cap = Object.FindFirstObjectByType<PipaVerse.CabeloAposPose>(); 
    var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).First(a => a.Raiz != null && a.Raiz.root.name == "Jogador");
    var tipo = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Genies.Components.Dynamics.DynamicsStructure")).First(t => t != null);
    var F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance; ps = new List<(Transform, Quaternion)>();
    foreach (Component e in av.Raiz.GetComponentsInChildren(tipo, true)) foreach (var p in (IList)tipo.GetField("Particles", F).GetValue(e))
      if ((float)p.GetType().GetField("RotationAnchor", F).GetValue(p) < 1f) ps.Add((((Component)p).transform, (Quaternion)p.GetType().GetField("LocalHomeRotation", F).GetValue(p)));
    var dlg = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>(); var mAv = typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", F); for (int k = 0; dlg != null && dlg.Ativo && k < 60; k++) mAv.Invoke(dlg, null);
    cab = av.AnimatorVisivel.GetBoneTransform(HumanBodyBones.Head); pos = "";
    est = av.Raiz.GetComponentsInChildren(tipo, true).Cast<Behaviour>().ToList(); var rs = tipo.GetMethod("ResetParticlesToHomeTransforms", F, null, System.Type.EmptyTypes, null);
    metodo = "";
    var fUm = tipo.GetField("DynamicsUpdateMethod", F); metodo = "ligadas " + est.Count(b => b.enabled) + "/" + est.Count;
    var jd = Object.FindFirstObjectByType<PipaVerse.Jogo>(); rig = jd.GetType().GetField("rig", F).GetValue(jd) as PipaVerse.CameraRig; ent = jd.GetType().GetField("entrada", F).GetValue(jd);
    fStick = ent.GetType().GetField("toqueStick"); fTouch = ent.GetType().GetField("touchMode"); fTouch.SetValue(ent, true);
    ds = Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsSortMode.None).Where(d => d.rootVisualElement != null).ToList();
    Time.timeScale = 1f; nf = 0; ruins = 0; quadros = 0; pior = 0; ultF = 0; t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= T; EditorApplication.update += T;
    return $"modo {modo}: {ps.Count} ossos, diálogo {(dlg != null && dlg.Ativo ? "aberto" : "fechado")}"; }
  static float Tor(Quaternion d) { float a = Mathf.Abs(Mathf.DeltaAngle(0, 2f * Mathf.Atan2(d.x, d.w) * Mathf.Rad2Deg)); return a > 90 ? 180 - a : a; }
  static void T() { double t = EditorApplication.timeSinceStartup - t0;
    rig.distancia = 2.4f; fStick.SetValue(ent, new Vector2(Mathf.Sin((float)t * 0.9f) * 0.5f, 0.95f));
    float p = 0; foreach (var (tr, h) in ps) if (tr) p = Mathf.Max(p, Tor(Quaternion.Inverse(h) * tr.localRotation));
    quadros++; if (p > 30) ruins++; pior = Mathf.Max(pior, p);
    if (t > 1.5 && t - ultF > 1.4 && nf < 4) { ultF = t; nf++; foreach (var d in ds) if (d && d.rootVisualElement != null) d.rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.None;
      ScreenCapture.CaptureScreenshot($"D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/correr_{modo}_{nf}.png", 1); var sp = Camera.main.WorldToScreenPoint(cab.position + Vector3.up * 0.08f); pos += $"{nf} {sp.x:F0} {Screen.height - sp.y:F0} "; }
    else if (nf > 0) foreach (var d in ds) if (d && d.rootVisualElement != null) d.rootVisualElement.style.display = UnityEngine.UIElements.DisplayStyle.Flex;
    if (t < 7.5) return; EditorApplication.update -= T; fStick.SetValue(ent, Vector2.zero); fTouch.SetValue(ent, false);
    var cap = Object.FindFirstObjectByType<PipaVerse.CabeloAposPose>(); 
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_desvio.txt", pos + $"correndo, {modo} (física {metodo}): mecha de lado (>30°) em {100f * ruins / quadros:F0}% dos quadros, pior {pior:F0}° ({quadros} quadros)"); } }
