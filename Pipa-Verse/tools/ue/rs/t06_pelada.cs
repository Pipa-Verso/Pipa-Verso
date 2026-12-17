// 06/12 teste item 3 (sem gravar): leva o jogador ao centro de cada campinho com pelada (o log [Pelada] diz se o painel abriu)
using UnityEngine; using System.Reflection; using System.Linq;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  public static string Run() { if (!Application.isPlaying) return "fora do Play";
    var ps = Object.FindObjectsByType<PipaVerse.FutebolPES.PeladaPES>(FindObjectsSortMode.None); if (ps.Length == 0) return "nenhuma pelada";
    var p = ps[0]; var t = p.transform; var c = (Vector3)p.GetType().GetField("centro", F).GetValue(p); var j = PipaVerse.Jogador.Atual; j.Teleportar(c + Vector3.up * 0.3f);
    return $"{ps.Length} peladas; jogador no campo {c} ok={p.GetType().GetProperty("CampoOk", F)?.GetValue(p)}; jogando={p.GetType().GetProperty("Jogando", F)?.GetValue(p)} painel={p.GetType().GetField("painelAberto", F)?.GetValue(p)}";
  } }
