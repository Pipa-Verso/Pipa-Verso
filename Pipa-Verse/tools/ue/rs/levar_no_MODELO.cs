// 16/10/2026: em Play, leva o jogador para perto do nó NO_ID da rede de trânsito, num ponto FORA da pista (≥ 5 m de qualquer faixa/
// conversão), virado para o nó — a câmera segue e o cruzamento fica com a simulação completa. Não grava save nem cena.
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  int id = NO_ID;
  var tr = PipaVerse.TrafegoCidade.Instancia; if (tr == null) return "sem TrafegoCidade";
  var cs = tr.conexoes.Where(c => c.no == id).ToList(); if (cs.Count == 0) return "nó sem conversões";
  var centro = cs.Select(c => c.Ponto(c.L * 0.5f)).Aggregate(Vector3.zero, (a, b) => a + b) / cs.Count;
  float raio = cs.Max(c => (c.Ponto(0f) - centro).magnitude);
  var pontos = tr.faixas.Concat(tr.conexoes).Where(t => (t.Ponto(t.L * 0.5f) - centro).sqrMagnitude < 150f * 150f).SelectMany(t => t.p).ToArray();
  int mask = ~((1 << 8) | (1 << 9) | (1 << 13));
  for (float r = raio + 6f; r < raio + 40f; r += 3f)
    for (int k = 0; k < 24; k++)
    {
      float a = k * Mathf.PI * 2f / 24f; var p = centro + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
      float d2 = float.MaxValue; foreach (var q in pontos) { var dq = q - p; dq.y = 0f; d2 = Mathf.Min(d2, dq.sqrMagnitude); }
      if (d2 < 5f * 5f) continue;
      if (!Physics.Raycast(p + Vector3.up * 60f, Vector3.down, out var h, 120f, mask, QueryTriggerInteraction.Ignore) || h.normal.y < 0.8f || h.collider.attachedRigidbody != null) continue;
      if (Mathf.Abs(h.point.y - centro.y) > 6f) continue;
      var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem Jogador";
      var cc = j.GetComponent<CharacterController>(); bool on = cc != null && cc.enabled; if (cc) cc.enabled = false;
      var olhar = centro - h.point; olhar.y = 0f;
      j.transform.SetPositionAndRotation(h.point, Quaternion.LookRotation(olhar.normalized)); if (cc) cc.enabled = on;
      return $"nó {id} centro {centro.x:0},{centro.z:0} raio {raio:0} · jogador em {h.point.x:0},{h.point.y:0.0},{h.point.z:0} ({Mathf.Sqrt(d2):0.0} m da pista mais perto, chão {h.collider.name})";
    }
  return $"nó {id}: não achei ponto fora da pista em volta (centro {centro.x:0},{centro.z:0})";
} }
