using UnityEngine; using System.Collections; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public; public static string log = "";
  public static string Run() { if (!Application.isPlaying) return "fora"; var l0 = System.AppDomain.CurrentDomain.GetData("ep6_olho3") as string; if (!string.IsNullOrEmpty(l0)) { System.AppDomain.CurrentDomain.SetData("ep6_olho3", ""); return l0; }
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); j.StartCoroutine(Ler(j)); return "lendo (rode de novo)"; }
  static IEnumerator Ler(PipaVerse.Jogo j) { var av = typeof(PipaVerse.Jogo).GetField("avatarJogador",F).GetValue(j);
    var an = av.GetType().GetProperty("AnimatorVisivel",F).GetValue(av) as Animator; var h = an.GetBoneTransform(HumanBodyBones.Head);
    var pOl = av.GetType().GetProperty("OlhoLocal",F); var s = "";
    for (int i = 0; i < 3; i++) { yield return null; s += $"[apósUpdate cab {h.position} ol {pOl.GetValue(av)}] "; yield return new WaitForEndOfFrame(); s += $"[fim cab {h.position} ol {pOl.GetValue(av)} raizCab {h.root.name}] "; }
    System.AppDomain.CurrentDomain.SetData("ep6_olho3", "pronto " + s); } }
