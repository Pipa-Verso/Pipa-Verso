// Estado das diárias no Play: dia, tarefa, Dona Cida, objetos da tarefa e distâncias ao jogador.
using System.Linq; using System.Reflection; using UnityEngine; using PipaVerse; using PipaVerse.Demo; using PipaVerse.Diarias;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var est = (EstadoDemo)typeof(Jogo).GetField("estado", F).GetValue(j); var D = est.diarias;
  var jog = Object.FindFirstObjectByType<Jogador>(); var pj = jog.transform.position;
  var cida = (Component)typeof(Jogo).GetField("donaCida", F).GetValue(j);
  var objs = (System.Collections.IList)typeof(Jogo).GetField("objetosDiaria", F).GetValue(j);
  string s = $"dia {RegrasDiarias.DiaDaSemana(D.dia)} tarefa {RegrasDiarias.TarefaDe(D.dia).id} aceita {D.aceita} feita {D.feita} entregue {D.entregue} estágio {D.estagio} cortes {D.cortes} | montada '{typeof(Jogo).GetField("tarefaMontada", F).GetValue(j)}' | jogador {pj:F1}";
  s += cida ? $" | Dona Cida {(cida.gameObject.activeInHierarchy ? "ativa" : "INATIVA")} {cida.transform.position:F1} a {Vector3.Distance(cida.transform.position, pj):F1} m" : " | sem Dona Cida";
  foreach (GameObject o in objs) if (o) s += $" | {o.name} {o.transform.position:F1} a {Vector3.Distance(o.transform.position, pj):F1} m";
  foreach (var n in new[] { "antonio", "lucas", "caoCida", "gatoCida", "bikeCida" }) { var c = (Component)typeof(Jogo).GetField(n, F).GetValue(j); if (c) s += $" | {n} {c.transform.position:F1} a {Vector3.Distance(c.transform.position, pj):F1} m"; }
  s += " | interativos: " + string.Join(", ", Interativo.Todos.Where(i => i && i.ativo && (i.name.Contains("diaria") || i.name.Contains("cida"))).Select(i => $"{i.name}@{Vector3.Distance(i.transform.position, pj):F1}m"));
  s += " | objetivo HUD: " + (typeof(Jogo).GetField("hud", F).GetValue(j) as Component)?.name;
  return s; } }
