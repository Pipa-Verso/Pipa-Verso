using UnityEngine; using System.Reflection; using System.Linq;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() { if (!Application.isPlaying) return "fora";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador",F).GetValue(j);
    var p = jog.personagem; var av = typeof(PipaVerse.Jogo).GetField("avatarJogador",F).GetValue(j);
    var an = av.GetType().GetProperty("AnimatorVisivel",F).GetValue(av) as Animator;
    var infos = an.GetCurrentAnimatorClipInfo(0).Select(ci => ci.clip.name + ":" + ci.weight.ToString("0.00"));
    var pg = an.GetComponentInParent<PipaVerse.Personagem>();
    return $"personagem jogador clipe={p?.ClipeReal} anim={p?.Animacao} | animator clips [{string.Join(",", infos)}] ctrl {an.runtimeAnimatorController?.name} | personagem do animator {pg?.name} clipe {pg?.ClipeReal}"; } }
