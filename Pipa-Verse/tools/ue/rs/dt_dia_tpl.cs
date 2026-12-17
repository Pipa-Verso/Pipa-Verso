using UnityEngine; using PipaVerse.Diarias;
public static class Script { public static string Run() { RegrasDiarias.DiasTeste = NDIAS; var h = RegrasDiarias.Hoje();
  return $"DiasTeste={RegrasDiarias.DiasTeste} hoje dia-da-semana {RegrasDiarias.DiaDaSemana(h)} tarefa {RegrasDiarias.TarefaDe(h).id}"; } }
