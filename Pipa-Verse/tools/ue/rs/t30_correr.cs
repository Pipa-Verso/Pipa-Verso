// 29/10 T30 (Play): jogador CORRE contra a parede/objeto e volta. @ARG@ = "NOME;x;y;z;dx;dz" : põe o jogador em (x,y,z), corre 3 s na direção (dx,dz)
// (Jogo.DirTeste + CorrerTeste) e depois 1,5 s de volta. Grava o trajeto: avanço máximo, se passou do plano da parede (dist > alvo), se saiu de volta (não preso).
using UnityEngine; using UnityEditor; using System.Text;
public static class Script {
  static Vector3 p0, dir; static double t0; static string nome; static StringBuilder sb; static float maxAv; static int fase;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var a = "@ARG@".Split(';'); var I = System.Globalization.CultureInfo.InvariantCulture; nome = a[0];
    var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); p0 = new Vector3(float.Parse(a[1], I), float.Parse(a[2], I), float.Parse(a[3], I));
    dir = new Vector3(float.Parse(a[4], I), 0, float.Parse(a[5], I)).normalized; jog.Teleportar(p0);
    sb = new StringBuilder(); maxAv = 0; fase = 0; t0 = EditorApplication.timeSinceStartup + 2.5;
    EditorApplication.update -= Passo; EditorApplication.update += Passo; return "correndo " + nome;
  }
  static void Passo() {
    if (!Application.isPlaying) { EditorApplication.update -= Passo; PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false; return; }
    var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var p = jog.transform.position; double t = EditorApplication.timeSinceStartup - t0;
    if (t < 0) return;
    float av = Vector3.Dot(p - p0, dir); maxAv = Mathf.Max(maxAv, av);
    if (t < 3.0) { PipaVerse.Jogo.DirTeste = dir; PipaVerse.Jogo.CorrerTeste = true; }
    else if (t < 4.5) { if (fase == 0) { fase = 1; sb.AppendLine($"bateu: avanço {av:F2} m (máx {maxAv:F2}) pos=({p.x:F2};{p.y:F2};{p.z:F2})"); var cc = jog.GetComponent<CharacterController>(); var vz = Physics.OverlapCapsule(p + Vector3.up * 0.3f + dir * 0.1f, p + Vector3.up * 1.6f + dir * 0.1f, 0.40f, ~0, QueryTriggerInteraction.Ignore); sb.AppendLine("encostado em: " + string.Join(", ", System.Linq.Enumerable.Select(System.Linq.Enumerable.Where(vz, c => c.gameObject != jog.gameObject && !c.transform.IsChildOf(jog.transform)), c => c.name + "(L" + c.gameObject.layer + ")"))); sb.AppendLine($"cc raio={(cc ? cc.radius : -1):F2} camada_jogador={jog.gameObject.layer}"); } PipaVerse.Jogo.DirTeste = -dir; PipaVerse.Jogo.CorrerTeste = true; }
    else { PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false; EditorApplication.update -= Passo;
      sb.AppendLine($"voltou: avanço final {av:F2} m pos=({p.x:F2};{p.y:F2};{p.z:F2})");
      System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/correr_" + nome + ".txt", sb.ToString()); }
  }
}
