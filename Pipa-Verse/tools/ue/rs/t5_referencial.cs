using UnityEngine; using System.Text;
public static class Script { public static string Run() {
  var man = Resources.Load<GameObject>("CarretelManivela/carretel_manivela").GetComponent<MeshFilter>().sharedMesh.vertices;
  var seg = Resources.Load<GameObject>("Lojas/segurar_carretel_na_mao").GetComponent<MeshFilter>().sharedMesh.vertices;
  Vector3 a = Vector3.zero; int na = 0; foreach (var v in man) if (v.x < -0.075f) { a += v; na++; }
  Vector3 b = Vector3.zero; int nb = 0; foreach (var v in seg) if (v.y > 0.049f + 0.075f / 0.879f) { b += v; nb++; }
  a /= Mathf.Max(1, na); b /= Mathf.Max(1, nb);
  // eixo X do manivela → -Y do segurar; a direção do puxador (perpendicular) dá a rotação em volta do eixo
  var pa = new Vector3(0, a.y, a.z).normalized; var pb = new Vector3(b.x, 0, b.z).normalized;
  var R = Quaternion.LookRotation(pb, Vector3.down) * Quaternion.Inverse(Quaternion.LookRotation(pa, Vector3.right));
  // confere: erro máximo levando cada vértice do manivela ao segurar e procurando o mais perto (amostra)
  var bm = new Bounds(R * man[0] / 0.879f, Vector3.zero); foreach (var v in man) bm.Encapsulate(R * v / 0.879f);
  var bs = new Bounds(seg[0], Vector3.zero); foreach (var v in seg) bs.Encapsulate(v);
  var off = bs.center - bm.center;
  float pior = 0; for (int i = 0; i < man.Length; i += 37) { var q = R * man[i] / 0.879f + off; float d = 9; foreach (var s in seg) d = Mathf.Min(d, (s - q).sqrMagnitude); pior = Mathf.Max(pior, Mathf.Sqrt(d)); }
  return $"a={a:F4} n={na} b={b:F4} n={nb} R={R.eulerAngles:F2} q={R.x:F5},{R.y:F5},{R.z:F5},{R.w:F5} off={off:F5} bm={bm.size:F4} bs={bs.size:F4} erroMax={pior * 1000:F2}mm(local seg)"; } }
