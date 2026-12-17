using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var av = typeof(PipaVerse.Jogo).GetField("avatarJogador", F).GetValue(j) as PipaVerse.Avatares.AvatarJogador;
    var s = ""; foreach (var suf in "@ARG@".Split(',')) { var r = av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(x => x.name.EndsWith("_" + suf) && x.name.StartsWith("AvatarBase")); r.gameObject.SetActive(!r.gameObject.activeSelf); s += r.name + "=" + r.gameObject.activeSelf + " "; }
    UnityEngine.ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/historia/cap2/missao/fotos/t4_sub_" + "@ARG@".Replace(",", "") + (s.Contains("False") ? "_off" : "_on") + ".png"); return s; } }
