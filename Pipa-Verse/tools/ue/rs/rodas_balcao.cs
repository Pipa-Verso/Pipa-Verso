// 17/10/2026 (lojas_rodas): balcão do caixa virado (frente decorada para a porta, vendedor atrás) — depois de reimportar os FBX
// pelo rodas_importar.cs, acerta as caixas de colisão do balcão nas 6 lojas pelo JSON novo e salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Text; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: Unity em Play";
    const string ORIG = "D:/Pipa Verse/Pipa-Verse/tools/lojas_rodas/unity_export/";
    var sb = new StringBuilder(); var raiz = GameObject.Find("Lojas_Rodas"); if (!raiz) return "sem Lojas_Rodas";
    foreach (Transform pf in raiz.transform) {
        if (!pf.name.StartsWith("PF_loja_")) continue;
        string alvo = (pf.name.Contains("bikes") ? "ReeloBikes" : "ReeloSkate") + (pf.name.EndsWith("_centro") ? "_Centro" : "");
        var J = JObject.Parse(File.ReadAllText(ORIG + alvo + ".json")); var col = pf.Find("Colisores"); int n = 0;
        foreach (var c in J["colisores"]) {
            string nome = (string)c["nome"]; if (!nome.StartsWith("Collider_Loja_Balcao_Caixa")) continue;
            var t = col ? col.Find(nome) : null; var bc = t ? t.GetComponent<BoxCollider>() : null; if (!bc) { sb.AppendLine($"  {pf.name}: faltou {nome}"); continue; }
            var a = c["min"]; var b = c["max"];
            var mn = new Vector3((float)a[0], (float)a[1], (float)a[2]); var mx = new Vector3((float)b[0], (float)b[1], (float)b[2]);
            bc.center = (mn + mx) / 2f; bc.size = mx - mn; n++;
        }
        var det = pf.GetComponentsInChildren<MeshFilter>(true); string malha = "";
        foreach (var mf in det) if (mf.name.StartsWith("SM_Interior_Detalhes")) malha = mf.sharedMesh ? mf.sharedMesh.vertexCount.ToString() : "nula";
        sb.AppendLine($"{pf.name} ({alvo}): {n} colisores do balcão; Interior_Detalhes {malha} vértices");
    }
    EditorSceneManager.MarkSceneDirty(raiz.scene); EditorSceneManager.SaveScene(raiz.scene);
    return sb.ToString();
} }
