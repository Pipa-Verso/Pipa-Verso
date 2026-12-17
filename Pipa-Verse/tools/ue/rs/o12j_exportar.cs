// 15/11/2026 (agente o12j — colisão das ruas/calçadas/estátua): SÓ LÊ. Abre a ReeloCity (se não estiver aberta), acha os
// MeshColliders cuja malha está entre as 305 recusadas pelo O12A (o12a/simplificar.tsv, res=fica) e grava, por malha distinta,
// posições + triângulos (espaço local) em tools/agentes_2026-11-12/o12j/malhas/<chave>.bin, e os usos (caminho, matriz) em
// o12j/usos.tsv. Não grava a cena; volta para a cena que estava aberta.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.SceneManagement;

public static class Script
{
    const string SAI = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12j/";
    static string Caminho(Transform t) { var sb = new StringBuilder(t.name); for (var p = t.parent; p != null; p = p.parent) sb.Insert(0, p.name + "/"); return sb.ToString(); }
    public static string Run()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
        var recus = new HashSet<string>();
        foreach (var l in File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12a/simplificar.tsv"))
        { var c = l.Split('\t'); if (c.Length > 2 && c[0] != "chave" && c[1] != "ok") recus.Add(c[0]); }
        Scene cena = default; string voltar = null;
        for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s.name == "ReeloCity" && s.isLoaded) cena = s; }
        if (!cena.IsValid())
        {
            var ativa = SceneManager.GetActiveScene();
            if (ativa.isDirty) return "ERRO: cena aberta (" + ativa.name + ") com mudança não gravada";
            voltar = ativa.path;
            cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single);
        }
        Directory.CreateDirectory(SAI + "malhas");
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        var usos = new StringBuilder("chave\tnomeMalha\tcaminho\tm00\tm01\tm02\tm03\tm10\tm11\tm12\tm13\tm20\tm21\tm22\tm23\n");
        var feitas = new HashSet<string>(); int nUsos = 0; long tri = 0;
        foreach (var mc in cena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MeshCollider>(true)))
        {
            var m = mc.sharedMesh; if (m == null) continue;
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out string guid, out long lid) || string.IsNullOrEmpty(guid)) continue;
            var k = guid + "_" + lid; if (!recus.Contains(k)) continue;
            var M = mc.transform.localToWorldMatrix;
            usos.Append(k).Append('\t').Append(m.name).Append('\t').Append(Caminho(mc.transform));
            for (int r = 0; r < 3; r++) for (int c = 0; c < 4; c++) usos.Append('\t').Append(M[r, c].ToString("R", ci));
            usos.Append('\n'); nUsos++;
            if (!feitas.Add(k)) continue;
            using (var arr = Mesh.AcquireReadOnlyMeshData(m))
            {
                var d = arr[0]; var v = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(v);
                using (var w = new BinaryWriter(File.Create(SAI + "malhas/" + k + ".bin")))
                {
                    w.Write(v.Length); foreach (var p in v) { w.Write(p.x); w.Write(p.y); w.Write(p.z); }
                    int tot = 0; for (int i = 0; i < d.subMeshCount; i++) if (d.GetSubMesh(i).topology == MeshTopology.Triangles) tot += d.GetSubMesh(i).indexCount;
                    w.Write(tot);
                    for (int i = 0; i < d.subMeshCount; i++)
                    {
                        if (d.GetSubMesh(i).topology != MeshTopology.Triangles) continue;
                        var idx = new Unity.Collections.NativeArray<int>(d.GetSubMesh(i).indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(idx, i);
                        foreach (var x in idx) w.Write(x); idx.Dispose();
                    }
                    tri += tot / 3;
                }
                v.Dispose();
            }
        }
        File.WriteAllText(SAI + "usos.tsv", usos.ToString(), new UTF8Encoding(false));
        string r2 = $"recusadas={recus.Count} exportadas={feitas.Count} ({tri:N0} tri) usos={nUsos} faltando={recus.Count(x => !feitas.Contains(x))}";
        if (voltar != null && !cena.isDirty) { EditorSceneManager.OpenScene(voltar, OpenSceneMode.Single); r2 += " | reaberta " + voltar; }
        else if (voltar != null) r2 += " | ATENÇÃO: ReeloCity ficou suja/aberta";
        File.WriteAllText(SAI + "exportar.txt", r2, new UTF8Encoding(false));
        return r2;
    }
}
