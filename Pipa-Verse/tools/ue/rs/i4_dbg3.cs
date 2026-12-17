using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  var mo = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).First(m => m.name == "Morador sentado");
  var c = mo.props.First(p => p != null && p.prop == "banquinho"); var pes = mo.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>();
  var prov = typeof(PipaVerse.Morador).GetMethod("ElevacaoProvisoria", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(mo, new object[] { c, pes });
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  return $"topo {c.topoAssento:F3} prov {prov} elevSuave {typeof(PipaVerse.Morador).GetField("elevSuave", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(mo)} tela {typeof(PipaVerse.Jogo).GetField("tela", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(j)} cam {Camera.main.transform.position:F1} anim {mo.model.Animacao} t {Time.time:F1}"; } }
