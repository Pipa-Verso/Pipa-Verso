// Só leitura: amostra o clipe Andar do prefab e mede a sola (vértices mais baixos de cada pé) por quadro.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
    var sb = new StringBuilder(); var cena = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Resources/Animais/Gatos/Gato_Laranjado.prefab"), cena);
    var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>().First(r => !r.name.StartsWith("Olho")); var mod = go.transform.Find("Modelo").gameObject;
    var clip = AssetDatabase.LoadAllAssetsAtPath("Assets/PipaVerse/Animais/Gato/Gato.fbx").OfType<AnimationClip>().First(c => c.name == "Andar");
    var m = new Mesh(); Vector3[] ant = null; int[] sola = null;
    for (int f = 0; f <= 18; f++) {
        clip.SampleAnimation(mod, f / 24f); smr.BakeMesh(m, true); var vs = m.vertices.Select(v => smr.transform.TransformPoint(v)).ToArray();
        if (sola == null) sola = Enumerable.Range(0, vs.Length).Where(i => vs[i].y < 0.004f && vs[i].x > 0.01f && vs[i].z < -0.05f).ToArray();   // sola do pé esquerdo (+x) no quadro 0 (apoio)
        float ymin = sola.Min(i => vs[i].y); string av = ant != null ? $" avanço z {(sola.Average(i => vs[i].z - ant[i].z)) * 1000:+0.00;-0.00} mm" : "";
        sb.AppendLine($"q{f:2d} sola E y mín {ymin * 1000:+0.0;-0.0} mm{av}"); ant = vs;
    }
    UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(cena); return sb.ToString();
} }
