// agente G: teste em Play na cópia. ARG: "tp X Z" (teleporta o jogador para o chão em X,Z), "chk" (chão/colisão/água), "quebrar" (fratura do objeto de rua mais perto)
using UnityEngine; using System.Linq;
public static class Script {
  public static string Run() {
    if (!UnityEditor.EditorApplication.isPlaying) return "parado";
    var a = "@ARG@".Split(' '); var j = PipaVerse.Jogador.Atual; if (j == null) return "sem jogador";
    var sb = new System.Text.StringBuilder();
    if (a[0] == "tp") {
      float x = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture), z = float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture);
      var hs = Physics.RaycastAll(new Vector3(x, 300, z), Vector3.down, 400, ~0, QueryTriggerInteraction.Ignore).Where(h => h.collider.GetComponentInParent<CharacterController>() == null).OrderBy(h => h.distance).ToArray();
      if (hs.Length == 0) return "sem chão em " + x + "," + z;
      j.Teleportar(hs[0].point + Vector3.up * 0.05f); return $"tp {hs[0].point} em {hs[0].collider.name}";
    }
    var p = j.transform.position; var cc = j.GetComponent<CharacterController>();
    sb.Append($"pos {p} chao={(cc != null ? cc.isGrounded.ToString() : "?")} ");
    if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var h2, 3f, ~0, QueryTriggerInteraction.Ignore)) {
      var mc = h2.collider as MeshCollider;
      sb.Append($"| sob os pés: {h2.collider.name} a {h2.distance - 0.5f:F3} m {(mc != null && mc.sharedMesh != null ? "MeshCollider legível=" + mc.sharedMesh.isReadable : h2.collider.GetType().Name)} ");
    } else sb.Append("| NADA sob os pés ");
    int nmc = 0, nNao = 0; foreach (var c in Physics.OverlapSphere(p, 40f)) if (c is MeshCollider m && m.sharedMesh != null) { nmc++; if (!m.sharedMesh.isReadable) nNao++; }
    sb.Append($"| MeshColliders a 40 m: {nmc} (não legíveis {nNao}) ");
    var lago = GameObject.Find("Lago_agua"); if (lago != null) { var b = lago.GetComponent<Renderer>().bounds; var n = PipaVerse.AguaMundo.Nivel(b.center); sb.Append($"| água no centro do lago: {(n.HasValue ? n.Value.ToString("F2") : "null")} "); }
    if (a[0] == "quebrar") {
      var q = Object.FindObjectsByType<PipaVerse.GTA4.ObjetoQuebravel>(FindObjectsSortMode.None).OrderBy(o => (o.transform.position - p).sqrMagnitude).FirstOrDefault();
      if (q == null) sb.Append("| sem objeto quebrável");
      else { var mf = q.GetComponentInChildren<MeshFilter>(); sb.Append($"| quebrando {q.name} a {(q.transform.position - p).magnitude:F0} m malha={(mf != null && mf.sharedMesh != null ? mf.sharedMesh.name + " legível=" + mf.sharedMesh.isReadable : "?")}"); q.Quebrar(5000f, q.transform.position, Vector3.forward); }
    }
    return sb.ToString();
  }
}
