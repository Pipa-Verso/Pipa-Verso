// [06/10/2026] Trânsito pelo mapa todo: mapa do asfalto da ReeloCity em grade de 1 m, por raio de cima (fora do Play).
// Mesma regra de nomes do PovoarCidade: rua = nome do collider começa com "rua" ou contém asfalt/avenida/estrada,
// e não é calçada (calc/passeio/alameda). Para cada célula: 1 se o asfalto é a superfície mais alta ali (nada por cima
// a menos de 4 m: marquise/árvore alta não conta) e a altura dele. Saída: tools/trafego/asfalto.bin (+ .json com a grade).
// Roda: bash tools/rs.sh raster_asfalto.cs 600
using UnityEngine; using UnityEditor;
public static class Script {
    static bool Asfalto(string n) { n = n.ToLowerInvariant();
        if (n.Contains("calc") || n.Contains("passeio") || n.Contains("alameda")) return false;
        return n.StartsWith("rua") || n.Contains("asfalt") || n.Contains("avenida") || n.Contains("estrada"); }
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        Physics.SyncTransforms(); bool bf = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;   // anéis do Parque e da Arena têm as faces viradas para baixo
        float x0 = -280f, x1 = 1060f, z0 = -260f, z1 = 640f, passo = 1f;
        int nx = Mathf.CeilToInt((x1 - x0) / passo), nz = Mathf.CeilToInt((z1 - z0) / passo);
        var mask = new byte[nx * nz]; var alt = new float[nx * nz];
        var hits = new RaycastHit[16]; int nAsf = 0; var nomes = new System.Collections.Generic.Dictionary<string, int>();
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++) {
                var o = new Vector3(x0 + (i + 0.5f) * passo, 400f, z0 + (j + 0.5f) * passo);
                int n = Physics.RaycastNonAlloc(o, Vector3.down, hits, 800f, ~0, QueryTriggerInteraction.Ignore);
                if (n == 0) continue;
                float topo = float.MinValue; float yAsf = float.MinValue; string nomeAsf = null;
                for (int k = 0; k < n; k++) {
                    var h = hits[k]; if (h.collider.attachedRigidbody != null) continue;
                    if (h.point.y > topo) topo = h.point.y;
                    if (Asfalto(h.collider.name) && h.point.y > yAsf) { yAsf = h.point.y; nomeAsf = h.collider.name; }
                }
                if (nomeAsf == null) continue;
                // algo sólido logo acima do asfalto (prédio, parede) a menos de 4 m: não é rua livre
                bool tampado = false;
                for (int k = 0; k < n; k++) { var h = hits[k]; if (h.collider.attachedRigidbody != null) continue;
                    float d = h.point.y - yAsf; if (d > 0.04f && d < 4f && !Asfalto(h.collider.name)) { tampado = true; break; } }
                if (tampado) continue;
                mask[j * nx + i] = 1; alt[j * nx + i] = yAsf; nAsf++;
                var chave = nomeAsf.Length > 18 ? nomeAsf.Substring(0, 18) : nomeAsf; nomes[chave] = nomes.TryGetValue(chave, out var c) ? c + 1 : 1;
            }
        Physics.queriesHitBackfaces = bf;
        var pasta = "D:/Pipa Verse/Pipa-Verse/tools/trafego/"; System.IO.Directory.CreateDirectory(pasta);
        using (var bw = new System.IO.BinaryWriter(System.IO.File.Create(pasta + "asfalto.bin"))) {
            bw.Write(mask); foreach (var a in alt) bw.Write(a); }
        System.IO.File.WriteAllText(pasta + "asfalto.json", $"{{\"x0\":{x0},\"z0\":{z0},\"passo\":{passo},\"nx\":{nx},\"nz\":{nz}}}");
        var top = new System.Text.StringBuilder();
        foreach (var kv in System.Linq.Enumerable.Take(System.Linq.Enumerable.OrderByDescending(nomes, p => p.Value), 25)) top.Append(kv.Key + "=" + kv.Value + "; ");
        return $"grade {nx}x{nz}, células de asfalto {nAsf} ({nAsf * passo * passo:F0} m²) | {top}";
    }
}
