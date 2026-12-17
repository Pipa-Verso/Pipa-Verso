// 18/10/2026: lista as luzes (e lâmpadas emissivas) perto do painel de pipas da Reelo Pipas — a que estoura a amarela de plástico
// (Painel_2_2) e a vermelha de tecido abaixo (Painel_1_2). Só lê. Fora do Play.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: não leio a cena do Play";
  var alvo = new Vector3(29.72f, 2.08f, 53.08f); var sb = new StringBuilder();
  foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => (l.transform.position - alvo).magnitude < 6f).OrderBy(l => (l.transform.position - alvo).magnitude))
    sb.AppendLine($"LUZ {GetPath(l.transform)} tipo={l.type} modo={l.lightmapBakeType} pos={l.transform.position.ToString("F2")} dist={(l.transform.position - alvo).magnitude:F2} int={l.intensity:F2} alcance={l.range:F1} ang={l.spotAngle:F0} ativa={l.isActiveAndEnabled} cor={l.color}");
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => (r.bounds.center - alvo).magnitude < 2.5f))
    foreach (var m in r.sharedMaterials) if (m && m.IsKeywordEnabled("_EMISSION") && m.GetColor("_EmissionColor").maxColorComponent > 0.5f)
      sb.AppendLine($"EMISSIVO {GetPath(r.transform)} mat={m.name} em={m.GetColor("_EmissionColor")} pos={r.bounds.center.ToString("F2")}");
  return sb.ToString(); }
  static string GetPath(Transform t) => t.parent ? GetPath(t.parent) + "/" + t.name : t.name; }
