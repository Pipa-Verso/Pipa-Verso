using UnityEngine; using System.Linq; using System.Text;
// Em Play (13/10): o que o SonsCidade está tocando agora
public static class Script { public static string Run() {
    var s = GameObject.Find("SonsCidade"); if (s == null) return "SEM SonsCidade";
    var sb = new StringBuilder();
    var ouv = Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
    sb.AppendLine($"ouvintes {ouv.Length} ({string.Join(",", ouv.Select(o => o.name))}), volume geral {AudioListener.volume}");
    foreach (var a in s.GetComponentsInChildren<AudioSource>())
        if (a.isPlaying) sb.AppendLine($"{a.name}: {(a.clip ? a.clip.name : "-")} vol {a.volume:F2} tom {a.pitch:F2} 3D {a.spatialBlend:F0} dist {(a.spatialBlend > 0 && Camera.main ? Vector3.Distance(a.transform.position, Camera.main.transform.position) : 0):F0} m");
    sb.AppendLine("noite " + PipaVerse.CicloDiaNoite.Noite.ToString("F2"));
    return sb.ToString();
} }
