// [07/10/2026] Igual ao raster_asfalto.cs, mas guarda QUAL peça de asfalto está em cada célula (índice do nome) para separar
// ruas de verdade do chão pavimentado dos bairros (Centro/Arena/Praça/Parque têm chão inteiro com nome de rua/asfalto).
// Só lê a cena. Saída: tools/trafego/asfalto_nomes.bin (int16 por célula, -1 = nada) + asfalto_nomes.json (nomes, área, caminho).
using UnityEngine; using UnityEditor; using System.Collections.Generic;
public static class Script {
    static bool Asfalto(string n) { n = n.ToLowerInvariant();
        if (n.Contains("calc") || n.Contains("passeio") || n.Contains("alameda")) return false;
        return n.StartsWith("rua") || n.Contains("asfalt") || n.Contains("avenida") || n.Contains("estrada"); }
    static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        Physics.SyncTransforms(); bool bf = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
        float x0 = -230f, x1 = 960f, z0 = -260f, z1 = 620f, passo = 1f;
        int nx = Mathf.CeilToInt((x1 - x0) / passo), nz = Mathf.CeilToInt((z1 - z0) / passo);
        var idc = new short[nx * nz]; var hits = new RaycastHit[16];
        var ids = new Dictionary<Collider, short>(); var lista = new List<Collider>(); var area = new List<int>();
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++) {
                idc[j * nx + i] = -1;
                var o = new Vector3(x0 + (i + 0.5f) * passo, 400f, z0 + (j + 0.5f) * passo);
                int n = Physics.RaycastNonAlloc(o, Vector3.down, hits, 800f, ~0, QueryTriggerInteraction.Ignore);
                if (n == 0) continue;
                float yAsf = float.MinValue; Collider cAsf = null;
                for (int k = 0; k < n; k++) { var h = hits[k]; if (h.collider.attachedRigidbody != null) continue;
                    if (Asfalto(h.collider.name) && h.point.y > yAsf) { yAsf = h.point.y; cAsf = h.collider; } }
                if (cAsf == null) continue;
                bool tampado = false;
                for (int k = 0; k < n; k++) { var h = hits[k]; if (h.collider.attachedRigidbody != null) continue;
                    float d = h.point.y - yAsf; if (d > 0.04f && d < 4f && !Asfalto(h.collider.name)) { tampado = true; break; } }
                if (tampado) continue;
                if (!ids.TryGetValue(cAsf, out var id)) { id = (short)lista.Count; ids[cAsf] = id; lista.Add(cAsf); area.Add(0); }
                idc[j * nx + i] = id; area[id]++;
            }
        Physics.queriesHitBackfaces = bf;
        var pasta = "D:/Pipa Verse/Pipa-Verse/tools/trafego/";
        using (var bw = new System.IO.BinaryWriter(System.IO.File.Create(pasta + "asfalto_nomes.bin"))) foreach (var v in idc) bw.Write(v);
        var sb = new System.Text.StringBuilder("{\"nx\":" + nx + ",\"nz\":" + nz + ",\"x0\":" + x0 + ",\"z0\":" + z0 + ",\"pecas\":[");
        for (int k = 0; k < lista.Count; k++) { var b = lista[k].bounds;
            sb.Append((k > 0 ? "," : "") + "{\"nome\":\"" + Caminho(lista[k].transform).Replace("\"", "'") + "\",\"area\":" + area[k] +
                      ",\"b\":[" + b.min.x.ToString("F1") + "," + b.max.x.ToString("F1") + "," + b.min.z.ToString("F1") + "," + b.max.z.ToString("F1") + "]}"); }
        sb.Append("]}"); System.IO.File.WriteAllText(pasta + "asfalto_nomes.json", sb.ToString(), System.Text.Encoding.UTF8);
        return "peças " + lista.Count;
    }
}
