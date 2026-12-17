// o12b: lê a média (ms por quadro) dos gravadores ligados pelo o12b_prof_ini.cs
using System.Collections.Generic; using Unity.Profiling; using UnityEngine;
public static class Script { public static string Run() {
  var recs = System.AppDomain.CurrentDomain.GetData("o12b_rec") as List<ProfilerRecorder>; var nomes = System.AppDomain.CurrentDomain.GetData("o12b_nomes") as List<string>;
  if (recs == null) return "sem gravadores";
  var sb = new System.Text.StringBuilder(); var amostras = new List<ProfilerRecorderSample>();
  for (int i = 0; i < recs.Count; i++) { var r = recs[i]; if (!r.Valid || r.Count == 0) continue; amostras.Clear(); r.CopyTo(amostras);
    double s = 0, mx = 0; foreach (var a in amostras) { s += a.Value; if (a.Value > mx) mx = a.Value; }
    double med = s / amostras.Count; if (med <= 0) continue;
    string un = r.UnitType == ProfilerMarkerDataUnit.TimeNanoseconds ? "ms" : r.UnitType.ToString();
    double f = r.UnitType == ProfilerMarkerDataUnit.TimeNanoseconds ? 1e-6 : 1;
    sb.Append($"{nomes[i]}: média {med * f:F3} {un} máx {mx * f:F3} ({amostras.Count} q)\n"); }
  return sb.ToString(); } }
