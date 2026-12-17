using UnityEngine;
public static class Script { public static string Run() => $"timeScale={Time.timeScale} time={Time.time:F1} frame={Time.frameCount} playing={Application.isPlaying} foco={Application.isFocused}"; }
