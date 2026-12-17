using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() { var sb = new System.Text.StringBuilder();
  foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).Take(3)) {
    var av = m.GetComponent<PipaVerse.Avatares.AvatarJogador>(); var p = m.GetComponent<PipaVerse.Personagem>();
    var np = typeof(PipaVerse.Avatares.AvatarJogador).GetField("npcProprio", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(av);
    var esp = typeof(PipaVerse.Avatares.AvatarJogador).GetField("espelho", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(av);
    sb.Append($"{m.name}: animVis={av.AnimatorVisivel?.name} avatarOk={(av.AnimatorVisivel && av.AnimatorVisivel.avatar ? av.AnimatorVisivel.avatar.isValid : false)} p.Animator={p.Animator?.name} npcProprio={(np != null)} espelho={(esp != null)} raizPai={av.Raiz?.parent?.name} pronto={av.Pronto} | "); }
  return sb.ToString(); } }
