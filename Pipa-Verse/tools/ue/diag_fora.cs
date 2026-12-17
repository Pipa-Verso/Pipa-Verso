var fora = new System.Collections.Generic.HashSet<int>{3,4,14,17,29,35,38,42,43,47,60,67,68,74,76,83,84,90,93,104,126,128,131,132};
var lista = Newtonsoft.Json.Linq.JArray.Parse(System.IO.File.ReadAllText("../tools/predios_lista.json"));
var colisao = UnityEngine.GameObject.Find("Colisao").transform;
var tipo = System.Type.GetType("PipaVerse.Editor.EscadasMaoPlanejar, Assembly-CSharp-Editor");
var ver = tipo.GetMethod("Verificar", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
var sb = new System.Text.StringBuilder();
bool costas = UnityEngine.Physics.queriesHitBackfaces; UnityEngine.Physics.queriesHitBackfaces = true;
foreach (Newtonsoft.Json.Linq.JObject p in lista)
{
    int gid = (int)p["id"]; if (!fora.Contains(gid)) continue;
    float topo = (float)p["topo"];
    var nomes = new System.Collections.Generic.List<string>(); foreach (var x in p["nomes"]) nomes.Add((string)x);
    var proprios = new System.Collections.Generic.HashSet<string>(nomes);
    var mot = new System.Collections.Generic.Dictionary<string,int>();
    string telhaCentro = "";
    foreach (var nome in nomes)
    {
        var t = colisao.Find(nome); if (t == null) { mot["sem colisor " + nome] = 1; continue; }
        var b = t.GetComponent<UnityEngine.BoxCollider>(); if (b == null) { mot["nao box"] = 1; continue; }
        var s = UnityEngine.Vector3.Scale(b.size, t.lossyScale); s = new UnityEngine.Vector3(UnityEngine.Mathf.Abs(s.x), UnityEngine.Mathf.Abs(s.y), UnityEngine.Mathf.Abs(s.z));
        var c = t.TransformPoint(b.center); float topoCaixa = c.y + s.y / 2;
        if (UnityEngine.Physics.Raycast(new UnityEngine.Vector3(c.x, topo + 3f, c.z), UnityEngine.Vector3.down, out var hc, 5f, 1 << 12, UnityEngine.QueryTriggerInteraction.Ignore)) telhaCentro += hc.collider.name + "@" + hc.point.y.ToString("F2") + " ";
        if (UnityEngine.Mathf.Abs(topoCaixa - topo) > 0.35f) { mot["bloco abaixo"] = mot.TryGetValue("bloco abaixo", out var v0) ? v0 + 1 : 1; continue; }
        UnityEngine.Vector3 R = new UnityEngine.Vector3(t.right.x, 0, t.right.z).normalized, Fw = new UnityEngine.Vector3(t.forward.x, 0, t.forward.z).normalized;
        foreach (var n in new[] { R, -R, Fw, -Fw })
        {
            var tg = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, n).normalized;
            float meiaN = UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(n, R)) > 0.5f ? s.x / 2 : s.z / 2;
            float meiaT = UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(tg, R)) > 0.5f ? s.x / 2 : s.z / 2;
            var face = new UnityEngine.Vector3(c.x, 0, c.z) + n * meiaN;
            for (float a = -meiaT + 0.45f; a <= meiaT - 0.45f; a += 0.3f)
            {
                var args = new object[] { face + tg * a, n, tg, topo, proprios, 0f, 0f };
                var m = (string)ver.Invoke(null, args) ?? "OK";
                mot[m] = mot.TryGetValue(m, out var v) ? v + 1 : 1;
            }
        }
    }
    sb.Append($"G{gid} topo={topo:F1} alt={(float)p["altura"]:F1} [{string.Join(",", nomes)}] centro: {telhaCentro}\n   ");
    foreach (var kv in mot) sb.Append($"{kv.Value} {kv.Key}; ");
    sb.Append("\n");
}
UnityEngine.Physics.queriesHitBackfaces = costas;
System.IO.File.WriteAllText("../tools/ue/log_fora.txt", sb.ToString());
return "ok";
