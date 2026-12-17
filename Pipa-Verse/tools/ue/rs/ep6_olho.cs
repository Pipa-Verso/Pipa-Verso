using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() { if (!Application.isPlaying) return "fora";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador",F).GetValue(j);
    var av = typeof(PipaVerse.Jogo).GetField("avatarJogador",F).GetValue(j); var avT = av.GetType();
    var ol = avT.GetProperty("OlhoLocal",F)?.GetValue(av); var avComp = av as Component;
    return $"jog.transform {jog.transform.position} rot {jog.transform.eulerAngles} escala {jog.transform.lossyScale} pai {(jog.transform.parent? jog.transform.parent.name : "-")} | Posicao {jog.Posicao} | OlhoLocal {ol} | avatar tipo {avT.Name} go {(avComp? avComp.transform.position.ToString() : "-")}"; } }
