using UnityEngine; using UnityEditor; using System.Text;
public static class Script { public static string Run() {
    var sb = new StringBuilder(); sb.AppendLine($"play={EditorApplication.isPlaying}");
    foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
        if (!(r.name.StartsWith("Casa_G121") || r.name.StartsWith("Casa_G122") || r.name.StartsWith("Casa_G124") || r.name.StartsWith("Toldo_Casa_G124"))) continue;
        var mf = r.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : null;
        sb.AppendLine($"{r.name}: ativo={r.gameObject.activeInHierarchy} mesh={(m ? m.name : "null")} sub={(m ? m.subMeshCount : 0)} isPartOfStaticBatch={r.isPartOfStaticBatch} first={new SerializedObject(r).FindProperty("m_StaticBatchInfo.firstSubMesh")?.intValue} cnt={new SerializedObject(r).FindProperty("m_StaticBatchInfo.subMeshCount")?.intValue} pos={r.transform.position} rot={r.transform.eulerAngles} esc={r.transform.lossyScale} mats={r.sharedMaterials.Length}");
    }
    return sb.ToString();
} }
