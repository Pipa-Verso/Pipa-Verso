// T3 (13/12): O espelho do lobby está aberto? + título da janela do lobby (se houver).
using System.Reflection; using UnityEngine; using UnityEngine.UI;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play"; var l = PipaVerse.Lobby.LobbyOnline.Atual; if (l == null) return "sem lobby";
  var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var e = (PipaVerse.Lobby.EspelhoLobby)l.GetType().GetField("espelho", F).GetValue(l);
  return "espelho=" + (e != null && e.Aberto) + " conectado=" + l.GetType().GetField("conectado", F).GetValue(l); } }
