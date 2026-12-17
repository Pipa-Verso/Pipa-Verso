string P = "Assets/BluBlu Games/Low Poly Forest Mini Pack/Prefabs/"; string D = "Assets/PipaVerse/Cenario/MataEncosta/";
var casca = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(D + "mata_casca.mat");
var fa = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(D + "mata_folha_A.mat");
var fb = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(D + "mata_folha_B.mat");
var velho = UnityEngine.GameObject.Find("MataTeste"); if (velho) UnityEngine.Object.DestroyImmediate(velho);
var raiz = new UnityEngine.GameObject("MataTeste");
string[] tipos = { "SM_Tree_Green", "SM_Tree_Color", "SM_Tree_Color_2", "SM_Bush_01", "SM_FoliageBush_01" };
var sb = new System.Text.StringBuilder();
for (int i = 0; i < tipos.Length; i++)
{
    var pf = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(P + tipos[i] + ".prefab");
    var go = (UnityEngine.GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(pf); go.transform.SetParent(raiz.transform);
    var pos = new UnityEngine.Vector3(-24 + i * 12f, 100f, -125f);
    if (UnityEngine.Physics.Raycast(pos, UnityEngine.Vector3.down, out var h, 200f)) pos.y = h.point.y;
    go.transform.position = pos;
    foreach (var r in go.GetComponentsInChildren<UnityEngine.Renderer>(true))
    {
        var ms = r.sharedMaterials;
        for (int k = 0; k < ms.Length; k++)
        {
            string n = ms[k] ? ms[k].name : "";
            if (n.Contains("Bark")) ms[k] = casca; else if (n.Contains("Leaves_A") || n.Contains("Bush")) ms[k] = fa; else if (n.Contains("Leaves_B") || n.Contains("Willow")) ms[k] = fb;
            sb.Append(tipos[i] + ":" + n + " ");
        }
        r.sharedMaterials = ms;
    }
    var b = go.GetComponentInChildren<UnityEngine.Renderer>().bounds; sb.Append(" alt=" + b.size.y.ToString("F1") + " | ");
}
string Foto(string nome, UnityEngine.Vector3 pos, UnityEngine.Vector3 alvo, float fov)
{
    var go = new UnityEngine.GameObject("CamFoto"); var cam = go.AddComponent<UnityEngine.Camera>();
    cam.transform.position = pos; cam.transform.LookAt(alvo); cam.fieldOfView = fov; cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f;
    var rt = new UnityEngine.RenderTexture(1600, 900, 24); cam.targetTexture = rt; var prev = UnityEngine.RenderTexture.active;
    string p = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/morro/" + nome + ".png";
    cam.Render(); UnityEngine.RenderTexture.active = rt; var tex = new UnityEngine.Texture2D(1600, 900, UnityEngine.TextureFormat.RGB24, false); tex.ReadPixels(new UnityEngine.Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
    System.IO.File.WriteAllBytes(p, tex.EncodeToPNG()); UnityEngine.RenderTexture.active = prev; cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(go);
    return p;
}
var c = raiz.transform.GetChild(2).position;
Foto("teste_arvores", c + new UnityEngine.Vector3(0, 6, 32), c + new UnityEngine.Vector3(0, 5, 0), 55f);
return sb.ToString();
