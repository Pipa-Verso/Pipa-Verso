using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.IO; using System.Collections.Generic;
// Tira das AberturasInstanciadas os vasos e janelas antigas que caíam nas frentes/dentro das 3 lojas novas (pedido 08/10: nada de
// vasos na frente dos estabelecimentos). Reescreve o .bytes sem essas matrizes (backup .bak) e recarrega. Também desliga as tiras
// velhas da marquise (Vila_Rua/Objeto_65_Liso e Objeto_67_Liso).
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: Unity em Play";
    var sb = new StringBuilder();
    // zonas: calçada + fachada + dentro das lojas, até 3,9 m de altura (o terraço da laje fica de fora)
    var zonas = new[] { new Bounds(new Vector3(14f, 1.95f, 55.5f), new Vector3(10.6f, 3.9f, 9f)), new Bounds(new Vector3(25f, 1.95f, 55.5f), new Vector3(10.6f, 3.9f, 9f)), new Bounds(new Vector3(38.65f, 1.95f, 55.2f), new Vector3(6.6f, 3.9f, 8f)) };
    foreach (var ab in Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsSortMode.None)) {
        string cam = AssetDatabase.GetAssetPath(ab.Dados); var b = ab.Dados.bytes; int p = 0; int tirados = 0;
        var saida = new MemoryStream(); var w = new BinaryWriter(saida);
        for (int q = 0; q < ab.Pecas.Length && p < b.Length; q++) {
            int n = System.BitConverter.ToInt32(b, p); p += 4; var fica = new List<byte[]>();
            for (int i = 0; i < n; i++) {
                var bloco = new byte[64]; System.Array.Copy(b, p, bloco, 0, 64);
                var pos = new Vector3(System.BitConverter.ToSingle(b, p + 12), System.BitConverter.ToSingle(b, p + 28), System.BitConverter.ToSingle(b, p + 44)); p += 64;
                bool sai = false; foreach (var z in zonas) if (z.Contains(pos)) sai = true;
                if (sai) { tirados++; sb.AppendLine($"  {ab.name} peça {q} '{ab.Pecas[q].Perto?.name}' em {pos}"); } else fica.Add(bloco);
            }
            w.Write(fica.Count); foreach (var f in fica) w.Write(f);
        }
        if (p < b.Length) w.Write(b, p, b.Length - p);
        if (tirados > 0) {
            var full = Path.GetFullPath(cam); if (!File.Exists(full + ".bak_lojas")) File.Copy(full, full + ".bak_lojas");
            File.WriteAllBytes(full, saida.ToArray()); AssetDatabase.ImportAsset(cam); ab.Carregar();
        }
        sb.AppendLine($"{ab.name}: {tirados} instâncias tiradas");
    }
    var rua = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua").transform;
    foreach (var n in new[] { "Objeto_65_Liso", "Objeto_67_Liso" }) { var t = rua.Find(n); if (t) { t.gameObject.SetActive(false); sb.AppendLine(n + " desligado"); } }
    var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
    return sb.ToString();
} }
