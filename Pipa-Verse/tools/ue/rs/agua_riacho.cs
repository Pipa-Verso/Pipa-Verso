// Material proprio da agua do riacho (rasa e correndo): sem a faixa de espuma do lago (que cobria o riacho inteiro), mais escura e mais opaca.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script {
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        var lago = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Agua/AguaLago.mat");
        string p = "Assets/PipaVerse/Agua/AguaRiacho.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(lago) { name = "AguaRiacho" }; AssetDatabase.CreateAsset(m, p); }
        m.CopyPropertiesFromMaterial(lago);
        m.SetFloat("_ProfEspuma", 0.03f); m.SetFloat("_ProfCor", 0.5f); m.SetFloat("_ProfOpaca", 0.45f); m.SetFloat("_AlfaMin", 0.35f);
        m.SetColor("_CorRasa", new Color(0.20f, 0.30f, 0.26f, 1f)); m.SetColor("_CorFunda", new Color(0.05f, 0.11f, 0.10f, 1f));
        m.SetFloat("_ForcaNormal", 0.45f); m.SetFloat("_EscalaNormal1", 4f); m.SetFloat("_EscalaNormal2", 1.6f);
        m.SetVector("_VelNormal1", new Vector4(0.6f, 0.25f, 0, 0)); m.SetVector("_VelNormal2", new Vector4(0.35f, 0.5f, 0, 0));
        EditorUtility.SetDirty(m); AssetDatabase.SaveAssets();
        var r = GameObject.Find("ReeloCityBairros").GetComponentsInChildren<MeshRenderer>(true).First(x => x.name == "Riacho_agua"); r.sharedMaterial = m;
        EditorSceneManager.MarkSceneDirty(r.gameObject.scene); EditorSceneManager.SaveScene(r.gameObject.scene);
        return "riacho com AguaRiacho; cena salva";
    }
}
