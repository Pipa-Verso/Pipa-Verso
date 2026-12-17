// Teste ao vivo: antes de desenhar cada quadro, tira a TORÇÃO (giro em volta do eixo X da mecha) dos ossos de mecha, mantendo o balanço.
// cabelo_modo.txt: "on" | "off"
using UnityEngine; using UnityEngine.Rendering; using System.Linq; using System.Reflection; using System.Collections; using System.Collections.Generic;
public static class Script { static List<(Transform t, Quaternion h, bool ancora)> ps; static bool reg; public static int n;
  public static string Run() { if (!Application.isPlaying) return "fora";
    var modo = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/cabelo_modo.txt").Trim();
    var tipo = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Genies.Components.Dynamics.DynamicsStructure")).First(t => t != null);
    var F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance; ps = new List<(Transform, Quaternion, bool)>();
    foreach (Behaviour e in Object.FindObjectsByType(tipo, FindObjectsSortMode.None))
      foreach (var p in (IList)tipo.GetField("Particles", F).GetValue(e)) ps.Add((((Component)p).transform, (Quaternion)p.GetType().GetField("LocalHomeRotation", F).GetValue(p), (float)p.GetType().GetField("RotationAnchor", F).GetValue(p) >= 1f));
    RenderPipelineManager.beginContextRendering -= Corrigir; if (modo == "on") RenderPipelineManager.beginContextRendering += Corrigir;
    return $"torção {modo}: {ps.Count} ossos"; }
  static void Corrigir(ScriptableRenderContext c, List<Camera> cams) { n++;
    foreach (var (t, h, anc) in ps) { if (t == null || anc) continue;
      var d = Quaternion.Inverse(h) * t.localRotation;
      var tw = new Quaternion(d.x, 0, 0, d.w); float m = Mathf.Sqrt(tw.x * tw.x + tw.w * tw.w); if (m < 1e-5f) continue; tw = new Quaternion(tw.x / m, 0, 0, tw.w / m);
      t.localRotation = h * (d * Quaternion.Inverse(tw)); } } }
