public static class Script { public static string Run() { var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  return "play=" + UnityEngine.Application.isPlaying + " ativa=" + s.name + " t=" + UnityEngine.Time.realtimeSinceStartup + " menuLeve=" + PipaVerse.Demo.TelaAbertura.MenuAberto + " jogo=" + (UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>() != null); } }
