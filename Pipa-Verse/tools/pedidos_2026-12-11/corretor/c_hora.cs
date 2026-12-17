// ARG = hora (0–24): fixa a hora do dia no Play de teste (CicloDiaNoite.DefinirHora) — só no Play do corretor, para as fotos ficarem com a luz da foto do Eduardo (12:00)
using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; PipaVerse.CicloDiaNoite.DefinirHora(float.Parse("@ARG@", System.Globalization.CultureInfo.InvariantCulture)); return "hora " + PipaVerse.CicloDiaNoite.Hora; } }
