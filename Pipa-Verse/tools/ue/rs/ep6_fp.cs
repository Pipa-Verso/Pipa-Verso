using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() { if (!Application.isPlaying) return "fora";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(j);
    var m = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var p = m.pipaJogador;
    return $"primeiraPessoa={rig.primeiraPessoa} pipa={p.state} dist={(p.position - rig.camera.transform.position).magnitude:0.0} linha={p.lineLength:0.0} voo={(p.voo!=null)}"; } }
