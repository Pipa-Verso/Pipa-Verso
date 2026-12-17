public static class Script { public static string Run() => $"play={UnityEditor.EditorApplication.isPlaying} jogo={UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>() != null}"; }
