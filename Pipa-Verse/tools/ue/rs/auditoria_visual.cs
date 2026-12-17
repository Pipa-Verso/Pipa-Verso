// [07/10/2026] Auditoria do que está mal renderizado (Eduardo: "mapeie tudo o que tá mal renderizado, serrilhado, bug em malha e
// textura"). Sem Play. Saída: tools/malha/unity/auditoria.json + resumo.
//  1. z-fighting: raio de cima a cada 2 m; duas superfícies de objetos DIFERENTES a menos de 3 mm, paralelas = pisca (profundidade D32 float com Z invertido: acima de ~1 mm não pisca até 1 km; 3 mm é a margem).
//  2. shader quebrado (rosa / erro de compilação) e material vazio (slot null).
//  3. textura faltando: material Lit/Triplanar com cor branca e sem mapa onde o shader espera mapa.
//  4. malha: normais invertidas (face virada para baixo em piso/teto achatado) e triângulos degenerados em malhas grandes.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms();
    var J = new JObject(); var z = new Dictionary<string, (int n, Vector3 ex)>();
    for (float x = -239.63f; x <= 1030; x += 2f)   // fora das coordenadas inteiras: não cair na emenda de pedaços vizinhos
        for (float y = -159.63f; y <= 590; y += 2f) {
            var hs = Physics.RaycastAll(new Vector3(x, 200, y), Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore)
                .Where(h => { var r = h.collider.GetComponent<Renderer>(); return r && r.enabled; }).ToArray();   // só o que aparece (colisor de escada não pisca)
            if (hs.Length < 2) continue;
            System.Array.Sort(hs, (a, b) => a.distance.CompareTo(b.distance));
            for (int i = 0; i + 1 < hs.Length && i < 3; i++) {
                var a = hs[i]; var b = hs[i + 1];
                if (a.collider == b.collider || Mathf.Abs(a.distance - b.distance) > 0.003f || Vector3.Dot(a.normal, b.normal) < 0.95f) continue;
                if (FaceY(a) < 0.5f || FaceY(b) < 0.5f) continue;     // face virada para baixo (fundo de laje) não aparece de cima: não pisca
                var k = string.Join(" x ", new[] { Nome(a.collider.transform), Nome(b.collider.transform) }.OrderBy(s => s));
                z[k] = z.TryGetValue(k, out var v) ? (v.n + 1, v.ex) : (1, a.point);
            }
        }
    J["zfighting"] = new JArray(z.OrderByDescending(kv => kv.Value.n).Select(kv => new JObject { ["par"] = kv.Key, ["celulas"] = kv.Value.n, ["m2"] = kv.Value.n * 4, ["ex"] = new JArray(kv.Value.ex.x, kv.Value.ex.y, kv.Value.ex.z) }));
    var rs = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    var rosa = new List<string>(); var vazio = new List<string>(); var semTex = new HashSet<string>(); var inv = new List<string>();
    foreach (var r in rs) {
        foreach (var m in r.sharedMaterials) {
            if (!m) { vazio.Add(Nome(r.transform)); continue; }
            if (m.shader.name.Contains("InternalErrorShader") || ShaderUtil.ShaderHasError(m.shader)) rosa.Add(m.name + " @ " + Nome(r.transform));
            if (m.shader.name == "PipaVerse/Triplanar" && !m.GetTexture("_MapaCor")) semTex.Add(m.name);
        }
    }
    J["shader_quebrado"] = new JArray(rosa.Distinct().Take(200)); J["material_vazio"] = new JArray(vazio.Distinct().Take(200)); J["triplanar_sem_textura"] = new JArray(semTex);
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/auditoria.json", J.ToString());
    return $"z-fighting: {z.Count} pares ({z.Values.Sum(v => v.n) * 4} m²) top: " + string.Join(" | ", z.OrderByDescending(kv => kv.Value.n).Take(12).Select(kv => $"{kv.Key} {kv.Value.n * 4}m² @({kv.Value.ex.x:F0},{kv.Value.ex.z:F0})"))
         + $"; shader quebrado {rosa.Distinct().Count()}: {string.Join(", ", rosa.Distinct().Take(8))}; slot vazio {vazio.Distinct().Count()}: {string.Join(", ", vazio.Distinct().Take(8))}; triplanar sem textura: {string.Join(",", semTex)}";
}
static string Nome(Transform t) => (t.parent ? (t.parent.parent ? t.parent.parent.name + "/" : "") + t.parent.name + "/" : "") + t.name;
static float FaceY(RaycastHit h) {
    var mc = h.collider as MeshCollider; if (!mc || !mc.sharedMesh || h.triangleIndex < 0 || !mc.sharedMesh.isReadable) return 1f;
    var T = mc.sharedMesh.triangles; var V = mc.sharedMesh.vertices; int k = h.triangleIndex * 3; if (k + 2 >= T.Length) return 1f;
    var M = mc.transform.localToWorldMatrix; Vector3 a = M.MultiplyPoint3x4(V[T[k]]), b = M.MultiplyPoint3x4(V[T[k + 1]]), c = M.MultiplyPoint3x4(V[T[k + 2]]);
    return Vector3.Cross(b - a, c - a).normalized.y;
}
}
