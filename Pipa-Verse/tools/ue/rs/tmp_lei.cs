using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var jog = PipaVerse.Jogador.Atual.transform.position;
  var ps = Object.FindObjectsByType<PipaVerse.Avatares.PesNoChaoNpc>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Empinador_") && (x.transform.position - jog).magnitude < 40f).ToList();
  var bf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
  var f = typeof(PipaVerse.Avatares.PesNoChaoNpc).GetField("folgaPeMalha", bf);
  return $"soltas pela lei (todos) = {PipaVerse.Avatares.PesNoChaoNpc.TravaSoltasPelaLei} | folga sem medida agora: " + string.Join(", ", ps.Select(p => { var a = (float[])f.GetValue(p); return p.name.Substring(10) + (a[0] == float.MaxValue ? " E?" : "") + (a[1] == float.MaxValue ? " D?" : ""); }));
} }
