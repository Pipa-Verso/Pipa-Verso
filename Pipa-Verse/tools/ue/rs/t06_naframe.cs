// 06/12: o que está colado na câmera (renderers cujo volume contém ou fica a < 0,4 m da câmera do rig) — 1ª pessoa olhando para baixo
using UnityEngine; using System.Reflection; using System.Linq;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = (PipaVerse.CameraRig)j.GetType().GetField("rig", F).GetValue(j); var c = rig.camera;
    var p = c.transform.position; var sb = new System.Text.StringBuilder($"1P={rig.primeiraPessoa} cam {p:F2} pitch {rig.pitch:F2} near {c.nearClipPlane:F3} mask {c.cullingMask} | ");
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { if (!r.enabled || !r.gameObject.activeInHierarchy) continue; var b = r.bounds; float d = Mathf.Sqrt(b.SqrDistance(p)); if (d > 0.4f) continue;
      bool vis = (c.cullingMask & (1 << r.gameObject.layer)) != 0; sb.Append($"{r.name}[{r.GetType().Name},camada {r.gameObject.layer},{(vis ? "VISTO" : "oculto")},sombra {r.shadowCastingMode},d {d:F2}, pai {(r.transform.parent ? r.transform.parent.name : "-")}]; "); }
    var hit = Physics.Raycast(p, c.transform.forward, out var h, 50f) ? h.collider.name + " a " + h.distance.ToString("F2") : "nada";
    return sb.ToString() + " | raio frente: " + hit; } }
