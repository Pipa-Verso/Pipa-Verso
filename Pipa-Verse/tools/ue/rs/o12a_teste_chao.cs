// 13/11/2026 (o12a): prova no Play que a colisão SIMPLIFICADA ficou no mesmo lugar da original. Para cada bairro (Vila, Laje Nova,
// Centro, Praça), até POR_BAIRRO colisores com malha simplificada (o12a/simplificadas_aplicadas.tsv): uma cópia TEMPORÁRIA com a
// malha original vai 5 km para baixo (longe de tudo, apagada no fim), e raios iguais (de cima para baixo numa grade 8×8 e na
// horizontal, 4 lados × 3 alturas) batem nas duas com Collider.Raycast. Mede a diferença; ≤ 2 cm = OK.
using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using UnityEditor; using UnityEngine;
public static class Script
{
    const int POR_BAIRRO = 15; const float DESCE = 5000f, TOL = 0.02f;
    const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12a/";
    static readonly (string n, float x0, float x1, float z0, float z1)[] BAIRROS = { ("Vila", -95, 90, -110, 74), ("LajeNova", -180, 160, 208, 439), ("Centro", 203, 539, 208, 534), ("Praca", 582, 960, -88, 168) };
    static string Caminho(Transform t) { var s = new StringBuilder(t.name); for (var p = t.parent; p != null; p = p.parent) s.Insert(0, p.name + "/"); return s.ToString(); }

    static string Cauda(string c) { var p = c.Split('/'); return p.Length >= 2 ? p[p.Length - 2] + "/" + p[p.Length - 1] : c; }
    public static string Run()
    {
        if (!Application.isPlaying) return "fora do Play";
        var lin = File.ReadAllLines(DIR + "simplificadas_aplicadas.tsv").Skip(1).Select(l => l.Split('\t')).Where(c => c.Length >= 3).ToList();
        var porCaminho = new Dictionary<string, string>(); foreach (var c in lin) porCaminho[Cauda(c[0])] = c[1];
        var mcs = Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Where(m => m.enabled && m.sharedMesh != null && porCaminho.ContainsKey(Cauda(Caminho(m.transform)))).ToList();
        var sb = new StringBuilder($"colisores simplificados ativos nesta carga: {mcs.Count}\n");
        int total = 0, ruins = 0; float piorGeral = 0f; var temp = new List<GameObject>(); var cacheMalha = new Dictionary<string, Mesh>();
        try
        {
            const string SO = "@ARG@";
            foreach (var bz in BAIRROS)
            {
                if (SO.Length > 0 && !SO.StartsWith("@") && bz.n != SO) continue;
                int feitos = 0, rb = 0, nb = 0; float pb = 0f;
                foreach (var mc in mcs.Where(m => { var p = m.bounds.center; return p.x > bz.x0 && p.x < bz.x1 && p.z > bz.z0 && p.z < bz.z1; }).OrderByDescending(m => m.sharedMesh.vertexCount))
                {
                    if (feitos >= POR_BAIRRO) break;
                    if (!porCaminho.TryGetValue(Cauda(Caminho(mc.transform)), out var chave)) continue;
                    if (!cacheMalha.TryGetValue(chave, out var orig))
                    {
                        var g = chave.Substring(0, chave.IndexOf('_')); long lid = long.Parse(chave.Substring(chave.IndexOf('_') + 1));
                        orig = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g)).OfType<Mesh>()
                            .FirstOrDefault(x => AssetDatabase.TryGetGUIDAndLocalFileIdentifier(x, out string g2, out long l2) && l2 == lid);
                        cacheMalha[chave] = orig;
                    }
                    if (orig == null) continue;
                    var t = mc.transform;
                    var cp = new GameObject("o12a_teste_original_TEMP"); temp.Add(cp);
                    cp.transform.SetPositionAndRotation(t.position + Vector3.down * DESCE, t.rotation); cp.transform.localScale = t.lossyScale;
                    var mo = cp.AddComponent<MeshCollider>(); mo.sharedMesh = orig;
                    Physics.SyncTransforms();
                    var b = mc.bounds; float pior = 0f; int ruim = 0, n = 0;
                    void Raio(Vector3 o, Vector3 d, float dist)
                    {
                        bool h1 = mc.Raycast(new Ray(o, d), out var a, dist), h2 = mo.Raycast(new Ray(o + Vector3.down * DESCE, d), out var c, dist);
                        if (!h1 && !h2) return;
                        // distância na perpendicular da superfície (como a prova do editor): raio rasante numa rua quase plana
                        // exagera 1 cm de altura em 1 m de distância; batida rasante sem par (|n·raio| < 0,3) é quina, não conta
                        float cos = h1 ? Mathf.Abs(Vector3.Dot(a.normal, d)) : Mathf.Abs(Vector3.Dot(c.normal, d));
                        if (!(h1 && h2) && cos < 0.3f) return;
                        n++; float dif = h1 && h2 ? Mathf.Abs(a.distance - c.distance) * Mathf.Max(cos, 0.05f) : 9.99f;
                        pior = Mathf.Max(pior, dif); if (dif > TOL) ruim++;
                    }
                    for (int i = 0; i < 8; i++) for (int j = 0; j < 8; j++)
                            Raio(new Vector3(Mathf.Lerp(b.min.x, b.max.x, (i + 0.43f) / 8f), b.max.y + 1f, Mathf.Lerp(b.min.z, b.max.z, (j + 0.57f) / 8f)), Vector3.down, b.size.y + 2f);
                    foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                        for (int h = 0; h < 3; h++) for (int s = 0; s < 6; s++)
                            {
                                var lado = Vector3.Cross(Vector3.up, d); float y = Mathf.Lerp(b.min.y, b.max.y, (h + 0.5f) / 3f);
                                float u = (s + 0.5f) / 6f;
                                var o = b.center - Vector3.Scale(d, b.extents + Vector3.one) + Vector3.Scale(lado, b.extents) * (u * 2f - 1f); o.y = y;
                                Raio(o, d, b.size.magnitude + 2f);
                            }
                    Object.Destroy(cp); temp.Remove(cp);
                    feitos++; nb += n; rb += ruim; pb = Mathf.Max(pb, pior);
                    if (ruim > 0) sb.AppendLine($"  {bz.n}: {ruim}/{n} raios fora (pior {pior:F3} m) {Caminho(t)}");
                }
                sb.AppendLine($"{bz.n}: {feitos} colisores, {nb} raios, {rb} fora de {TOL * 100:F0} cm, pior {pb:F3} m");
                total += nb; ruins += rb; piorGeral = Mathf.Max(piorGeral, pb);
            }
        }
        finally { foreach (var g in temp) if (g != null) Object.Destroy(g); }
        sb.Insert(0, $"(distância medida na perpendicular da superfície) RESULTADO CHÃO/PAREDE SIMPLIFICADOS: {total - ruins}/{total} raios iguais (≤ {TOL * 100:F0} cm), pior {piorGeral:F3} m\n");
        File.AppendAllText(DIR + "teste_chao.txt", sb.ToString(), new UTF8Encoding(false));
        return sb.ToString();
    }
}
