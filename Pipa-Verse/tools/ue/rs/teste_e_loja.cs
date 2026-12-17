// 20/10/2026 (Eduardo: "quando aperto E perto de um estabelecimento o avatar fica travado no lugar"). ARG:
//  listar        — interativos ativos perto do jogador (nome, distância, alcance)
//  ir NOME       — põe o jogador a 1,5 m do interativo cujo nome contém NOME
//  e             — faz exatamente o que o E faz agora (Jogo.DemoDepoisDaEntrada com interact=true)
//  andar         — segura W por 2 s (Jogo.DirTeste) e diz quanto andou; mostra congelado/tela/skate/bike/loja
using UnityEngine; using UnityEditor; using System.Reflection; using System.Linq;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  static object G(object o, string n) => o.GetType().GetField(n, F)?.GetValue(o);
  static Vector3 p0; static double fim;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)G(j, "jogador");
    if (ARG == "listar") return string.Join(" | ", PipaVerse.Demo.Interativo.Todos.Where(i => i != null && i.ativo).Select(i => (i, d: Vector3.Distance(i.transform.position, jog.Posicao))).OrderBy(x => x.d).Take(12).Select(x => $"{x.i.name} {x.d:F1}m/{x.i.alcance}"));
    if (ARG.StartsWith("ir ")) { var nome = ARG.Substring(3); var it = PipaVerse.Demo.Interativo.Todos.FirstOrDefault(i => i != null && i.name.Contains(nome)); if (it == null) return "não achei " + nome;
      var dir = (jog.Posicao - it.transform.position); dir.y = 0; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.back;
      var alvo = it.transform.position + dir * 1.5f; if (Physics.Raycast(alvo + Vector3.up * 3f, Vector3.down, out var h, 10f)) alvo.y = h.point.y + 0.05f; jog.Teleportar(alvo); return $"jogador perto de {it.name} ({it.rotulo})"; }
    if (ARG == "e") { var ent = G(j, "entrada"); var acoes = G(ent, "acoes"); acoes.GetType().GetField("interact").SetValue(acoes, true);
      typeof(PipaVerse.Jogo).GetMethod("DemoDepoisDaEntrada", F).Invoke(j, null); acoes.GetType().GetField("interact").SetValue(acoes, false); return "E acionado"; }
    if (ARG.StartsWith("pos ")) { var a = ARG.Substring(4).Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture; jog.Teleportar(new Vector3(float.Parse(a[0], ci), float.Parse(a[1], ci), float.Parse(a[2], ci))); return "jogador em " + jog.Posicao; }
    if (ARG == "andar") { p0 = jog.transform.position; PipaVerse.Jogo.DirTeste = ARG == "andar" ? -jog.transform.forward : jog.transform.forward; fim = EditorApplication.timeSinceStartup + 2; EditorApplication.update -= Fim; EditorApplication.update += Fim; return "andando 2 s"; }
    var sk = jog.GetComponent<PipaVerse.Skate>(); var pd = jog.GetComponent<PipaVerse.Pedalar>();
    var hud = G(j, "hud"); var pr = hud != null ? hud.GetType().GetField("promptTexto", F) ?? hud.GetType().GetField("prompt", F) : null; var ptxt = pr != null ? (pr.GetValue(hud) as UnityEngine.UI.Text)?.text : "?";
    return $"prompt='{ptxt}' esporte={G(j, "EsporteControla")} congelado={jog.congelado} poseFixa={jog.poseFixa} tela={G(j, "tela")} skate={(sk && sk.Ativo)} bike={(pd && pd.Ativo)} loja={G(j, "interiorAtual")} transicao={G(j, "emTransicao")} dialogo={((PipaVerse.Demo.Dialogo)G(j, "dialogo")).Ativo} pos={jog.Posicao}";
  }
  static void Fim() { if (Application.isPlaying && EditorApplication.timeSinceStartup < fim) return; EditorApplication.update -= Fim; PipaVerse.Jogo.DirTeste = null;
    var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/otimiza/andar.txt", $"andou {Vector3.Distance(p0, jog.transform.position):F2} m em 2 s"); }
}
