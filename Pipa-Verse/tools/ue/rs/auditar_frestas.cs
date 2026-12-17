// [07/10/2026] Prova no jogo: frestas/valas no chão da cidade. Raio de cima a cada 0,5 m (RaycastCommand). "Vala" = célula mais
// baixa (> 6 cm) que vizinhas dos DOIS lados (x ou z) a até 1,5 m — fenda entre calçada/asfalto/piso, cunha escura, buraco.
// Agrupa em manchas e lista as maiores. Saída: tools/malha/unity/frestas.json
using UnityEngine; using UnityEditor; using Unity.Collections; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms();
    float X0 = -215, X1 = 1015, Z0 = -140, Z1 = 570, S = 0.25f; /* 08/10: 0,25 m pega as tiras finas (sobra de rua antiga entre calçadas novas) */ int NX = (int)((X1 - X0) / S), NZ = (int)((Z1 - Z0) / S);
    var alt = new float[NX * NZ]; var col = new int[NX * NZ]; var matI = new int[NX * NZ];
    var mats = new List<Material>(); var matIdx = new Dictionary<Material, int>(); var subs = new Dictionary<Collider, int[]>();
    int MatDe(RaycastHit h) {
        var r = h.collider.GetComponent<Renderer>(); var mc = h.collider as MeshCollider; if (!r || r.sharedMaterials.Length == 0) return -1;
        int sub = 0;
        if (mc && mc.sharedMesh && r.sharedMaterials.Length > 1 && h.triangleIndex >= 0) {
            if (!subs.TryGetValue(h.collider, out var ini)) { var m = mc.sharedMesh; ini = new int[m.subMeshCount]; for (int q = 0; q < m.subMeshCount; q++) ini[q] = (int)(m.GetIndexStart(q) / 3); subs[h.collider] = ini; }
            for (int q = ini.Length - 1; q >= 0; q--) if (h.triangleIndex >= ini[q]) { sub = q; break; }
        }
        var mt = r.sharedMaterials[Mathf.Min(sub, r.sharedMaterials.Length - 1)]; if (!mt) return -1;
        if (!matIdx.TryGetValue(mt, out var k)) { k = mats.Count; matIdx[mt] = k; mats.Add(mt); } return k;
    }
    var nomes = new List<string>(); var idx = new Dictionary<Collider, int>();
    int lote = NX * 64;
    const int MH = 4;
    var cmds = new NativeArray<RaycastCommand>(lote, Allocator.TempJob); var res = new NativeArray<RaycastHit>(lote * MH, Allocator.TempJob);
    var qp = new QueryParameters(PipaVerse.Tri.MascaraCenario, false, QueryTriggerInteraction.Ignore, false);
    try {
        for (int j0 = 0; j0 < NZ; j0 += 64) {
            int nj = Mathf.Min(64, NZ - j0), n = nj * NX;
            for (int k = 0; k < n; k++) { int i = k % NX, j = j0 + k / NX; cmds[k] = new RaycastCommand(new Vector3(X0 + (i + 0.5f) * S, 1.6f, Z0 + (j + 0.5f) * S), Vector3.down, qp, 40f); }
            for (int k = n; k < lote; k++) cmds[k] = new RaycastCommand(Vector3.zero, Vector3.down, qp, 0.0001f);
            RaycastCommand.ScheduleBatch(cmds, res, 256, MH).Complete();
            for (int k = 0; k < n; k++) { int i = k % NX, j = j0 + k / NX;
                // chão: o acerto mais alto que é piso (normal p/ cima) e está abaixo de 1,2 m (ignora copa, poste, telhado)
                RaycastHit h = default; float melhorY = float.MinValue;
                for (int q = 0; q < MH; q++) { var hh = res[k * MH + q]; if (hh.collider == null) break; if (hh.normal.y < 0.7f || hh.point.y > 1.2f) continue; if (hh.point.y > melhorY) { melhorY = hh.point.y; h = hh; } }
                if (h.collider == null) { alt[j * NX + i] = float.NaN; col[j * NX + i] = -1; matI[j * NX + i] = -1; continue; }
                alt[j * NX + i] = h.point.y; matI[j * NX + i] = MatDe(h);
                if (!idx.TryGetValue(h.collider, out var c)) { c = nomes.Count; idx[h.collider] = c; var t = h.collider.transform; nomes.Add((t.parent ? t.parent.name + "/" : "") + t.name); }
                col[j * NX + i] = c; }
        }
    } finally { cmds.Dispose(); res.Dispose(); }
    // mapa do pavimento para o preenchimento: altura (NaN = não pavimento: grama do chão, água, nada)
    using (var bw = new System.IO.BinaryWriter(System.IO.File.Create("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/pavimento.bin"))) {
        bw.Write(X0); bw.Write(Z0); bw.Write(S); bw.Write(NX); bw.Write(NZ);
        for (int k = 0; k < NX * NZ; k++) { var nm = col[k] >= 0 ? nomes[col[k]] : ""; bool chao = col[k] < 0 || nm.Contains("Chao_grama_cidade") || nm.Contains("Lago") || nm.Contains("Chao_lago") || nm.Contains("Riacho") || nm.Contains("Parques_novos") || nm.Contains("grama") || nm.Contains("Gramado");
            bw.Write(chao || alt[k] > 1.2f ? float.NaN : alt[k]); }
        // máscara do gramado de baixo da cidade (o único que pode ser coberto)
        for (int k = 0; k < NX * NZ; k++) { var nm = col[k] >= 0 ? nomes[col[k]] : ""; bw.Write((byte)(col[k] < 0 || nm.EndsWith("Chao_grama_cidade") ? 1 : 0)); }
        for (int k = 0; k < NX * NZ; k++) bw.Write((short)matI[k]);              // material da superfície (índice na lista guardada no AppDomain)
    }
    System.AppDomain.CurrentDomain.SetData("frestas_mats", mats);
    {
    }
    // vala: mais baixa que os dois lados (até 3 células) por > 6 cm, e não é alta demais (só chão, < 1 m acima do asfalto)
    var vala = new bool[NX * NZ];
    for (int j = 3; j < NZ - 3; j++) for (int i = 3; i < NX - 3; i++) {
        float a = alt[j * NX + i]; if (float.IsNaN(a) || a > 1.0f) continue;
        bool v = false;
        for (int r = 1; r <= 3 && !v; r++) {
            float l = alt[j * NX + i - r], rr = alt[j * NX + i + r], b = alt[(j - r) * NX + i], c = alt[(j + r) * NX + i];
            bool hx = !float.IsNaN(l) && !float.IsNaN(rr) && l - a > 0.06f && rr - a > 0.06f && l < a + 0.5f && rr < a + 0.5f;
            bool hz = !float.IsNaN(b) && !float.IsNaN(c) && b - a > 0.06f && c - a > 0.06f && b < a + 0.5f && c < a + 0.5f;
            v = hx || hz;
        }
        vala[j * NX + i] = v;
    }
    // manchas
    var vis = new bool[NX * NZ]; var manchas = new List<(int n, float x, float z, string sob, string vizinho)>();
    for (int k0 = 0; k0 < NX * NZ; k0++) {
        if (!vala[k0] || vis[k0]) continue;
        var pilha = new Stack<int>(); pilha.Push(k0); vis[k0] = true; int n = 0; float sx = 0, sz = 0; var cont = new Dictionary<int, int>(); var viz = new Dictionary<int, int>();
        while (pilha.Count > 0) { int k = pilha.Pop(); n++; int i = k % NX, j = k / NX; sx += i; sz += j; cont[col[k]] = cont.TryGetValue(col[k], out var q) ? q + 1 : 1;
            foreach (var d in new[] { 1, -1, NX, -NX }) { int m = k + d; if (m < 0 || m >= NX * NZ) continue;
                if (vala[m] && !vis[m]) { vis[m] = true; pilha.Push(m); } else if (!vala[m] && col[m] >= 0) viz[col[m]] = viz.TryGetValue(col[m], out var w) ? w + 1 : 1; } }
        string Nm(Dictionary<int, int> dd) => dd.Count == 0 ? "-" : (dd.OrderByDescending(x => x.Value).First().Key is var c && c >= 0 ? nomes[c] : "nada");
        manchas.Add((n, X0 + (sx / n + 0.5f) * S, Z0 + (sz / n + 0.5f) * S, Nm(cont), Nm(viz)));
    }
    manchas = manchas.OrderByDescending(m => m.n).ToList();
    var J = new Newtonsoft.Json.Linq.JArray(manchas.Select(m => new Newtonsoft.Json.Linq.JArray(m.n * S * S, m.x, m.z, m.sob, m.vizinho)));
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/frestas.json", J.ToString());
    return $"células {NX * NZ}; manchas de vala {manchas.Count}, área {manchas.Sum(m => m.n) * S * S:F0} m². Maiores: " + string.Join(" | ", manchas.Take(25).Select(m => $"{m.n * S * S:F1}m² ({m.x:F0},{m.z:F0}) em {m.sob} entre {m.vizinho}"));
} }
