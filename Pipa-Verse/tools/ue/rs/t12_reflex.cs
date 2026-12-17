public static class Script { public static string Run() { var t = System.Type.GetType("PipaVerse.Jogo, Assembly-CSharp"); if (t == null) return "sem tipo Jogo";
 var f = System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
 return $"CriarPortasHall={t.GetMethod("CriarPortasHall",f)!=null} AtravessarPortaHall={t.GetMethod("AtravessarPortaHall",f)!=null} seguirDigoDestino={t.GetField("seguirDigoDestino",f)!=null}"; } }
