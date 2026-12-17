// T11 SÓ LEITURA: distância das partes do Predio_Loja_Materiais ao eixo novo do T7 (por faixa de altura)
using UnityEngine; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
  var J = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T7_rua_curva/saida/eixo_novo.json"));
  var P = ((JArray)J["C"]).Select(q => new Vector2((float)q[0], (float)q[1])).ToList();
  float Dist(Vector2 q) { float bd = 1e9f; for (int i = 1; i < P.Count; i++) { var ab = P[i] - P[i - 1]; float t = Mathf.Clamp01(Vector2.Dot(q - P[i - 1], ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f)); bd = Mathf.Min(bd, (P[i - 1] + ab * t - q).magnitude); } return bd; }
  var go = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Predio_Loja_Materiais"); var sb = new System.Text.StringBuilder();
  foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) { float md = 1e9f, yb = 0; var V = mf.sharedMesh.vertices;
    foreach (var v in V) { var w = mf.transform.TransformPoint(v); var d = Dist(new Vector2(w.x, w.z)); if (d < md) { md = d; yb = w.y; } }
    sb.Append($"{mf.name} {md:F2}m y{yb:F1}; "); }
  return sb.ToString(); } }
