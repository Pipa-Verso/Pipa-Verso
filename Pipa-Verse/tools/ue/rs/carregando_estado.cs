using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
    var tc = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(c => c.GetType().Name == "TelaCarregando" && c.isActiveAndEnabled).Count();
    return $"telaCarregando ativa={tc} t={Time.time:F0} fps≈{1f / Mathf.Max(Time.smoothDeltaTime, 1e-4f):F0} vram usada? {SystemInfo.graphicsMemorySize} MB total";
} }
