using UnityEngine; using System.Linq;
public static class Script {
  public static string Run() {
    var b = Object.FindObjectsByType<PipaVerse.Skateboard>(FindObjectsSortMode.None).FirstOrDefault(); if (b == null) return "sem skate";
    var rodas = b.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Wheels")).Select(r => r.bounds.center).ToList();
    var deck = b.GetComponentsInChildren<Renderer>().Where(r => !r.name.StartsWith("Wheels")).ToList();
    var cR = rodas.Aggregate(Vector3.zero, (a, x) => a + x) / Mathf.Max(1, rodas.Count);
    string s = $"origem {b.transform.position:F3} | centro das 4 rodas {cR:F3} | rodas-origem no shape: lado {Vector3.Dot(cR - b.transform.position, b.transform.right.normalized):0.000} frente {Vector3.Dot(cR - b.transform.position, b.transform.forward.normalized):0.000}";
    foreach (var r in deck) { var bb = r.bounds; s += $" | {r.name}: centro lado {Vector3.Dot(bb.center - b.transform.position, b.transform.right.normalized):0.000} frente {Vector3.Dot(bb.center - b.transform.position, b.transform.forward.normalized):0.000} tamanho {bb.size:F3}"; }
    return s;
  }
}
