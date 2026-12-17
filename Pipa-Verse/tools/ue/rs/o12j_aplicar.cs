// 15/11/2026 (agente o12j): colisão nova e leve das peças recusadas pelo O12A (ruas, calçadas, prédios...), feita fora do Unity
// (tools/agentes_2026-11-12/o12j: reconstrução por planos + paredes do meio-fio, conferida no Blender a <= 2 cm).
// MODO (o12j/modo.txt): "malhas"  = cria/atualiza Assets/PipaVerse/Otimizado/ColisaoO12J/<chave>.asset a partir de o12j/novas/<chave>.bin
//                                   (só as da lista o12j/aceitas.txt; só posições+triângulos, não legível). Não mexe em cena.
//                       "aplicar" = abre a ReeloCity e troca SÓ o sharedMesh dos MeshColliders cuja malha (guid_localId) está na
//                                   lista; nome, camada, material físico e o visual (MeshFilter/Renderer) não mudam. Grava a cena.
// Recusa rodar em Play/compilando e recusa aplicar sobre cena com mudança não gravada.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text;
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.SceneManagement;

public static class Script
{
    const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12j/";
    const string PASTA = "Assets/PipaVerse/Otimizado/ColisaoO12J";
    static string Caminho(Transform t) { var sb = new StringBuilder(t.name); for (var p = t.parent; p != null; p = p.parent) sb.Insert(0, p.name + "/"); return sb.ToString(); }

    public static string Run()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
        string modo = File.Exists(D + "modo.txt") ? File.ReadAllText(D + "modo.txt").Trim() : "nada";
        var aceitas = File.ReadAllLines(D + "aceitas.txt").Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
        if (modo == "malhas") return Malhas(aceitas);
        if (modo == "aplicar") return Aplicar(new HashSet<string>(aceitas));
        return "ERRO: modo.txt = " + modo;
    }

    static string Malhas(List<string> aceitas)
    {
        if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Otimizado", "ColisaoO12J");
        int n = 0; long tri = 0; var sb = new StringBuilder();
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var k in aceitas)
            {
                var b = File.ReadAllBytes(D + "novas/" + k + ".bin");
                int nv = BitConverter.ToInt32(b, 0); var V = new Vector3[nv];
                for (int i = 0; i < nv; i++) V[i] = new Vector3(BitConverter.ToSingle(b, 4 + i * 12), BitConverter.ToSingle(b, 8 + i * 12), BitConverter.ToSingle(b, 12 + i * 12));
                int o = 4 + nv * 12; int ni = BitConverter.ToInt32(b, o); var T = new int[ni];
                Buffer.BlockCopy(b, o + 4, T, 0, ni * 4);
                var m = new Mesh { name = k + "_col_o12j", indexFormat = nv > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                m.SetVertices(V); m.SetTriangles(T, 0); m.RecalculateBounds();
                var cam = PASTA + "/" + k + ".asset";
                var velho = AssetDatabase.LoadAssetAtPath<Mesh>(cam);
                if (velho != null) { EditorUtility.CopySerialized(m, velho); m = velho; }
                else AssetDatabase.CreateAsset(m, cam);
                var so = new SerializedObject(m); var pr = so.FindProperty("m_IsReadable");
                if (pr != null) { pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); }
                EditorUtility.SetDirty(m); n++; tri += ni / 3;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); AssetDatabase.SaveAssets(); }
        var r = $"malhas: {n} gravadas em {PASTA} ({tri:N0} tri)";
        File.WriteAllText(D + "malhas_unity.txt", r, new UTF8Encoding(false));
        return r;
    }

    static string Aplicar(HashSet<string> aceitas)
    {
        Scene cena = default; string voltar = null;
        for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s.name == "ReeloCity" && s.isLoaded) cena = s; }
        if (!cena.IsValid())
        {
            var ativa = SceneManager.GetActiveScene();
            if (ativa.isDirty) return "ERRO: cena aberta (" + ativa.name + ") com mudança não gravada";
            voltar = ativa.path;
            cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single);
        }
        if (cena.isDirty) return "ERRO: ReeloCity com mudança não gravada (de outro agente?) — não aplico por cima";
        var novas = new Dictionary<string, Mesh>(); int falta = 0;
        foreach (var k in aceitas) { var m = AssetDatabase.LoadAssetAtPath<Mesh>(PASTA + "/" + k + ".asset"); if (m != null) novas[k] = m; else falta++; }
        if (falta > 0) return $"ERRO: {falta} malhas da lista sem o .asset — rode o modo 'malhas' antes";
        var lista = new StringBuilder("caminho\tchave\ttriAntes\ttriDepois\n"); int troc = 0; long a = 0, d = 0; var usadas = new HashSet<string>();
        foreach (var mc in cena.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MeshCollider>(true)))
        {
            var m = mc.sharedMesh; if (m == null) continue;
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out string guid, out long lid) || string.IsNullOrEmpty(guid)) continue;
            var k = guid + "_" + lid; if (!novas.TryGetValue(k, out var nm)) continue;
            int ta = 0; for (int s = 0; s < m.subMeshCount; s++) ta += (int)m.GetIndexCount(s) / 3;
            int td = (int)nm.GetIndexCount(0) / 3;
            Undo.RecordObject(mc, "o12j colisão"); mc.sharedMesh = nm; troc++; usadas.Add(k);
            a += ta; d += td;
            lista.Append(Caminho(mc.transform)).Append('\t').Append(k).Append('\t').Append(ta).Append('\t').Append(td).Append('\n');
        }
        File.WriteAllText(D + "aplicadas.tsv", lista.ToString(), new UTF8Encoding(false));
        EditorSceneManager.MarkSceneDirty(cena);
        bool ok = EditorSceneManager.SaveScene(cena);
        var r = $"aplicar: {troc} MeshColliders trocados ({usadas.Count} malhas distintas de {aceitas.Count}); tri por uso {a:N0} -> {d:N0}; gravou={ok}";
        if (voltar != null && !cena.isDirty) { EditorSceneManager.OpenScene(voltar, OpenSceneMode.Single); r += " | reaberta " + voltar; }
        File.WriteAllText(D + "aplicar.txt", r, new UTF8Encoding(false));
        return r;
    }
}
