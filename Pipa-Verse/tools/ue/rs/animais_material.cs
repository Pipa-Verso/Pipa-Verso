// Material URP Lit para os cães (o do kit é Standard/built-in e não renderiza no URP) e aplica nas variantes de Resources/Animais/Caes.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
    public static string Run() {
        var sb = new StringBuilder($"play={EditorApplication.isPlaying}\n"); string kit = "Assets/Bublisher/3D Stylized Animated Dogs Kit/";
        string pasta = "Assets/PipaVerse/Materiais/Animais"; if (!AssetDatabase.IsValidFolder(pasta)) AssetDatabase.CreateFolder("Assets/PipaVerse/Materiais", "Animais");
        var original = AssetDatabase.LoadAssetAtPath<Material>(kit + "Materials/3D Stylized Animated Dogs Kit.mat");
        var cor = AssetDatabase.LoadAssetAtPath<Texture2D>(kit + "Textures/3D Stylized Animated Dogs Kit - BaseColor.png");
        var met = AssetDatabase.LoadAssetAtPath<Texture2D>(kit + "Textures/3D Stylized Animated Dogs Kit - MetallicSmoothness.png");
        string caminhoNormal = kit + "Textures/3D Stylized Animated Dogs Kit - Normal.png";
        var imp = (TextureImporter)AssetImporter.GetAtPath(caminhoNormal);
        if (imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); sb.AppendLine("normal reimportada como NormalMap"); }
        var nor = AssetDatabase.LoadAssetAtPath<Texture2D>(caminhoNormal);
        string cm = pasta + "/Caes_URP.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(cm);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, cm); }
        m.shader = Shader.Find("Universal Render Pipeline/Lit");
        m.SetTexture("_BaseMap", cor); m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_MetallicGlossMap", met); m.SetFloat("_Smoothness", 1f); m.SetFloat("_WorkflowMode", 1f); m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.SetTexture("_BumpMap", nor); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(m);
        sb.AppendLine($"material {cm} cor={cor != null} met={met != null} normal={nor != null} shaderOriginal={original.shader.name}");
        foreach (var nome in new[]{"chihuahua","corgi","cur","germanshepherd","pug"}) {
            string pv = "Assets/PipaVerse/Resources/Animais/Caes/" + nome + ".prefab";
            var raiz = PrefabUtility.LoadPrefabContents(pv); int n = 0;
            foreach (var r in raiz.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterials = r.sharedMaterials.Select(_ => m).ToArray(); n++; }
            PrefabUtility.SaveAsPrefabAsset(raiz, pv, out bool ok); PrefabUtility.UnloadPrefabContents(raiz);
            sb.AppendLine($"  {nome}: {n} renderers, salvo={ok}");
        }
        // em Play: troca também nos cães que já estão na cena
        int vivos = 0;
        if (EditorApplication.isPlaying) { var g = GameObject.Find("AnimaisCidade"); if (g) foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterials = r.sharedMaterials.Select(_ => m).ToArray(); vivos++; } }
        sb.AppendLine("renderers trocados na cena em Play: " + vivos);
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }
}
