using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

// Agente S (05/11): varre TODOS os renderers das cenas carregadas (inclui inativos) e lista slots com material
// nulo, shader nulo, Hidden/InternalErrorShader, shader não suportado ou shader fora do URP (Standard/Legacy).
// Agrupa por (caminho do objeto sem índice, origem do asset). Só lê: não altera nada.
public static class Script
{
    static string Caminho(Transform t)
    {
        var s = t.name; var p = t.parent; int n = 0;
        while (p != null && n < 4) { s = p.name + "/" + s; p = p.parent; n++; }
        return s;
    }

    public static string Run()
    {
        var sb = new StringBuilder();
        var grupos = new Dictionary<string, (int qtd, int ativos, string ex)>();
        int totalR = 0, ruins = 0;
        for (int si = 0; si < UnityEngine.SceneManagement.SceneManager.sceneCount; si++)
        {
            var cena = UnityEngine.SceneManagement.SceneManager.GetSceneAt(si);
            if (!cena.isLoaded) continue;
            sb.AppendLine("cena: " + cena.path);
            foreach (var raiz in cena.GetRootGameObjects())
            foreach (var r in raiz.GetComponentsInChildren<Renderer>(true))
            {
                totalR++;
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) { }
                var mats = r.sharedMaterials;
                string prob = null;
                if (mats.Length == 0) prob = "sem slots";
                for (int i = 0; i < mats.Length && prob == null; i++)
                {
                    var m = mats[i];
                    if (m == null) prob = "slot " + i + " NULO";
                    else if (m.shader == null) prob = "slot " + i + " shader NULO (" + m.name + ")";
                    else if (m.shader.name == "Hidden/InternalErrorShader") prob = "slot " + i + " InternalErrorShader (" + m.name + ")";
                    else if (!m.shader.isSupported) prob = "slot " + i + " shader nao suportado " + m.shader.name + " (" + m.name + ")";
                    else if (m.shader.name == "Standard" || m.shader.name.StartsWith("Legacy Shaders/") || m.shader.name == "Standard (Specular setup)")
                        prob = "slot " + i + " shader built-in " + m.shader.name + " (" + m.name + ")";
                }
                var mf = r.GetComponent<MeshFilter>();
                Mesh malha = mf != null ? mf.sharedMesh : (r is SkinnedMeshRenderer smr ? smr.sharedMesh : null);
                int sub = malha != null ? malha.subMeshCount : -1;
                if (prob == null && malha != null && mats.Length < sub && !(r is ParticleSystemRenderer)) prob = "menos slots (" + mats.Length + ") que submalhas (" + sub + ")";
                if (prob == null) continue;
                ruins++;
                string orig = malha != null ? AssetDatabase.GetAssetPath(malha) : "(sem malha)";
                if (string.IsNullOrEmpty(orig)) orig = "(malha gerada) " + (malha != null ? malha.name : "");
                var nomeLimpo = System.Text.RegularExpressions.Regex.Replace(r.name, @"[ _]?\(\d+\)$|\.\d+$", "");
                var chave = nomeLimpo + " | " + (malha != null ? malha.name : "-") + " | " + orig + " | " + prob;
                bool ativo = r.enabled && r.gameObject.activeInHierarchy;
                if (!grupos.TryGetValue(chave, out var g)) g = (0, 0, Caminho(r.transform));
                grupos[chave] = (g.qtd + 1, g.ativos + (ativo ? 1 : 0), g.ex);
            }
        }
        sb.AppendLine("renderers: " + totalR + "  com problema: " + ruins + "  grupos: " + grupos.Count);
        foreach (var kv in grupos.OrderByDescending(k => k.Value.qtd))
            sb.AppendLine(kv.Value.qtd + " (ativos " + kv.Value.ativos + ") :: " + kv.Key + " :: ex " + kv.Value.ex);
        var saida = Path.GetFullPath("../tools/agentes_2026-11-05/S_magenta/varredura_cena.txt");
        File.WriteAllText(saida, sb.ToString());
        return sb.Length > 6000 ? sb.ToString(0, 6000) + "\n...(ver " + saida + ")" : sb.ToString();
    }
}
