// 05/12/2026: fecha o editor (da cópia) sem salvar nada — só para fechar o editor que eu abri para diagnóstico.
public static class Script { public static string Run() { if (UnityEditor.EditorApplication.isPlaying) return "ERRO: em Play"; UnityEditor.EditorApplication.delayCall += () => UnityEditor.EditorApplication.Exit(0); return "saindo"; } }
