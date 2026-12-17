public static class Script { public static string Run() =>
  "cena=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path + " mute=" + UnityEditor.EditorUtility.audioMasterMute + " play=" + UnityEditor.EditorApplication.isPlaying; }
