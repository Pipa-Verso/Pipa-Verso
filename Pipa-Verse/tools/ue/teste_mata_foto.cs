string P = "Assets/BluBlu Games/Low Poly Forest Mini Pack/Prefabs/"; string D = "Assets/PipaVerse/Cenario/MataEncosta/";
var casca = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(D + "mata_casca.mat");
var fa = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(D + "mata_folha_A.mat");
var fb = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(D + "mata_folha_B.mat");
var raiz = UnityEngine.GameObject.Find("MataTeste"); var sb = new System.Text.StringBuilder();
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
UnityEngine.Vector3 Chao(float x, float z, float acima) { var p = new UnityEngine.Vector3(x, 300f, z); if (UnityEngine.Physics.Raycast(p, UnityEngine.Vector3.down, out var h, 600f)) return h.point + UnityEngine.Vector3.up * acima; return new UnityEngine.Vector3(x, c.y + acima, z); }
Foto("teste_arvores", Chao(c.x + 5f, c.z - 24f, 2.5f), c + new UnityEngine.Vector3(0, 4, 0), 65f);
var t0 = raiz.transform.GetChild(0).position;
Foto("teste_arvores_perto", Chao(t0.x + 2f, t0.z - 10f, 2f), t0 + new UnityEngine.Vector3(0, 4, 0), 65f);
return "fotos";