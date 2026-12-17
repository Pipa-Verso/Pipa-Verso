// P02: lê/troca o modo de Play da cidade (PlayCidade.Atual). ARG = "ler" | "SempreSetores" | "Automatico" | "CidadeInteira".
using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var t = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("PipaVerse.EditorTools.Cidade.PlayCidade")).FirstOrDefault(x => x != null);
  if (t == null) return "sem PlayCidade";
  var p = t.GetProperty("Atual"); var antes = p.GetValue(null).ToString(); var arg = "@ARG@";
  if (arg != "ler") p.SetValue(null, System.Enum.Parse(p.PropertyType, arg));
  return "modo antes=" + antes + " agora=" + p.GetValue(null) + " | " + t.GetProperty("Descricao").GetValue(null); } }
