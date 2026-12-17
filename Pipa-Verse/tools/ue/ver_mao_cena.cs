var raiz = "D:/Pipa Verse/Pipa-Verse/";
int qual = 4001;
foreach (Newtonsoft.Json.Linq.JObject e in Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(raiz + "tools/escadas_mao_plano.json"))["escadas"])
{
    if ((int)e["id"] != qual) continue;
    var nrm = new UnityEngine.Vector3((float)e["nx"], 0, (float)e["nz"]); var tg = new UnityEngine.Vector3(nrm.z, 0, -nrm.x);
    var pe = new UnityEngine.Vector3((float)e["px"], 0, (float)e["pz"]); float topo = (float)e["topo"], chao = (float)e["chao"];
    var sv = UnityEditor.SceneView.lastActiveSceneView;
    if (sv == null) return "sem sceneview";
    var alvo = pe + UnityEngine.Vector3.up * (topo - 0.6f);
    var dir = (-nrm * 1.0f - tg * 0.6f + UnityEngine.Vector3.down * 0.35f).normalized;
    sv.LookAt(alvo, UnityEngine.Quaternion.LookRotation(dir), 4.5f, false, true);
    sv.Repaint(); sv.Focus();
    return "ok " + alvo;
}
return "nao achou";
