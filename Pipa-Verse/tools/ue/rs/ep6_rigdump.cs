using UnityEngine; using System.Reflection; using System.Linq;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() { if (!Application.isPlaying) return "fora";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", F).GetValue(j);
    var nomes = new[]{"distancia","afastAtual","recuoAtual","olhoPrimeiraPessoa","afastamentoMaxFP","seguindoPipaFP","primeiraPessoa","retrato"};
    var s = string.Join(" ", nomes.Select(n => { var f = typeof(PipaVerse.CameraRig).GetField(n, F); return n + "=" + (f == null ? "?" : f.GetValue(rig)); }));
    var cams = string.Join(",", Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Where(c => c.isActiveAndEnabled).Select(c => c.name + (c == rig.camera ? "*" : "") + "@" + c.transform.position));
    var monos = string.Join(",", rig.camera.GetComponents<MonoBehaviour>().Select(m => m.GetType().Name));
    return s + " | cams " + cams + " | comps " + monos; } }
