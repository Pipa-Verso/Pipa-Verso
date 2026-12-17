// Teste em Play do trânsito (07/10/2026): amostra todos os veículos; acumula (entre chamadas) fora do asfalto, colisões, parados.
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
    if (!Application.isPlaying) return "não está em Play";
    var est = System.AppDomain.CurrentDomain.GetData("teste_traf") as Dictionary<string, float> ?? new Dictionary<string, float>();
    var parado = System.AppDomain.CurrentDomain.GetData("teste_parado") as Dictionary<int, float> ?? new Dictionary<int, float>();
    float t = Time.time, dt = est.ContainsKey("t") ? t - est["t"] : 0f; est["t"] = t;
    var ms = Object.FindObjectsByType<PipaVerse.Motorista>(FindObjectsSortMode.None);
    int fora = 0, bate = 0; var foraEx = new List<string>(); var bateEx = new List<string>();
    foreach (var m in ms) {
        var bc = m.GetComponent<BoxCollider>(); float mc = bc ? bc.size.z / 2f : 2f, ml = bc ? bc.size.x / 2f : 0.9f;
        foreach (var o in new[] { new Vector3(ml * 0.8f, 0, mc * 0.8f), new Vector3(-ml * 0.8f, 0, mc * 0.8f), new Vector3(ml * 0.8f, 0, -mc * 0.8f), new Vector3(-ml * 0.8f, 0, -mc * 0.8f) }) {
            var p = m.transform.TransformPoint(o);
            var hs = Physics.RaycastAll(p + Vector3.up * 3f, Vector3.down, 8f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore).Where(h => h.collider.attachedRigidbody == null).OrderBy(h => h.distance).ToList();
            var nm = hs.Count > 0 ? hs[0].collider.name : "nada";
            if (!(nm.StartsWith("Asfalto") || nm.Contains("Sinaliz") || nm.Contains("Faixa"))) { fora++; if (foraEx.Count < 6) foraEx.Add($"{m.name}@{m.transform.position.x:F0},{m.transform.position.z:F0}:{nm}"); break; }
        }
        foreach (var o in ms) if (o != m && o.GetInstanceID() > m.GetInstanceID()) { var d = o.transform.position - m.transform.position; d.y = 0; if (d.magnitude < 2.2f) { bate++; if (bateEx.Count < 4) bateEx.Add($"{m.name}x{o.name}@{m.transform.position.x:F0},{m.transform.position.z:F0}"); } }
        int id = m.GetInstanceID(); parado[id] = m.v < 0.2f ? (parado.TryGetValue(id, out var q) ? q + dt : 0f) : 0f;
    }
    est["amostras"] = (est.TryGetValue("amostras", out var a) ? a : 0) + 1; est["fora"] = (est.TryGetValue("fora", out var f) ? f : 0) + fora; est["bate"] = (est.TryGetValue("bate", out var b) ? b : 0) + bate;
    System.AppDomain.CurrentDomain.SetData("teste_traf", est); System.AppDomain.CurrentDomain.SetData("teste_parado", parado);
    var presos = ms.Where(m => parado.TryGetValue(m.GetInstanceID(), out var q) && q > 40f).Select(m => $"{m.name}@{m.transform.position.x:F0},{m.transform.position.z:F0}").ToList();
    float vm = ms.Average(m => m.v);
    return $"t={t:F0}s veículos {ms.Length} v média {vm * 3.6f:F0} km/h | agora: fora do asfalto {fora} {string.Join(" ", foraEx)} | sobrepostos {bate} {string.Join(" ", bateEx)} | parados >40 s: {presos.Count} {string.Join(" ", presos.Take(6))} | acumulado: amostras {est["amostras"]}, fora {est["fora"]}, sobrepostos {est["bate"]}";
} }
