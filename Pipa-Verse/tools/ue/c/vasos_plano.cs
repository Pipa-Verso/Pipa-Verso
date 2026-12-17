using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using PipaVerse;

// Modo de edição. Cria as malhas/prefabs "lado plano" (Blender: Resources/Visuals/foliage_*_plano.fbx) e troca por eles
// os vasos listados em vasos_pendentes.txt, virando o lado plano para a parede. Depois mede de novo.
public static class Script
{
    const string Pasta = "Assets/PipaVerse/Cenario/vasos";
    static readonly (string fbx, string malha, string prefab, string tipo)[] Tipos =
    {
        ("foliage_bush_plano", "malha_folhagem_plano", "vaso_folhagem_plano", "vaso_folhagem"),
        ("foliage_palm_plano", "malha_palma_plano", "vaso_palmeirinha_plano", "vaso_palmeirinha"),
        ("foliage_shrub_plano", "malha_arbusto_plano", "vaso_arbusto_plano", "vaso_arbusto"),
    };

    static Mesh MalhaBlender(string nome, string cache)
    {
        var caminho = $"Assets/PipaVerse/Resources/Visuals/{nome}.fbx";
        AssetDatabase.ImportAsset(caminho, ImportAssetOptions.ForceSynchronousImport);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(caminho);
        var source = model.GetComponentInChildren<MeshFilter>(true);
        var baked = Object.Instantiate(source.sharedMesh);
        var matrix = model.transform.worldToLocalMatrix * source.transform.localToWorldMatrix;
        var vertices = baked.vertices;
        for (int i = 0; i < vertices.Length; i++) vertices[i] = matrix.MultiplyPoint3x4(vertices[i]);
        baked.vertices = vertices; baked.RecalculateBounds();
        var lift = 0.43f - baked.bounds.min.y;
        for (int i = 0; i < vertices.Length; i++) vertices[i].y += lift;
        baked.vertices = vertices; baked.RecalculateNormals(); baked.RecalculateBounds();
        var dst = $"{Pasta}/{cache}.asset";
        AssetDatabase.DeleteAsset(dst); AssetDatabase.CreateAsset(baked, dst);
        return AssetDatabase.LoadAssetAtPath<Mesh>(dst);
    }

    /// <summary>Direção horizontal (local da malha) do lado plano: a de menor alcance a partir do caule.</summary>
    static Vector3 LadoPlano(Mesh m)
    {
        var dirs = new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
        Vector3 melhor = Vector3.left; float menor = float.MaxValue;
        foreach (var d in dirs)
        {
            float alc = 0f; foreach (var v in m.vertices) alc = Mathf.Max(alc, Vector3.Dot(v, d));
            if (alc < menor) { menor = alc; melhor = d; }
        }
        return melhor;
    }

