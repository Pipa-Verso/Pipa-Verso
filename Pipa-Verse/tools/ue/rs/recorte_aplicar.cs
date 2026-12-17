// [07/10/2026] Recorte das superfícies antigas sob a malha viária nova — passo 3 (aplicar no Unity).
// Lê tools/malha/unity/recorte_saida.bin (recortar.py): troca a malha de cada objeto pela recortada (salva em
// Cenario/ReeloCity/Recortes/, MeshCollider junto). Desliga (não apaga) os objetos de pé sobre o asfalto novo
// (sobre_asfalto.txt) e os prédios removidos; move os recuados (malha_viaria.json). Grava desfazer em recorte_desfazer.json.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string P = "D:/Pipa Verse/Pipa-Verse/tools/malha/unity/";
    const string A = "Assets/PipaVerse/Cenario/ReeloCity/Recortes";
    if (!AssetDatabase.IsValidFolder(A)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity", "Recortes");
    var desfazer = new JObject(); var malhasOrig = new JObject(); var desligados = new JArray(); var movidos = new JArray();
    int nTroca = 0, nFalta = 0; var faltam = new List<string>();
    var porCaminho = new Dictionary<string, Transform>();
    foreach (var r in GameObject.Find("ReeloCityBairros").GetComponentsInChildren<Transform>(true)) { var c = Cam(r); if (!porCaminho.ContainsKey(c)) porCaminho[c] = r; }
    AssetDatabase.StartAssetEditing();
    try {
        using (var br = new System.IO.BinaryReader(System.IO.File.OpenRead(P + "recorte_saida.bin"))) {
            while (br.BaseStream.Position < br.BaseStream.Length) {
                int L = br.ReadInt32(); var cam = System.Text.Encoding.UTF8.GetString(br.ReadBytes(L)); int nv = br.ReadInt32(), ns = br.ReadInt32();
                var vb = br.ReadBytes(nv * 12); var ub = br.ReadBytes(nv * 8); var subs = new List<int[]>();
                for (int s = 0; s < ns; s++) { int k = br.ReadInt32(); var ib = br.ReadBytes(k * 4); var ii = new int[k]; System.Buffer.BlockCopy(ib, 0, ii, 0, ib.Length); subs.Add(ii); }
                if (!porCaminho.TryGetValue(cam, out var t)) { nFalta++; faltam.Add(cam); continue; }
                var mf = t.GetComponent<MeshFilter>(); var W = t.worldToLocalMatrix;
                var V = new Vector3[nv]; var UV = new Vector2[nv];
                for (int i = 0; i < nv; i++) {
                    V[i] = W.MultiplyPoint3x4(new Vector3(System.BitConverter.ToSingle(vb, i * 12), System.BitConverter.ToSingle(vb, i * 12 + 4), System.BitConverter.ToSingle(vb, i * 12 + 8)));
                    UV[i] = new Vector2(System.BitConverter.ToSingle(ub, i * 8), System.BitConverter.ToSingle(ub, i * 8 + 4));
                }
                var orig = mf.sharedMesh; malhasOrig[cam] = AssetDatabase.GetAssetPath(orig) + "#" + orig.name;
                var m = new Mesh { name = orig.name + "_recorte", indexFormat = nv > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                m.SetVertices(V); m.SetUVs(0, UV); m.subMeshCount = ns; for (int s = 0; s < ns; s++) m.SetTriangles(subs[s], s, false);
                m.RecalculateNormals(); m.RecalculateBounds(); m.RecalculateTangents();
                string arq = A + "/" + System.Text.RegularExpressions.Regex.Replace(cam.Replace("ReeloCityBairros/", ""), @"[^\w\-]", "_") + ".asset";
                if (AssetDatabase.LoadAssetAtPath<Mesh>(arq) != null) AssetDatabase.DeleteAsset(arq);
                AssetDatabase.CreateAsset(m, arq);
                mf.sharedMesh = m; var mc = t.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = m;
                nTroca++;
            }
        }
    } finally { AssetDatabase.StopAssetEditing(); }
    // objetos de pé no asfalto novo
    foreach (var cam in System.IO.File.ReadAllLines(P + "sobre_asfalto.txt")) if (porCaminho.TryGetValue(cam.Trim(), out var t) && t.gameObject.activeSelf) { t.gameObject.SetActive(false); desligados.Add(cam.Trim()); }
    // prédios removidos / recuados (nomes da planta: Centro_<nome>)
    var J = JObject.Parse(System.IO.File.ReadAllText(P + "malha_viaria.json")); var centro = GameObject.Find("ReeloCityBairros/Bairro_Centro").transform;
    Transform Achar(string n) { n = n.StartsWith("Centro_") ? n.Substring(7) : n; n = n.StartsWith("Torre_") ? n.Substring(6) : n;
        return centro.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.parent == centro && (x.name == n || x.name.StartsWith(n + ".") || x.name.StartsWith("Torre_" + n))); }
    var semAchar = new List<string>();
    foreach (var r in (JArray)J["_predios_removidos"]) { if ((string)r[1] != "Centro") continue; var t = Achar((string)r[0]); if (t) { t.gameObject.SetActive(false); desligados.Add(Cam(t)); } else semAchar.Add((string)r[0]); }
    foreach (var r in (JArray)J["_predios_recuados"]) { if ((string)r[1] != "Centro") continue; var t = Achar((string)r[0]);
        if (t) { var d = new Vector3((float)r[3], 0, (float)r[4]); t.position += d; movidos.Add(new JArray(Cam(t), d.x, d.z)); } else semAchar.Add((string)r[0]); }
    desfazer["malhas"] = malhasOrig; desfazer["desligados"] = desligados; desfazer["movidos"] = movidos;
    System.IO.File.WriteAllText(P + "recorte_desfazer.json", desfazer.ToString());
    AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(centro.gameObject.scene);
    return $"malhas recortadas: {nTroca} (sem achar {nFalta}: {string.Join(",", faltam.Take(5))}); desligados {desligados.Count}; prédios recuados {movidos.Count}; prédios sem achar: {string.Join(",", semAchar)}";
}
static string Cam(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
