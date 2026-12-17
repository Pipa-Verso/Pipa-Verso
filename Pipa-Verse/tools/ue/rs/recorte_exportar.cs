// [07/10/2026] Recorte das superfícies antigas sob a malha viária nova — passo 1 (exportar).
// Lê tools/malha/unity/rede_raster.bin (tipo + altura da rede nova, 0,5 m). Para cada MeshRenderer da cidade (fora a própria
// MalhaViaria, floresta, chão/lago): se algum triângulo tem o centro sobre a rede nova e na MESMA altura (±0,7 m), a malha
// inteira (em coordenadas de mundo) vai para recorte.bin; o Python recorta e devolve. Objetos pequenos de pé SOBRE O ASFALTO
// novo (poste, banco, árvore, placa, barraca...) entram na lista "sobre_asfalto" para serem desligados.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string P = "D:/Pipa Verse/Pipa-Verse/tools/malha/unity/";
    byte[] tipo; float[] alt; float X0, Z0, PASSO; int NX, NZ;
    using (var br = new System.IO.BinaryReader(System.IO.File.OpenRead(P + "rede_raster.bin"))) {
        X0 = br.ReadSingle(); Z0 = br.ReadSingle(); PASSO = br.ReadSingle(); NX = br.ReadInt32(); NZ = br.ReadInt32();
        tipo = br.ReadBytes(NX * NZ); var ab = br.ReadBytes(NX * NZ * 4); alt = new float[NX * NZ]; System.Buffer.BlockCopy(ab, 0, alt, 0, ab.Length);
    }
    int Cel(float x, float z) { int i = (int)((x - X0) / PASSO), j = (int)((z - Z0) / PASSO); return (i < 0 || j < 0 || i >= NX || j >= NZ) ? -1 : j * NX + i; }
    var cidade = GameObject.Find("ReeloCityBairros");
    string[] fora = { "MalhaViaria", "Floresta", "Chao_grama_cidade", "Chao_lago", "Chao_lago_margem", "Chao_riacho", "Lago_agua", "Riacho_agua", "Pedras_lago" };
    var lista = new List<MeshRenderer>();
    foreach (Transform c in cidade.transform) if (c.gameObject.activeInHierarchy && !fora.Contains(c.name)) lista.AddRange(c.GetComponentsInChildren<MeshRenderer>(false));
    var afetados = new List<(MeshRenderer r, Mesh m)>(); var sobre = new List<string>(); long triTot = 0, triHit = 0;
    using (var bw = new System.IO.BinaryWriter(System.IO.File.Create(P + "recorte.bin"))) {
        foreach (var r in lista) {
            var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue;
            var b = r.bounds; int cc = Cel(b.center.x, b.center.z);
            // objeto pequeno de pé em cima do asfalto novo (base na altura da pista)
            bool estrutura = System.Text.RegularExpressions.Regex.IsMatch(Caminho(r.transform), "Escada|Predio_|Corpo|Muro|Torre|Plataforma|Arquibancada", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (!estrutura && b.size.x < 25 && b.size.z < 25 && b.size.y > 0.4f && cc >= 0 && tipo[cc] == 1 && Mathf.Abs(b.min.y - alt[cc]) < 0.6f) { sobre.Add(Caminho(r.transform)); continue; }
            var m = mf.sharedMesh; var W = r.transform.localToWorldMatrix; var V = m.vertices; var Vw = new Vector3[V.Length];
            for (int i = 0; i < V.Length; i++) Vw[i] = W.MultiplyPoint3x4(V[i]);
            bool hit = false;
            for (int s = 0; s < m.subMeshCount && !hit; s++) {
                var T = m.GetTriangles(s);
                for (int k = 0; k < T.Length; k += 3) {
                    var c = (Vw[T[k]] + Vw[T[k + 1]] + Vw[T[k + 2]]) / 3f; int ci = Cel(c.x, c.z);
                    if (ci >= 0 && tipo[ci] > 0 && Mathf.Abs(c.y - alt[ci]) < 0.7f) { hit = true; break; }
                }
            }
            triTot += m.triangles.Length / 3; if (!hit) continue;
            // grava: caminho, nv, nsub, vertices mundo, uv0 (ou zeros), por submalha: n índices + índices
            var uv = m.uv; if (uv == null || uv.Length != V.Length) uv = new Vector2[V.Length];
            bw.Write(Caminho(r.transform)); bw.Write(V.Length); bw.Write(m.subMeshCount);
            foreach (var v in Vw) { bw.Write(v.x); bw.Write(v.y); bw.Write(v.z); }
            foreach (var u in uv) { bw.Write(u.x); bw.Write(u.y); }
            for (int s = 0; s < m.subMeshCount; s++) { var T = m.GetTriangles(s); bw.Write(T.Length); foreach (var t in T) bw.Write(t); triHit += T.Length / 3; }
            afetados.Add((r, m));
        }
    }
    System.IO.File.WriteAllText(P + "sobre_asfalto.txt", string.Join("\n", sobre));
    return $"renderers {lista.Count}, tris {triTot}; para recortar: {afetados.Count} objetos ({triHit} tris); de pé sobre o asfalto novo: {sobre.Count}. Ex.: " +
           string.Join(", ", afetados.Take(40).Select(a => a.r.name)) + " | sobre: " + string.Join(", ", sobre.Take(25).Select(s => s.Substring(s.LastIndexOf('/') + 1)));
}
static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
