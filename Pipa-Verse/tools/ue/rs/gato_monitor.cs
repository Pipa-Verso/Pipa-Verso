// Em Play: corrotina de 90 s. Fases visitadas por gato, menor distância a gente, pior |malha−chão| (corpo, fora das transições), relação animação/velocidade.
using UnityEngine; using System.Linq; using System.Collections; using System.Collections.Generic; using System.Reflection;
public class MonGato : MonoBehaviour {
    IEnumerator Start() {
        var t = System.Type.GetType("PipaVerse.Gato, Assembly-CSharp"); var fFase = t.GetField("fase", BindingFlags.NonPublic | BindingFlags.Instance); var fVel = t.GetField("velAtual", BindingFlags.NonPublic | BindingFlags.Instance);
        var gatos = GameObject.Find("Gatos").transform.Cast<Transform>().ToArray(); var fases = gatos.ToDictionary(g => g.name, g => new HashSet<string>());
        float pior = 99; string quem = ""; float piorChao = 0, piorChaoAbaixo = 0; float piorRel = 0; var m = new Mesh(); float t0 = Time.time; int amostras = 0;
        while (Time.time - t0 < 90f) {
            var gente = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.gameObject.layer == 8 && !c.isTrigger).Select(c => c.transform).Concat(new[]{ GameObject.Find("Jogador").transform }).ToArray();
            foreach (var g in gatos) {
                var c = g.GetComponent(t); string fase = fFase.GetValue(c).ToString(); fases[g.name].Add(fase);
                foreach (var p in gente) { var d = p.position - g.position; d.y = 0; if (Mathf.Abs(p.position.y - g.position.y) < 1.5f && d.magnitude < pior) { pior = d.magnitude; quem = g.name + "~" + p.name; } }
                var smr = g.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => !r.name.StartsWith("Olho")); smr.BakeMesh(m, true);
                float base_ = m.vertices.Min(v => smr.transform.TransformPoint(v).y);
                if (Physics.Raycast(g.position + Vector3.up * 0.5f, Vector3.down, out var h, 1.2f, PipaVerse.Tri.MascaraCenario)) { piorChao = Mathf.Max(piorChao, base_ - h.point.y); piorChaoAbaixo = Mathf.Min(piorChaoAbaixo, base_ - h.point.y); }
                if (fase == "Andar") { var an = g.GetComponentInChildren<Animator>(); float v = (float)fVel.GetValue(c); if (v > 0.05f) piorRel = Mathf.Max(piorRel, Mathf.Abs(an.speed - v / 0.2533f)); }
            }
            amostras++; yield return new WaitForSeconds(0.3f);
        }
        Debug.Log($"[MonGato] amostras {amostras} | menor distância a gente {pior:F2} m ({quem}) | malha−chão: mais alto {piorChao * 1000:F1} mm, mais baixo {piorChaoAbaixo * 1000:F1} mm | erro anim/velocidade {piorRel:F3}");
        foreach (var kv in fases) Debug.Log($"[MonGato] {kv.Key}: {string.Join(",", kv.Value)}");
        Destroy(gameObject);
    }
}
public static class Script { public static string Run() { new GameObject("MonGato").AddComponent<MonGato>(); return "monitor 90 s"; } }
