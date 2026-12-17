// T27 (23/11): TESTE no Play — muda olhoFrente/olhoCima do AvatarJogador (ARG = "frente cima"), sem gravar nada
using UnityEngine; using System.Reflection; using PipaVerse;
public static class Script { const string ARG = "@ARG@"; public static string Run() {
  var j = Object.FindFirstObjectByType<Jogo>(); var av = typeof(Jogo).GetField("avatarJogador", BindingFlags.Instance|BindingFlags.NonPublic).GetValue(j) as PipaVerse.Avatares.AvatarJogador;
  var a = ARG.Split(' '); var ci = System.Globalization.CultureInfo.InvariantCulture; string antes = $"{av.olhoFrente}/{av.olhoCima}";
  av.olhoFrente = float.Parse(a[0], ci); av.olhoCima = float.Parse(a[1], ci); return $"olho antes {antes} agora {av.olhoFrente}/{av.olhoCima}"; } }
