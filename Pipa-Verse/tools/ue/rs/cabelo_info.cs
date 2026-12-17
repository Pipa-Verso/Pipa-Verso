using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).FirstOrDefault(a => a.GetComponentInParent<PipaVerse.Jogador>() != null || (a.Raiz != null && a.Raiz.GetComponentInParent<PipaVerse.Jogador>() != null)) ?? Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).FirstOrDefault(a => !a.name.Contains("Morador"));
  if (av == null || av.Raiz == null) return "sem avatar do jogador";
  var sb = new StringBuilder($"avatar {av.name} raiz {av.Raiz.name} | ");
  var tipos = av.Raiz.GetComponentsInChildren<Component>(true).Select(c => c.GetType().Name).Where(n => n.Contains("Dynam") || n.Contains("Spring") || n.Contains("Jiggle") || n.Contains("Hair") || n.Contains("Cloth") || n.Contains("Physics")).GroupBy(x => x).Select(g => g.Key + " x" + g.Count());
  sb.Append("componentes: " + string.Join(", ", tipos) + " | ");
  foreach (var r in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
    var bn = r.bones.Where(b => b != null).Select(b => b.name).ToArray();
    var hairBones = bn.Where(n => n.ToLower().Contains("hair") || n.ToLower().Contains("dyn") || n.ToLower().Contains("jiggle")).Take(6);
    sb.Append($"[{r.name}: {r.sharedMesh?.vertexCount} vért, {bn.Length} ossos, raiz {r.rootBone?.name}{(hairBones.Any() ? ", ossos de cabelo: " + string.Join(",", hairBones) : "")}] ");
  }
  return sb.ToString(); } }
