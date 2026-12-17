using UnityEngine; using System.Text;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    foreach (var n in new[] { "Campao_grama_terra", "Passeio_do_campao", "Praca_piso", "Praca_redonda_piso_canteiro" })
    { var g = GameObject.Find(n); if (g) { var r = g.GetComponent<Renderer>(); sb.AppendLine($"{n} c={r.bounds.center} ext={r.bounds.extents}"); } }
    var nav = GameObject.Find("Navegacao");
    if (nav) foreach (var c in nav.GetComponentsInChildren<Component>(true)) { sb.Append(c.GetType().Name + "@" + c.name + " ");
        if (c is Unity.AI.Navigation.NavMeshSurface s) sb.Append($"[collect={s.collectObjects} center={s.center} size={s.size} layers={s.layerMask.value} data={(s.navMeshData ? s.navMeshData.name : "-")} bounds={(s.navMeshData ? s.navMeshData.sourceBounds.ToString() : "-")}] ");
        sb.AppendLine(); }
    var tri = UnityEngine.AI.NavMesh.CalculateTriangulation(); var b = new Bounds(tri.vertices.Length > 0 ? tri.vertices[0] : Vector3.zero, Vector3.zero); foreach (var v in tri.vertices) b.Encapsulate(v);
    sb.AppendLine($"navmesh atual: {tri.vertices.Length} vértices, limites {b.min} .. {b.max}");
    return sb.ToString();
} }
