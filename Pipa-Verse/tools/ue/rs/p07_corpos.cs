using UnityEngine; using System.Reflection; using System.Text; using System.Collections.Generic;
// P04_PELE_BRACO_2 (25/11): lista o CORPO base (malha "_6" da pele) de cada criança da molecada com o corpo Genies montado agora.
// Grava medidas/corpos.txt ("nome|corpo|estado|distância ao jogador m" por linha) para o roteiro escolher 2 crianças de cada corpo.
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return null; }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var J = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var mis = G(J, "missao"); var praca = (System.Collections.IList)G(mis, "praca_");
    var sb = new StringBuilder(); var cont = new Dictionary<string, int>();
    foreach (var e in praca) {
      var go = (GameObject)G(e, "go"); var ec = go != null ? go.GetComponent<PipaVerse.EmpinarComoJogador>() : null; if (ec == null) continue;
      var rz = typeof(PipaVerse.EmpinarComoJogador).GetMethod("RaizVisivel", F).Invoke(ec, null) as Transform; if (rz == null) { var agx = go.GetComponent<UnityEngine.AI.NavMeshAgent>(); sb.AppendLine($"{G(e, "nome")}|(corpo não montado)|{((PipaVerse.Pipa)G(e, "kite")).state}|-1|naMalha={(agx != null && agx.isOnNavMesh)}|doPosto=-1"); continue; }
      string corpo = null; foreach (var sk in rz.GetComponentsInChildren<SkinnedMeshRenderer>()) if (sk.sharedMesh != null && !sk.name.StartsWith("WardrobeGear") && sk.sharedMesh.name.Contains("_6")) { corpo = sk.sharedMesh.name; break; }
      if (corpo == null) continue; var k = (PipaVerse.Pipa)G(e, "kite");
      var jog = (PipaVerse.Jogador)G(J, "jogador"); float dj = Vector3.Distance(go.transform.position, jog.Posicao);
      var ag = go.GetComponent<UnityEngine.AI.NavMeshAgent>(); var posto = (Vector3)G(e, "posto");
      sb.AppendLine($"{G(e, "nome")}|{corpo}|{k.state}|{dj.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)}|naMalha={(ag != null && ag.isOnNavMesh)}|doPosto={Vector3.Distance(go.transform.position, posto).ToString("F1", System.Globalization.CultureInfo.InvariantCulture)}"); cont[corpo] = cont.TryGetValue(corpo, out var c) ? c + 1 : 1;
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p07_pipas_fio/medidas/corpos.txt", sb.ToString());
    var r = new StringBuilder(); foreach (var kv in cont) r.Append($"{kv.Key}: {kv.Value}; "); return r.ToString();
  }
}
