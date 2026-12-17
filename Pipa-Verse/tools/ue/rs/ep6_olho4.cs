using UnityEngine; using System.Collections; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() { if (!Application.isPlaying) return "fora"; var l0 = System.AppDomain.CurrentDomain.GetData("ep6_olho4") as string; if (!string.IsNullOrEmpty(l0)) { System.AppDomain.CurrentDomain.SetData("ep6_olho4", ""); return l0; }
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); j.StartCoroutine(Ler(j)); return "lendo"; }
  static IEnumerator Ler(PipaVerse.Jogo j) { var av = typeof(PipaVerse.Jogo).GetField("avatarJogador",F).GetValue(j);
    var an = av.GetType().GetProperty("AnimatorVisivel",F).GetValue(av) as Animator; var hips = an.GetBoneTransform(HumanBodyBones.Hips); var h = an.GetBoneTransform(HumanBodyBones.Head);
    yield return null; var cam = Camera.main.transform.position;
    string s = $"apósUpdate: animRoot {an.transform.position} hips {hips.position} hipsLocal {hips.localPosition} head {h.position} cam {cam} cullMode {an.cullingMode} applyRoot {an.applyRootMotion} updMode {an.updateMode} enabled {an.enabled}";
    yield return new WaitForEndOfFrame(); s += $" || fim: animRoot {an.transform.position} hips {hips.position} hipsLocal {hips.localPosition} head {h.position}";
    System.AppDomain.CurrentDomain.SetData("ep6_olho4", s); } }
