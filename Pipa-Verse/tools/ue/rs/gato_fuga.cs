// Em Play: leva o jogador a 1,6 m de um gato sentado/deitado e registra as fases e a distância por 6 s.
using UnityEngine; using System.Linq; using System.Collections; using System.Reflection;
public class TesteFuga : MonoBehaviour {
    IEnumerator Start() {
        var t = System.Type.GetType("PipaVerse.Gato, Assembly-CSharp"); var fFase = t.GetField("fase", BindingFlags.NonPublic | BindingFlags.Instance);
        Transform alvo = null;
        for (int k = 0; k < 60 && alvo == null; k++) {
            alvo = GameObject.Find("Gatos").transform.Cast<Transform>().FirstOrDefault(g => { var f = fFase.GetValue(g.GetComponent(t)).ToString(); return f == "Sentado" || f == "Deitado"; });
            if (alvo == null) yield return new WaitForSeconds(1f);
        }
        if (alvo == null) { Debug.Log("[Fuga] nenhum gato sentado/deitado"); Destroy(gameObject); yield break; }
        var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var p = alvo.position + alvo.forward * 1.6f;
        j.Teleportar(p); string log = $"[Fuga] {alvo.name} começou {fFase.GetValue(alvo.GetComponent(t))}";
        for (int i = 0; i < 12; i++) { yield return new WaitForSeconds(0.5f); var d = alvo.position - j.transform.position; d.y = 0; log += $" | {i * 0.5f + 0.5f:F1}s {fFase.GetValue(alvo.GetComponent(t))} {d.magnitude:F2}m"; }
        Debug.Log(log); Destroy(gameObject);
    }
}
public static class Script { public static string Run() { new GameObject("TesteFuga").AddComponent<TesteFuga>(); return "teste de fuga"; } }
