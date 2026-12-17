// Mede em Play (so leitura): jogador no chao, NPCs, floresta, FPS.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
    public static string Run() {
        var sb = new System.Text.StringBuilder(); sb.AppendLine($"play={EditorApplication.isPlaying} t={Time.time:F1} fps~{1f / Mathf.Max(0.0001f, Time.smoothDeltaTime):F0}");
        var j = GameObject.Find("Jogador");
        if (j != null) {
            var cc = j.GetComponentInChildren<CharacterController>(); var p = cc != null ? cc.transform.position : j.transform.position;
            bool chao = Physics.Raycast(p + Vector3.up, Vector3.down, out var h, 5f, ~0, QueryTriggerInteraction.Ignore);
            sb.AppendLine($"jogador pos={p:F2} grounded={(cc != null ? cc.isGrounded.ToString() : "?")} chao={(chao ? h.collider.name + " y=" + h.point.y.ToString("F2") : "NADA")}");
        }
        var m = GameObject.Find("Moradores");
        if (m != null) foreach (var a in m.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>().Take(6)) sb.AppendLine($"npc {a.name} pos={a.transform.position:F1} naNav={a.isOnNavMesh} vel={a.velocity.magnitude:F2}");
        var f = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).FirstOrDefault(x => x.GetType().Name == "FlorestaReelo");
        sb.AppendLine("floresta " + (f == null ? "NAO ACHADA" : "ok, colisores=" + (f.transform.Find("FlorestaColisores")?.childCount ?? -1)));
        return sb.ToString();
    }
}
