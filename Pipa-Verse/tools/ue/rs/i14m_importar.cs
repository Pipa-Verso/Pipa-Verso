// ITEM 14 (lote 29/11, aprovado 02/12): roda FORA do Play, com a trava do Unity, DEPOIS de copiados o FBX, os pose_i14_*.json, o
// i14_carretel.json e os .cs (e compilado). Chama o importador que já existe (ImportarClipesGenies.ImportarMaosPipa: FBX como
// Humanoid, 8 takes -> clipes i14_*, pipa_parado/puxar_linha/recolher da base do Animator) e APAGA o que as animações novas
// substituíram: pose_empinar_lados.json, pose_recolher_pipa.json e genies_recolher_pipa.fbx (recolher de manivela).
using System.Linq;
using UnityEditor;

public static class Script
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        if (EditorApplication.isCompiling) return "COMPILANDO: rode de novo quando compilando=False";
        var t = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("PipaVerse.Editor.ImportarClipesGenies")).FirstOrDefault(x => x != null);
        var m = t != null ? t.GetMethod("ImportarMaosPipa") : null;
        if (m == null) return "ERRO: ImportarClipesGenies.ImportarMaosPipa ainda não compilado";
        var log = (string)m.Invoke(null, null);
        if (log == null || log.Contains("sem ")) return "ERRO no importador (nada apagado):\n" + log;
        foreach (var velho in new[] { "Assets/PipaVerse/Resources/pose_empinar_lados.json", "Assets/PipaVerse/Resources/pose_recolher_pipa.json",
                                      "Assets/PipaVerse/Animacoes/Genies/genies_recolher_pipa.fbx" })
            log += $"apagado {velho}: {AssetDatabase.DeleteAsset(velho)}\n";
        AssetDatabase.SaveAssets();
        foreach (var n in new[] { "pinca", "recolher", "puxada", "girar", "pegar_fio", "lancamento", "chegada", "emenda" })
        {
            var ta = AssetDatabase.LoadAssetAtPath<UnityEngine.TextAsset>("Assets/PipaVerse/Resources/pose_i14_" + n + ".json");
            log += $"pose_i14_{n}.json: {(ta != null ? ta.text.Length + " chars" : "FALTA")}\n";
        }
        var car = AssetDatabase.LoadAssetAtPath<UnityEngine.TextAsset>("Assets/PipaVerse/Resources/Pipa/i14_carretel.json");
        log += $"Pipa/i14_carretel.json: {(car != null ? car.text.Length + " chars" : "FALTA")}\n";
        return log;
    }
}
