using UnityEngine; using UnityEngine.AI; using System.Reflection; using System.Text;
// P07 (25/11, laço): TESTE em Play — põe a criança "nome" no lugar onde o laço do Arthur aconteceu: na malha de navegação, a
// "dist" m do gancho (x,y,z) contra o vento (a linha dela sobe por cima do fio), longe do posto, com a pipa guardada; o Rival
// relança sozinho. Antes da correção ela prendia no mesmo gancho a cada ~10 s; depois, ela tem de andar para o posto/lugar novo
// e só relançar de lá. Arg "Arthur|-9.9,13,5|6" = "nome|x,y,z|dist". Só mexe na criança de teste (Warp do agente = arrumar o teste, não o jogo).
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return null; }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var a = "Arthur|-9.9,13,5|6".Split('|'); var ci = System.Globalization.CultureInfo.InvariantCulture; var p = a[1].Split(',');
    var gancho = new Vector3(float.Parse(p[0], ci), float.Parse(p[1], ci), float.Parse(p[2], ci)); float dist = float.Parse(a[2], ci);
    var J = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var mis = G(J, "missao"); var praca = (System.Collections.IList)G(mis, "praca_");
    object e = null; foreach (var x in praca) if ((string)G(x, "nome") == a[0]) { e = x; break; }
    if (e == null) return "criança " + a[0] + " não achada";
    var go = (GameObject)G(e, "go"); var k = (PipaVerse.Pipa)G(e, "kite"); var bot = (PipaVerse.Rival)G(e, "bot"); var movel = (PipaVerse.Demo.PersonagemMovel)G(e, "movel");
    var vento = (PipaVerse.Vento)G(mis, "vento"); var aFavor = vento.DirecaoBase(); aFavor.y = 0f; aFavor.Normalize();
    var alvo = gancho - aFavor * dist; alvo.y = gancho.y - 13f;
    if (!NavMesh.SamplePosition(alvo, out var hit, 8f, NavMesh.AllAreas)) return "sem malha de navegação perto de " + alvo.ToString("F1");
    var ag = go.GetComponent<NavMeshAgent>(); if (ag != null && ag.isOnNavMesh) ag.Warp(hit.position); else go.transform.position = hit.position;
    movel.Parar(); if (k.InWorld) k.Guardar();
    var posto = (Vector3)G(e, "posto");
    return $"{a[0]} posto em {posto:F1}; posta em {hit.position:F1}, a {Vector2.Distance(new Vector2(hit.position.x, hit.position.z), new Vector2(gancho.x, gancho.z)):F1} m do gancho (chão) e {Vector3.Distance(hit.position, posto):F1} m do posto; pipa {k.state}; Rival Enroscos={bot.Enroscos} Soltas={bot.Soltas}";
  }
}
