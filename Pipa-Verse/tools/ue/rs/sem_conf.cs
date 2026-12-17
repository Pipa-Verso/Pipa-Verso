using UnityEngine; using System.Reflection; using System.Linq;
public static class Script { public static string Run() {
  var sem = PipaVerse.Semaforos.Instancia; int ok = 0, n = 0;
  // pala (parte mais à frente da caixa) do lado de quem chega: a pala fica mais longe do cruzamento que a coluna
  foreach (var t in GameObject.Find("TrafegoCidade").transform.Cast<Transform>().Where(t => t.name.StartsWith("Semaforo_"))) {
    var cx = t.GetComponentsInChildren<Renderer>().First(r => r.name.Contains("Caixa")).bounds;
    var col = t.GetComponentsInChildren<Renderer>().First(r => r.name.Contains("Coluna")).bounds.center;
    var c = sem.cruzamentos.OrderBy(z => Vector3.Distance(z.c, t.position)).First().c;
    var fora = (t.position - c); fora.y = 0; fora.Normalize();
    var pala = cx.center - col; pala.y = 0; n++; if (Vector3.Dot(pala, fora) > 0) ok++;
  }
  // foto do ponto de vista de quem chega
  var cz = sem.cruzamentos.OrderBy(c => Vector3.Distance(c.c, new Vector3(340, 0, 330))).First();
  var jg = GameObject.Find("Jogador"); var cc = jg.GetComponent<CharacterController>();
  var chegando = -cz.dir[0]; var dir = new Vector3(chegando.z, 0, -chegando.x);
  var p = cz.c + cz.dir[0] * (cz.r + 16f) + dir * 2.5f; p.y = cz.c.y + 0.3f;
  if (cc) cc.enabled = false; jg.transform.position = p; if (cc) cc.enabled = true;
  var jogo = Object.FindFirstObjectByType(System.Type.GetType("PipaVerse.Jogo, Assembly-CSharp"));
  var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo); var rt = rig.GetType();
  var d2 = cz.c - p; rt.GetField("yaw").SetValue(rig, Mathf.Atan2(d2.x, -d2.z)); rt.GetField("pitch").SetValue(rig, 0.05f); rt.GetField("distancia").SetValue(rig, 2.5f);
  return $"semáforos com a pala do lado de quem chega: {ok} de {n}";
} }
