using UnityEngine; using System.Globalization;
// P04_PELE_BRACO_2 (25/11): põe CarretelNaMao.AjustePegadaNpc (unidades locais do piv) no Play — "x|y|z" (o "PEGADA" medido no p07_medir).
public static class Script { public static string Run() {
  var t = System.Type.GetType("PipaVerse.CarretelNaMao, Assembly-CSharp"); var f = t?.GetField("AjustePegadaNpc"); if (f == null) return "AjustePegadaNpc não existe (aplicar11 não compilou?)";
  var a = "0.00010|0.00040|0.00000".Split('|'); var ci = CultureInfo.InvariantCulture;
  f.SetValue(null, new Vector3(float.Parse(a[0], ci), float.Parse(a[1], ci), float.Parse(a[2], ci))); return "AjustePegadaNpc=" + ((Vector3)f.GetValue(null)).ToString("F4");
} }
