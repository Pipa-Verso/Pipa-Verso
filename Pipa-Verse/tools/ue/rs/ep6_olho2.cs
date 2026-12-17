using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  static string Cam(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() { if (!Application.isPlaying) return "fora";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var av = typeof(PipaVerse.Jogo).GetField("avatarJogador",F).GetValue(j);
    var an = av.GetType().GetProperty("AnimatorVisivel",F)?.GetValue(av) as Animator; if (an == null) return "sem AnimatorVisivel";
    var h = an.GetBoneTransform(HumanBodyBones.Head); var hips = an.GetBoneTransform(HumanBodyBones.Hips);
    return $"animator {Cam(an.transform)} @ {an.transform.position} ativo {an.isActiveAndEnabled} | cabeça {h?.position} quadril {hips?.position} | escala {an.transform.lossyScale}"; } }
