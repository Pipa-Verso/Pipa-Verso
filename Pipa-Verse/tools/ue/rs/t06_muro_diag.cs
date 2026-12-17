// 06/12 teste item 10: por que o ponto seguro não é registrado (só lê)
using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() { if (!Application.isPlaying) return "fora do Play";
    var j = PipaVerse.Jogador.Atual; var p = j.transform.position;
    bool ok = PipaVerse.ChaoMundo.Medir(p, j.transform, out float y);
    var muro = Object.FindFirstObjectByType<PipaVerse.Mundo.MuroInvisivelCidade>();
    var vPe = muro.GetType().GetField("vPe", F).GetValue(muro);
    var seg = vPe.GetType().GetField("seguro", F).GetValue(vPe); var tem = vPe.GetType().GetField("tem", F).GetValue(vPe);
    return $"pos={p} segurando={PipaVerse.Mundo.StreamingSetores.Segurando} medir={ok} yChao={y:0.00} dif={p.y - y:0.00} seguro={seg} tem={tem}";
  } }
