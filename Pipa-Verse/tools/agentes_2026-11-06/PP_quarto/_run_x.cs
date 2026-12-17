// PP: no menu leve, o mesmo que clicar em "Continuar explorando"
public static class Script { public static string Run() { bool m = PipaVerse.Demo.TelaAbertura.MenuAberto; PipaVerse.Demo.TelaAbertura.PercursoContinuar(); return "menu=" + m + " continuar"; } }
