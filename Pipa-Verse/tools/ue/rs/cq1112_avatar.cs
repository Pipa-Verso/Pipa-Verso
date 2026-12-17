using UnityEngine; using System.Reflection; using System.Text; using System.Linq;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var av = typeof(PipaVerse.Jogo).GetField("avatarJogador", F)?.GetValue(j) as Component;
  var jog = typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j) as Component;
  var sb = new StringBuilder($"jog={jog.transform.position} av={(av!=null?av.name:"null")} ");
  if (av == null) return sb.ToString();
  var raiz = av.GetType().GetProperty("Raiz")?.GetValue(av) as Transform;
  sb.Append($"raiz={(raiz!=null?raiz.name+" ativo="+raiz.gameObject.activeInHierarchy+" pos="+raiz.position:"null")} visivelCampo={av.GetType().GetField("visivel",F)?.GetValue(av)} cabecaEsc={av.GetType().GetProperty("CabecaEscondida")?.GetValue(av)} ");
  if (raiz == null) return sb.ToString();
  var rs = raiz.GetComponentsInChildren<Renderer>(true);
  sb.Append($"renderers={rs.Length} enabled={rs.Count(r=>r.enabled)} forceOff={rs.Count(r=>r.forceRenderingOff)} ativos={rs.Count(r=>r.gameObject.activeInHierarchy)} visiveis={rs.Count(r=>r.isVisible)} | ");
  foreach (var r in rs.Take(14)) sb.Append($"{r.name}[en={r.enabled} off={r.forceRenderingOff} at={r.gameObject.activeInHierarchy} lay={r.gameObject.layer} c={r.bounds.center.ToString("F1")}] ");
  var cam = Camera.main; sb.Append($" cam={cam.transform.position} near={cam.nearClipPlane} far={cam.farClipPlane} mask={cam.cullingMask}");
  return sb.ToString(); } }
