// t27: põe o jogador no telhado de um prédio alto do Centro (o mais alto perto de Bairro_Centro); ARG = índice (0 = o mais alto)
using UnityEngine; using System.Linq;
public static class Script {
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    int idx = int.Parse("@ARG@");
    var raiz = GameObject.Find("Bairro_Centro"); Vector3 c = raiz ? raiz.transform.position : Vector3.zero;
    var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var cols = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(k => k.enabled && !k.isTrigger && k.bounds.size.y > 25f && k.bounds.size.y < 120f && k.bounds.size.x > 10f && k.bounds.size.z > 10f
      && k.bounds.size.x < 60f && k.bounds.size.z < 60f).OrderByDescending(k => k.bounds.max.y).ToList();
    if (cols.Count == 0) return "sem prédio alto";
    var k0 = cols[Mathf.Min(idx, cols.Count - 1)]; var b = k0.bounds;
    var topo = new Vector3(b.center.x, b.max.y + 3f, b.center.z);
    if (Physics.Raycast(topo + Vector3.up * 5f, Vector3.down, out var h, 30f)) topo = h.point + Vector3.up * 0.05f;
    jog.Teleportar(topo);
    return $"{cols.Count} prédios altos; jogador no topo de {k0.name} ({k0.transform.root.name}) em {topo}; lista: " + string.Join(" | ", cols.Take(8).Select(x => $"{x.name}@{x.bounds.center.x:F0},{x.bounds.max.y:F0},{x.bounds.center.z:F0}"));
  }
}