    static float Pior(Transform v)
    {
        float pior = 0f;
        foreach (var mf in v.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.name != "planta" || mf.sharedMesh == null) continue;
            var M = mf.transform.localToWorldMatrix; var vs = mf.sharedMesh.vertices;
            for (int i = 0; i < vs.Length; i += 2)
            {
                var w = M.MultiplyPoint3x4(vs[i]); var o = new Vector3(v.position.x, w.y, v.position.z);
                if (!Physics.Linecast(o, w, out var h, Tri.MascaraCamera, QueryTriggerInteraction.Ignore)) continue;
                if (h.collider.transform.root.name == "Vasos" || h.collider.transform.IsChildOf(v)) continue;
                if (h.normal.y > 0.7f && h.point.y < v.position.y + 0.12f) continue;
                if (h.collider.transform.root.name == "ChaoIrregular" || h.collider.name == "Cuboid_0") continue;
                pior = Mathf.Max(pior, Vector3.Distance(h.point, w));
            }
        }
        return pior;
    }

    public static string Run()
    {
        var sb = new StringBuilder();
        var prefabs = new Dictionary<string, GameObject>(); var lados = new Dictionary<string, Vector3>();
        foreach (var (fbx, malha, prefab, tipo) in Tipos)
        {
            var m = MalhaBlender(fbx, malha);
            var original = AssetDatabase.LoadAssetAtPath<GameObject>($"{Pasta}/{tipo}.prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(original);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = prefab;
            var planta = go.GetComponentsInChildren<MeshFilter>().First(x => x.name == "planta");
            planta.sharedMesh = m;
            var p = PrefabUtility.SaveAsPrefabAsset(go, $"{Pasta}/{prefab}.prefab");
            Object.DestroyImmediate(go);
            prefabs[tipo] = p; lados[tipo] = LadoPlano(m);
            sb.AppendLine($"{prefab}: {m.vertexCount} vértices, lado plano local={lados[tipo]}");
        }
        var raiz = GameObject.Find("Vasos").transform;
        int trocados = 0, ainda = 0;
        foreach (var linha in File.ReadAllLines(Path.GetFullPath("../production/qa/evidence/cena-2026-09-30/vasos_pendentes.txt")))
        {
            var c = linha.Split('\t'); if (c.Length < 6) continue;
            // o F3/F2 saiu com vírgula decimal (pt-BR): cada número é -?d+,d+
            float N(string s) => float.Parse(s.Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture);
            var pos = new Vector3(N(c[1]), N(c[2]), N(c[3]));
            var nn = System.Text.RegularExpressions.Regex.Matches(c[5], @"-?\d+,\d+");
            var normal = new Vector3(N(nn[0].Value), 0f, N(nn[1].Value)).normalized;
            Transform alvo = null; float md = 0.05f;
            foreach (Transform t in raiz) { float d = Vector3.Distance(t.position, pos); if (d < md) { md = d; alvo = t; } }
            if (alvo == null) { sb.AppendLine("não achei " + linha); continue; }
            string tipo = alvo.name.Replace("_plano", "");
            if (!prefabs.ContainsKey(tipo)) { sb.AppendLine("tipo desconhecido " + tipo); continue; }
            var novo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[tipo], raiz);
            novo.transform.position = alvo.position; novo.transform.localScale = alvo.localScale;
            // lado plano voltado para a parede (normal aponta da parede para o vaso)
            var lado = lados[tipo]; var querer = -normal;
            float yaw = Mathf.Atan2(querer.x, querer.z) - Mathf.Atan2(lado.x, lado.z);
            novo.transform.rotation = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
            var col = alvo.GetComponent<CapsuleCollider>();
            var nc = novo.GetComponent<CapsuleCollider>();
            if (nc == null) nc = novo.AddComponent<CapsuleCollider>();
            if (col != null) { nc.radius = col.radius; nc.center = col.center; nc.height = col.height; nc.direction = col.direction; }
            else { nc.radius = 0.48f; nc.center = new Vector3(0f, 0.48f, 0f); nc.height = 0.96f; nc.direction = 1; }
            foreach (var t in novo.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            novo.transform.SetSiblingIndex(alvo.GetSiblingIndex());
            Object.DestroyImmediate(alvo.gameObject);
            Physics.SyncTransforms();
            float p = Pior(novo.transform);
            // ajuste fino do giro se sobrar algo
            if (p > 0.01f)
            {
                var r0 = novo.transform.rotation; float melhor = p; var mr = r0;
                foreach (var g in new[] { -25f, -15f, -8f, 8f, 15f, 25f })
                {
                    novo.transform.rotation = r0 * Quaternion.Euler(0f, g, 0f); Physics.SyncTransforms();
                    float q = Pior(novo.transform); if (q < melhor) { melhor = q; mr = novo.transform.rotation; }
                }
                novo.transform.rotation = mr; Physics.SyncTransforms(); p = melhor;
            }
            trocados++; if (p > 0.01f) ainda++;
            sb.AppendLine($"{novo.name} {pos:F1} resto={p * 100:F1}cm");
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        sb.AppendLine($"trocados={trocados} ainda com resto>1cm={ainda}");
        return sb.ToString();
    }
}
