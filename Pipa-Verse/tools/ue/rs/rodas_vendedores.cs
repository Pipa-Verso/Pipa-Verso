// 17/10/2026 (lojas_rodas): um vendedor atrás do balcão de cada Reelo Bikes / Reelo Skate (6), copiado do "Vendedor da loja de
// pipas" (Personagem + MoradorInfo parado); o corpo Genies vem da ficha Resources/GeniesNpcs/<slug do nome> (camisa da loja).
// Lugar: atrás do balcão virado (x +3,2; −3,42 da porta), de frente para a porta. Idempotente; salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: Unity em Play";
    var sb = new StringBuilder();
    var modelo = GameObject.Find("Moradores/Vendedor da loja de pipas"); if (!modelo) return "sem modelo";
    var raiz = GameObject.Find("Lojas_Rodas");
    foreach (Transform pf in raiz.transform) {
        if (!pf.name.StartsWith("PF_loja_")) continue;
        string loja = pf.name.Contains("bikes") ? "Bikes" : "Skate";
        string bairro = pf.name.EndsWith("_vila") ? "Vila" : pf.name.EndsWith("_laje") ? "Laje" : "Centro";
        string nome = $"Vendedor da Reelo {loja} {bairro}";
        var velho = GameObject.Find("Moradores/" + nome); if (velho) Object.DestroyImmediate(velho);
        var go = Object.Instantiate(modelo, modelo.transform.parent); go.name = nome;
        var p = pf.TransformPoint(new Vector3(3.2f, 0f, -3.42f));
        if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var h, 3f, ~0, QueryTriggerInteraction.Ignore)) p.y = h.point.y;
        go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(pf.forward, Vector3.up));
        bool fichaOk = Resources.Load<TextAsset>("GeniesNpcs/" + PipaVerse.Avatares.NpcsGenies.Slug(nome)) != null;
        sb.AppendLine($"{nome}: {p} olhando {pf.forward} ficha={(fichaOk ? "ok" : "FALTOU")}");
    }
    EditorSceneManager.MarkSceneDirty(raiz.scene); EditorSceneManager.SaveScene(raiz.scene);
    return sb.ToString();
} }
