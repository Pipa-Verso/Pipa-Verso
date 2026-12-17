using UnityEngine; using UnityEditor;
public static class Script { public static string Run(){ return $"timeScale={Time.timeScale} dt={Time.deltaTime:F3} maxDt={Time.maximumDeltaTime} t={Time.time:F1} real={Time.realtimeSinceStartup:F1} fixed={Time.fixedDeltaTime}"; } }
