// #1: ossos do cabelo do jogador e componentes de dinâmica (molas) no avatar; escala dos ossos de cabelo.
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; var sb = new StringBuilder();
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).Where(a => a.GetComponent<PipaVerse.Morador>() == null && a.Raiz).OrderBy(a => (a.Raiz.position - j.transform.position).sqrMagnitude).First();
  sb.Append($"raiz {av.Raiz.name} dist {(av.Raiz.position - j.transform.position).magnitude:F2} | ");
  var tipos = av.Raiz.GetComponentsInChildren<MonoBehaviour>(true).Where(m => m).GroupBy(m => m.GetType().FullName).Select(g => g.Key + "x" + g.Count());
  sb.Append("componentes: " + string.Join(", ", tipos) + " | ");
  foreach (var smr in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
    var mats = string.Join(",", smr.sharedMaterials.Where(m => m).Select(m => m.name));
    if (!mats.ToLower().Contains("hair")) continue;
    var ossos = smr.bones.Where(b => b).Select(b => b.name).Distinct().ToList();
    var naoPadrao = ossos.Where(n => !n.Contains("Head") && !n.Contains("Neck") && !n.Contains("Spine")).ToList();
    sb.Append($"SMR {smr.name} mats {mats} ossos {ossos.Count}: {string.Join(",", ossos.Take(12))} ... extras({naoPadrao.Count}): {string.Join(",", naoPadrao.Take(15))} | ");
    foreach (var b in smr.bones.Where(b => b && (b.name.ToLower().Contains("hair") || b.name.ToLower().Contains("dyn"))).Take(6)) sb.Append($"{b.name} esc {b.lossyScale.x:F2} pai {b.parent?.name} | ");
  }
  return sb.ToString(); } }
