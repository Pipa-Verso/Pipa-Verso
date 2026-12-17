using UnityEngine; using UnityEngine.AI; using System.Reflection; using System.Text; using System.Collections.Generic;
// P07 (25/11): TESTE em Play do caso "criança FORA da malha de navegação e a < 12 m do gancho": acha um trecho de cabo (ObstaculosPipa)
// a 4–14 m de altura, um ponto SEM malha de navegação (telhado/laje/quintal) a < 12 m (no chão) desse cabo e a ≤ 25 m da criança,
// põe a criança ali (agente desligado e religado = fora da malha, como quem nasceu num lugar sem malha) e prende a pipa dela nesse
// cabo (Enroscar, como o jogo faz quando a linha varre o cabo). Depois disso só o jogo age: ela puxa a MESMA pipa, não pode relançar
// ali (perto do gancho), anda até a malha e até um lugar válido, relança. Arg "Samuel" = "nome". Só mexe na criança de teste.
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return null; }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    if (System.IO.File.Exists("D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA")) return "PARAR_MEMORIA existe";
    string nome = "Samuel";
    var J = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var mis = G(J, "missao"); var praca = (System.Collections.IList)G(mis, "praca_");
    object e = null; foreach (var x in praca) if ((string)G(x, "nome") == nome) { e = x; break; }
    if (e == null) return "criança " + nome + " não achada";
    var go = (GameObject)G(e, "go"); var k = (PipaVerse.Pipa)G(e, "kite"); var bot = (PipaVerse.Rival)G(e, "bot");
    PipaVerse.ObstaculosPipa.Toca(Vector3.zero, Vector3.zero, 0f, out _, out _);
    var tObs = typeof(PipaVerse.ObstaculosPipa); var trechos = (System.Array)tObs.GetField("trechos", F).GetValue(null);
    var tTr = trechos.GetType().GetElementType(); var fa = tTr.GetField("a", F); var fb = tTr.GetField("b", F); var fp = tTr.GetField("poste", F);
    var c0 = go.transform.position;
    // cabos a 4–14 m acima do chão da criança, do mais perto para o mais longe (até 25 m)
    var cabos = new List<(float d, Vector3 p, Vector3 eixo)>();
    for (int i = 0; i < trechos.Length; i++) {
      var tr = trechos.GetValue(i); if ((bool)fp.GetValue(tr)) continue; var a = (Vector3)fa.GetValue(tr); var b = (Vector3)fb.GetValue(tr);
      var ab = b - a; float tt = Mathf.Clamp01(Vector3.Dot(c0 - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude)); var p = a + ab * tt;
      float h = p.y - c0.y; float dh = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(c0.x, c0.z));
      if (h < 4f || h > 14f || dh > 25f) continue; cabos.Add((dh, p, ab.normalized)); }
    cabos.Sort((x, y) => x.d.CompareTo(y.d));
    foreach (var cb in cabos) {
      // ponto sem malha a 3–10 m (no chão) do cabo
      for (float r = 3f; r <= 10f; r += 1.5f) for (int s = 0; s < 16; s++) {
        float ang = s * Mathf.PI / 8f; var q = cb.p + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * r;
        if (!Physics.Raycast(new Vector3(q.x, cb.p.y + 1f, q.z), Vector3.down, out var hc, 30f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
        if (Vector3.Dot(hc.normal, Vector3.up) < 0.85f || cb.p.y - hc.point.y < 3f) continue;
        if (NavMesh.SamplePosition(hc.point, out _, 1.0f, NavMesh.AllAreas)) continue;   // tem malha: não serve
        if (!NavMesh.SamplePosition(hc.point, out var perto, 20f, NavMesh.AllAreas)) continue;   // malha a até 20 m (o caso real: saída por perto)
        var ag = go.GetComponent<NavMeshAgent>(); if (ag != null) ag.enabled = false;
        go.transform.position = hc.point; if (ag != null) ag.enabled = true;
        var mov = (PipaVerse.Demo.PersonagemMovel)G(e, "movel"); mov.Parar();
        if (!k.InWorld) k.Lancar(bot.hand);
        k.position = cb.p + Vector3.down * 2f;
        typeof(PipaVerse.Pipa).GetMethod("Enroscar", F).Invoke(k, new object[] { cb.p, cb.eixo, true });
        float dg = Vector2.Distance(new Vector2(hc.point.x, hc.point.z), new Vector2(cb.p.x, cb.p.z));
        return $"{nome}: posta FORA da malha em {hc.point:F1} (agente na malha={(ag != null && ag.isOnNavMesh)}; malha mais perto a {Vector3.Distance(hc.point, perto.position):F1} m), a {dg:F1} m (no chão) do gancho {cb.p:F1}; enroscou={k.UltimaEnroscada != null} pipa_id={k.GetHashCode()}";
      }
    }
    return nome + ": nenhum ponto sem malha perto de cabo a 25 m";
  }
}
