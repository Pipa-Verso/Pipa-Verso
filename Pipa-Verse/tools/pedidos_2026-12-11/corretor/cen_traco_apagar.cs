// Pedido 11/12 item 9 (img07): APAGAR o traço branco solto no fundo do T do Centro (x≈277, z≈482), em Sinalizacao_branca.
// Só o componente conexo (peça de pintura) que contém o ponto ARG = "x,z" é tirado; o resto da sinalização fica igual.
// A malha nova vai para Cenario/ReeloCity/Recortes/Sinalizacao_branca_2026-12-11.asset (visual; o objeto não tem colisor).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization;
public static class Script { public static string Run() {
  var a = "@ARG@".Split(';'); bool ap = a[0] == "APLICAR"; var pts = a.Skip(1).Select(s => s.Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray()).ToList();
  var g = GameObject.Find("ReeloCityBairros/MalhaViaria/Sinalizacao_branca"); var mf = g.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var W = g.transform.localToWorldMatrix; var v = m.vertices;
  int n = v.Length; var p = Enumerable.Range(0, n).ToArray(); System.Func<int, int> F = null; F = x => p[x] == x ? x : (p[x] = F(p[x]));
  var key = new Dictionary<string, int>(); for (int i = 0; i < n; i++) { var k = $"{v[i].x:F3},{v[i].y:F3},{v[i].z:F3}"; if (key.TryGetValue(k, out int j)) p[F(i)] = F(j); else key[k] = i; }
  var subs = Enumerable.Range(0, m.subMeshCount).Select(s => m.GetTriangles(s)).ToList(); foreach (var t in subs) for (int i = 0; i < t.Length; i += 3) { p[F(t[i + 1])] = F(t[i]); p[F(t[i + 2])] = F(t[i]); }
  var tirar = new HashSet<int>(); var info = new List<string>();
  foreach (var q in pts) { var P = new Vector2(q[0], q[1]);
    foreach (var t in subs) for (int i = 0; i < t.Length; i += 3) { Vector3 A = W.MultiplyPoint3x4(v[t[i]]), B = W.MultiplyPoint3x4(v[t[i + 1]]), C = W.MultiplyPoint3x4(v[t[i + 2]]);
      Vector2 a2 = new Vector2(A.x, A.z), b2 = new Vector2(B.x, B.z), c2 = new Vector2(C.x, C.z); float d = (b2.y - c2.y) * (a2.x - c2.x) + (c2.x - b2.x) * (a2.y - c2.y); if (Mathf.Abs(d) < 1e-9f) continue;
      float l1 = ((b2.y - c2.y) * (P.x - c2.x) + (c2.x - b2.x) * (P.y - c2.y)) / d, l2 = ((c2.y - a2.y) * (P.x - c2.x) + (a2.x - c2.x) * (P.y - c2.y)) / d; if (l1 < 0 || l2 < 0 || l1 + l2 > 1) continue; tirar.Add(F(t[i])); } }
  foreach (var r in tirar) { var ps = Enumerable.Range(0, n).Where(i => F(i) == r).Select(i => W.MultiplyPoint3x4(v[i])).ToList(); var b = new Bounds(ps[0], Vector3.zero); foreach (var x in ps) b.Encapsulate(x); info.Add($"peça centro ({b.center.x:F2},{b.center.z:F2}) tamanho {b.size.x:F2}x{b.size.z:F2} m"); }
  if (!ap) return $"peças a tirar: {tirar.Count}: " + string.Join("; ", info);
  var nm = Object.Instantiate(m); nm.name = m.name + "_item9";
  for (int s = 0; s < subs.Count; s++) { var t = subs[s]; var l = new List<int>(); for (int i = 0; i < t.Length; i += 3) if (!tirar.Contains(F(t[i]))) { l.Add(t[i]); l.Add(t[i + 1]); l.Add(t[i + 2]); } nm.SetTriangles(l, s); }
  nm.RecalculateBounds(); string arq = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Sinalizacao_branca_2026-12-11.asset"; AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(nm, arq); AssetDatabase.SaveAssets();
  Undo.RecordObject(mf, "item9"); mf.sharedMesh = nm; UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  return "APLICADO: " + string.Join("; ", info) + " -> " + arq; } }
