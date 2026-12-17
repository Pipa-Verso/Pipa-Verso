using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var av = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).FirstOrDefault(a => a.Raiz != null && a.Raiz.root.name == "Jogador");
  if (av == null) return "sem jogador";
  var sb = new StringBuilder();
  var head = av.AnimatorVisivel.GetBoneTransform(HumanBodyBones.Head); sb.Append("Head humanoide = " + head.name + " | ");
  foreach (var t in av.Raiz.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains("Dyn0")).Take(4)) {
    var cad = t.name; var p = t.parent; while (p != null && p != av.Raiz) { cad = p.name + "/" + cad; p = p.parent; } sb.Append(cad + " | "); }
  return sb.ToString(); } }
