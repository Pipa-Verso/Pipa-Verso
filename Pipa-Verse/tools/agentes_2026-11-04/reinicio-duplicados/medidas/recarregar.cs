if (!UnityEditor.EditorApplication.isPlaying) return "parado";
UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex); return "recarregando";
