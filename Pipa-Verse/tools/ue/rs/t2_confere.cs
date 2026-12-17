// T2: confere se o teto de contato foi compilado (sem Play)
public static class Script { public static string Run() => "ModificarContatos=" + (typeof(PipaVerse.GTA4.CorpoAtivo).GetMethod("ModificarContatos", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static) != null) + " VelFisicaMaxH=" + PipaVerse.GTA4.CorpoAtivo.VelFisicaMaxH; }
