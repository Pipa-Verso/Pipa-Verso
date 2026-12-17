using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() { if (!Application.isPlaying) return "fora";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(j);
    var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador",F).GetValue(j);
    var p = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>().pipaJogador;
    return $"cam {rig.camera.transform.position} jogador {jog.Posicao} pipa {p.position} linha {p.lineLength:0.0} 1ªp {rig.primeiraPessoa}"; } }
