using UnityEngine;
public static class Script { public static string Run() { Application.runInBackground = true; return $"t={Time.time:F1} frames={Time.frameCount}"; } }
