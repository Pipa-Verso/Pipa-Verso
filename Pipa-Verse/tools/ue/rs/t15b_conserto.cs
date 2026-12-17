// T15 (21/10 noite): SÓ LEITURA — ponto oficina_conserto do roteiro e a pipa da bancada/consertada na cena, se houver
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Reflection;
public static class Script { public static string Run() {
  var l = new List<string>();
  var tipo = System.AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return new System.Type[0]; } }).FirstOrDefault(t => t.FullName == "PipaVerse.Jogo");
  var jogo = tipo != null ? Object.FindFirstObjectByType(tipo) : null;
  l.Add("jogo=" + (jogo != null));
  if (jogo != null) {
    var m = tipo.GetMethod("P", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
    if (m != null) { try { l.Add("P=" + ((Vector3)m.Invoke(m.IsStatic ? null : jogo, new object[] { "oficina_conserto" })).ToString("F4")); } catch (System.Exception e) { l.Add("erro " + e.InnerException?.Message); } }
    else l.Add("sem metodo P");
  }
  var g = GameObject.Find("oficina_conserto"); if (g != null) l.Add("GO oficina_conserto=" + g.transform.position.ToString("F4"));
  return string.Join("\n", l); } }
