using UnityEngine;
public static class Script { public static string Run() { return $"timeScale={Time.timeScale} frame={Time.frameCount} dt={Time.deltaTime} paused={UnityEditor.EditorApplication.isPaused} playing={Application.isPlaying}"; } }
