// T3 (13/12): confere se a compilação já tem as correções (membros novos).
using System.Reflection; public static class Script { public static string Run() {
  var F = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  bool a = typeof(PipaVerse.Online.EntradaOnline).GetProperty("ContaAnterior", F) != null;
  bool b = typeof(PipaVerse.Demo.EstadoDemo).GetField("contaOnline", F) != null;
  bool c = typeof(PipaVerse.Lobby.EspelhoLobby).GetMethod("Voltar", F) != null;
  bool d = typeof(PipaVerse.Lobby.LobbyOnline).GetMethod("TrocarPagasSemPosse", F) != null;
  return $"ContaAnterior={a} contaOnline={b} Voltar={c} TrocarPagas={d}"; } }
