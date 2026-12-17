// o12b: estado do tempo/pausa do editor
using UnityEngine;
public static class Script { public static string Run() => $"pausado={UnityEditor.EditorApplication.isPaused} timeScale={Time.timeScale} time={Time.time:F1} unscaled={Time.unscaledTime:F1} frame={Time.frameCount} cena={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}"; }
