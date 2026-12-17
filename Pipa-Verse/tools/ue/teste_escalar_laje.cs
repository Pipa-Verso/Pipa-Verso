// Teste em Play: acha uma parede de laje de 2,4–3,2 m livre (chão plano na frente, topo livre), põe o jogador a
// 1 m dela olhando para a parede, chama TentarEscalar e grava a trajetória até terminar em cima da laje.
var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var m = PipaVerse.Tri.MascaraCenario;
var lista = Newtonsoft.Json.Linq.JArray.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/predios_lista.json"));
var col = UnityEngine.GameObject.Find("Colisao").transform;
UnityEngine.Vector3 pes = default, dir = default; float alt = 0; string qual = null;
foreach (Newtonsoft.Json.Linq.JObject g in lista)
{
    if (qual != null) break;
    foreach (var nt in g["nomes"])
    {
        var t = col.Find((string)nt); if (t == null) continue; var b = t.GetComponent<UnityEngine.BoxCollider>(); if (b == null) continue;
        var bb = b.bounds; float topo = bb.max.y;
        foreach (var n in new[] { UnityEngine.Vector3.forward, UnityEngine.Vector3.back, UnityEngine.Vector3.right, UnityEngine.Vector3.left })
        {
            var face = bb.center + UnityEngine.Vector3.Scale(n, bb.extents); var p = face + n * 1.0f; p.y = topo + 0.5f;
            if (!UnityEngine.Physics.Raycast(p, UnityEngine.Vector3.down, out var hc, 6f, m, UnityEngine.QueryTriggerInteraction.Ignore)) continue;
            float h = topo - hc.point.y; if (h < 2.5f || h > 3.2f) continue;
            if (UnityEngine.Physics.CheckSphere(hc.point + UnityEngine.Vector3.up * 1.0f, 0.45f, m, UnityEngine.QueryTriggerInteraction.Ignore)) continue;
            if (UnityEngine.Physics.CheckBox(face - n * 0.6f + UnityEngine.Vector3.up * (topo + 1.0f), new UnityEngine.Vector3(0.4f, 0.9f, 0.4f), UnityEngine.Quaternion.identity, m, UnityEngine.QueryTriggerInteraction.Ignore)) continue;
            pes = hc.point; dir = -n; alt = h; qual = t.name; break;
        }
        if (qual != null) break;
    }
}
if (qual == null) return "nenhuma parede livre achada";
j.Teleportar(pes + UnityEngine.Vector3.up * 0.02f); j.facing = PipaVerse.Tri.YawDe(dir); j.transform.rotation = PipaVerse.Tri.Rot(j.facing);
var sb = new System.Text.StringBuilder($"parede {qual} altura {alt:F2} pés {pes}\n");
var el = j.GetComponent<PipaVerse.EscaladaLaje>();
System.Collections.IEnumerator Rec()
{
    yield return new UnityEngine.WaitForSeconds(0.5f);
    var metodo = typeof(PipaVerse.Jogador).GetMethod("TentarEscalar", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    bool ok = (bool)metodo.Invoke(j, null);
    sb.AppendLine("TentarEscalar=" + ok + " escaladaLaje.ativo=" + el.Ativo);
    float t0 = UnityEngine.Time.time, ult = -1;
    while (UnityEngine.Time.time - t0 < 6f)
    {
        float t = UnityEngine.Time.time - t0;
        if (t - ult >= 0.25f) { ult = t; sb.AppendLine($"{t:F2} ativo={el.Ativo} clipe={j.PoseClipe} q={j.PoseQuadro:F0} pos={j.Posicao:F2}"); }
        if (t > 1f && !el.Ativo) break;
        yield return null;
    }
    sb.AppendLine("FIM " + j.Posicao.ToString("F2") + " topo esperado " + (pes.y + alt).ToString("F2"));
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_escalar_laje.txt", sb.ToString());
}
j.StartCoroutine(Rec());
return "teste " + qual;
