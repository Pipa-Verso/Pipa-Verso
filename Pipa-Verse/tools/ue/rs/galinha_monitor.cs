// Em Play: corrotina de 40 s amostrando a cada 0,25 s a menor distância galinha–morador/jogador e o pior "pé no chão"; resultado no log.
using UnityEngine; using System.Linq; using System.Collections;
public class MonGalinha : MonoBehaviour {
    IEnumerator Start() {
        float pior = 99; string quem = ""; float piorChao = 0; int amostras = 0; var m = new Mesh(); var t0 = Time.time;
        var gal = GameObject.Find("Galinhas").transform.Cast<Transform>().ToArray();
        while (Time.time - t0 < 40f) {
            var gente = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.gameObject.layer == 8 && !c.isTrigger).Select(c => c.transform).Concat(new[]{ GameObject.Find("Jogador").transform }).ToArray();
            foreach (var g in gal) {
                foreach (var p in gente) { var d = p.position - g.position; d.y = 0; if (Mathf.Abs(p.position.y - g.position.y) < 1.5f && d.magnitude < pior) { pior = d.magnitude; quem = g.name + "~" + p.name; } }
                var smr = g.GetComponentInChildren<SkinnedMeshRenderer>(); smr.BakeMesh(m, true);
                float base_ = m.vertices.Min(v => smr.transform.TransformPoint(v).y);
                if (Physics.Raycast(g.position + Vector3.up * 0.5f, Vector3.down, out var h, 1.2f, PipaVerse.Tri.MascaraCenario)) piorChao = Mathf.Max(piorChao, Mathf.Abs(base_ - h.point.y));
            }
            amostras++; yield return new WaitForSeconds(0.25f);
        }
        Debug.Log($"[MonGalinha] amostras {amostras} menor distância a gente {pior:F2} m ({quem}); pior |malha-chão| {piorChao * 1000:F1} mm");
        Destroy(gameObject);
    }
}
public static class Script { public static string Run() { new GameObject("MonGalinha").AddComponent<MonGalinha>(); return "monitor 40 s"; } }
