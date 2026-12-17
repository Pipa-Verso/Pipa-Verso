// o12e 12/11/2026: no Play de TESTE (save de teste), fixa 11h para as fotos antes/depois saírem com a mesma luz.
public static class Script { public static string Run() { if (!UnityEngine.Application.isPlaying) return "fora do Play"; PipaVerse.CicloDiaNoite.DefinirHora(11f); return "hora=" + PipaVerse.CicloDiaNoite.Hora; } }
