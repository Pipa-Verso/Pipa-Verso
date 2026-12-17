// Lê o resultado do pj_teste.cs (tools/pipa_jogabilidade/teste_play.txt).
using System.IO; public static class Script { public static string Run() {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pipa_jogabilidade/teste_play.txt";
  return File.Exists(ARQ) ? File.ReadAllText(ARQ) : "sem resultado ainda"; } }
