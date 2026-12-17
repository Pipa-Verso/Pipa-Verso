var sb = new System.Text.StringBuilder();
foreach (var rn in new[] { "MataEncosta", "Vasos", "ModelosCenario" })
{
    var go = UnityEngine.GameObject.Find(rn); if (go == null) continue;
    var fontes = new System.Collections.Generic.Dictionary<string, int>(); int n = 0, semFonte = 0, comb = 0;
    foreach (var mf in go.GetComponentsInChildren<UnityEngine.MeshFilter>(false))
    {
        n++; var m = mf.sharedMesh; if (m != null && m.name.StartsWith("Combined")) comb++;
        var src = UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(mf);
        var sm = src != null ? src.sharedMesh : (m != null && !m.name.StartsWith("Combined") ? m : null);
        if (sm == null) { semFonte++; continue; }
        string k = UnityEditor.AssetDatabase.GetAssetPath(sm) + "|" + sm.name + "|" + sm.vertexCount;
        fontes[k] = fontes.ContainsKey(k) ? fontes[k] + 1 : 1;
    }
    sb.AppendLine(rn + ": filtros=" + n + " combinados=" + comb + " semFonte=" + semFonte + " fontesUnicas=" + fontes.Count);
    int i = 0; foreach (var kv in fontes) { if (i++ > 12) break; sb.AppendLine("   " + kv.Value + "x " + kv.Key); }
    var t0 = go.transform.childCount > 0 ? go.transform.GetChild(0) : null;
    if (t0 != null) sb.AppendLine("   ex: " + t0.name + " pos=" + t0.position.ToString("F2") + " rot=" + t0.eulerAngles.ToString("F1") + " esc=" + t0.lossyScale.ToString("F2") + " filhos=" + t0.childCount);
}
return sb.ToString();
