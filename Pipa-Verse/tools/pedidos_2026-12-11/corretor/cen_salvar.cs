using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
public static class Script { public static string Run() { var s=SceneManager.GetActiveScene(); if (s.path!="Assets/PipaVerse/Cenas/ReeloCity.unity") return "cena errada "+s.path; EditorSceneManager.MarkSceneDirty(s); bool ok=EditorSceneManager.SaveScene(s); return "salvo="+ok; } }
