// BUG1C: fecha o editor (sem salvar cena: nada mudou) — usado quando o CloseMainWindow não fecha
public static class Script { public static string Run() { if (UnityEditor.EditorApplication.isPlaying) return "em Play"; var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); if (s.isDirty) return "cena suja " + s.name;
  UnityEditor.EditorApplication.delayCall += () => UnityEditor.EditorApplication.Exit(0); return "saindo"; } }
