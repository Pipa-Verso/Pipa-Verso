var col = UnityEngine.GameObject.Find("Colisao");
var ferro = new System.Collections.Generic.HashSet<string>(); var laje = new System.Collections.Generic.HashSet<string>();
foreach (var l in System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/escadas_ferro_plano.json").Split('"')) if (l.StartsWith("Cuboid_")) ferro.Add(l);
foreach (var l in System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/escadas_laje_plano.json").Split('"')) if (l.StartsWith("Cuboid_")) laje.Add(l);
int[] faixa = new int[6]; int[] comEsc = new int[6]; var sb = new System.Text.StringBuilder();
string[] nomes = { "2,5-4 m", "4-6 m", "6-9 m", "9-14 m", "14-25 m", ">25 m" };
foreach (UnityEngine.Transform t in col.transform)
{
    var b = t.GetComponent<UnityEngine.BoxCollider>(); if (b == null) continue;
    var s = UnityEngine.Vector3.Scale(b.size, t.lossyScale); s = new UnityEngine.Vector3(UnityEngine.Mathf.Abs(s.x), UnityEngine.Mathf.Abs(s.y), UnityEngine.Mathf.Abs(s.z));
    var c = t.TransformPoint(b.center); float topo = c.y + s.y / 2f;
    // chão sob o centro do prédio, fora dele: raio para baixo a partir de um ponto ao lado
    if (s.y < 2.5f || UnityEngine.Mathf.Min(s.x, s.z) < 3f || UnityEngine.Mathf.Max(s.x, s.z) > 40f) continue;
    float h = s.y; int k = h < 4 ? 0 : h < 6 ? 1 : h < 9 ? 2 : h < 14 ? 3 : h < 25 ? 4 : 5;
    faixa[k]++; if (ferro.Contains(t.name) || laje.Contains(t.name)) comEsc[k]++;
}
for (int i = 0; i < 6; i++) sb.Append(nomes[i] + ": " + faixa[i] + " prédios, " + comEsc[i] + " com escada | ");
return sb.ToString();
