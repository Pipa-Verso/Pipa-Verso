using UnityEditor;
public static class Script { public static string Run() { if (EditorApplication.isPlaying) return "ja em play"; if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) return "ERRO: cena suja, nao entro"; EditorApplication.EnterPlaymode(); return "entrando em play"; } }
