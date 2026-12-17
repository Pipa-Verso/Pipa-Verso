// [20/10 T10] Só LÊ: PF_Shop_ReeloMecanica, malhas, LOD, materiais da borracha, chão sob os pneus, normais dos pneus na malha importada.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
    public static string Run() {
        var sb = new StringBuilder();
        var pf = GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica");
        if (!pf) return "PF não achado";
        foreach (var t in pf.GetComponentsInChildren<Transform>(true)) {
            var mf = t.GetComponent<MeshFilter>(); var bc = t.GetComponent<BoxCollider>(); var mr = t.GetComponent<MeshRenderer>();
            sb.AppendLine($"{t.name} pos {t.position} {(mf ? "malha " + mf.sharedMesh.name + " tri " + mf.sharedMesh.triangles.Length / 3 + " path " + AssetDatabase.GetAssetPath(mf.sharedMesh) : "")} {(bc ? "box " + bc.bounds.min + ".." + bc.bounds.max : "")} {(mr ? "mats " + string.Join(",", mr.sharedMaterials.Select(m => m ? m.name : "null")) : "")}");
        }
        var lg = pf.GetComponent<LODGroup>(); if (lg) foreach (var l in lg.GetLODs()) sb.AppendLine($"LOD {l.screenRelativeTransitionHeight}: {string.Join(",", l.renderers.Select(r => r ? r.name : "null"))}");
        var fac = pf.GetComponentsInChildren<MeshFilter>().First(m => m.name == "SM_Facade_ReeloMecanica").sharedMesh;
        var v = fac.vertices; var tri = fac.triangles; int fora = 0, dentro = 0;
        // pneus da pilha: centro (-11.08, *, 55.36); tubo raio médio 0,2575
        for (int i = 0; i < tri.Length; i += 3) {
            var a = v[tri[i]]; var b = v[tri[i + 1]]; var c = v[tri[i + 2]]; var ce = (a + b + c) / 3f;
            var h = new Vector2(ce.x + 11.08f, ce.z - 55.36f); float r = h.magnitude; if (r < 0.19f || r > 0.33f || ce.y > 1.0f) continue;
            var n = Vector3.Cross(b - a, c - a); // Unity: horário = frente; normal da frente = Cross(b-a,c-a)
            var tubo = new Vector3(-11.08f, 0, 55.36f) + new Vector3(h.x, 0, h.y).normalized * 0.2575f; tubo.y = Mathf.Round((ce.y - 0.2625f) / 0.206f) * 0.206f + 0.2625f;
            if (Vector3.Dot(n, ce - tubo) > 0) fora++; else dentro++;
        }
        sb.AppendLine($"triângulos dos pneus da pilha no SM_Facade (LOD0): normal p/ fora {fora}, p/ dentro {dentro}");
        var borr = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Environment/Shops/ReeloMecanica/Materials/MAT_Mecanica_Borracha.mat");
        if (borr) sb.AppendLine($"Borracha: shader {borr.shader.name} cor {borr.GetColor("_BaseColor")} tex {borr.GetTexture("_BaseMap")} cull {(borr.HasProperty("_Cull") ? borr.GetFloat("_Cull") : -1)}");
        foreach (var p in new[] { new Vector3(-11.08f, 3, 55.36f), new Vector3(-12.68f, 3, 55.17f), new Vector3(-10.48f, 3, 55.22f), new Vector3(-11.08f, 3, 55.85f), new Vector3(-12.68f, 3, 55.6f) }) {
            var hs = Physics.RaycastAll(p, Vector3.down, 5f).OrderBy(h => h.distance);
            sb.AppendLine($"chão em {p.x},{p.z}: " + string.Join(" | ", hs.Select(h => $"{h.collider.name} y={h.point.y:F3}")));
        }
        return sb.ToString();
    }
}
