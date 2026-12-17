using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class CodexStatus {
    public static string Run() => $"scene={EditorSceneManager.GetActiveScene().path}; play={EditorApplication.isPlaying}; compiling={EditorApplication.isCompiling}; dirty={EditorSceneManager.GetActiveScene().isDirty};";
}
