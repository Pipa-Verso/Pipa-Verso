using UnityEditor; using UnityEngine;
public static class Script { public static string Run() => $"pausado={EditorApplication.isPaused} t={Time.time:0.0} frame={Time.frameCount} runInBg={Application.runInBackground} foco={Application.isFocused} timeScale={Time.timeScale}"; }
