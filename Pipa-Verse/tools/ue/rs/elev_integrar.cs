using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Linq; using System.Text; using System.Collections.Generic; using System.Text.RegularExpressions; using Newtonsoft.Json.Linq;
// Elevadores das torres do Centro (09/10, APROVADOS no Blender; ordem do Eduardo "Sim" para levar ao Unity):
// por torre: instancia Torre_Tn.fbx na posição da torre NA CENA (raiz do Unity − raiz do Blender: T6/T7/T8/T10/T11 foram
// deslocadas), desliga as peças originais substituídas e a escada, cria colisores, luzes da recepção/cabines e o ElevadorTorre.
// Tira as 111 escadas de escalar do Centro (objetos EscadaMao + Resources/escadas_mao.json). Backup da cena antes. Idempotente.
public static class Script {
    const string ORIG = "D:/Pipa Verse/Pipa-Verse/tools/elevador/unity/";
    const string RAIZ = "Assets/PipaVerse/Environment/Centro/Elevadores";
    static string Base(string n) => Regex.Replace(n, @"\.\d+$", "");
    static Vector3 V(JToken t) => new Vector3((float)t[0], (float)t[1], (float)t[2]);
    public static string Run() {
        if (EditorApplication.isPlaying) return "ABORTADO: Unity em Play";
        var sb = new StringBuilder();
        var cena = EditorSceneManager.GetActiveScene();
        string bk = "D:/Pipa Verse/Pipa-Verse/Backups/elevadores_0910";
        Directory.CreateDirectory(bk);
        if (!File.Exists(bk + "/ReeloCity.unity")) File.Copy(Path.GetFullPath(cena.path), bk + "/ReeloCity.unity");
        var centro = GameObject.Find("ReeloCityBairros/Bairro_Centro").transform;
        var velho = centro.Find("Elevadores_Torres"); if (velho) Object.DestroyImmediate(velho.gameObject);
        var cont = new GameObject("Elevadores_Torres"); cont.transform.SetParent(centro, true);
        for (int i = 1; i <= 12; i++) {
            string T = "T" + i; var J = JObject.Parse(File.ReadAllText(ORIG + "Torre_" + T + ".json"));
            var raiz = centro.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == (string)J["raiz_nome"]);
            if (raiz == null) { sb.AppendLine(T + ": SEM RAIZ " + J["raiz_nome"]); continue; }
            var off = raiz.position - V(J["raiz_blender"]);
            // peças substituídas e escada: desligadas (não apagadas)
            var subst = new HashSet<string>(J["substitui"].Select(x => (string)x)); int desl = 0;
            subst.Add("CasaMaquinas");   // a casa de máquinas maciça sai: a nova (oca, com o elevador) vem no Torre_Tn.fbx
            int camada = 0; var originais = new Dictionary<string, GameObject>();
            foreach (Transform c in raiz.GetComponentsInChildren<Transform>(true)) {
                if (c == raiz) continue;
                string b = c.name.Split('.')[0];
                if (subst.Contains(b) || c.name.StartsWith("EscadaMao")) {
                    if (subst.Contains(b)) { originais[b] = c.gameObject; camada = c.gameObject.layer; }
                    if (c.gameObject.activeSelf) { c.gameObject.SetActive(false); desl++; }
                }
            }
            // modelo novo
            var go = new GameObject("Elevador_" + T); go.transform.SetParent(cont.transform, true); go.transform.position = off; go.transform.rotation = Quaternion.identity;
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(RAIZ + "/Models/" + (string)J["fbx"]);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx); inst.name = "SM_Torre_" + T;
            inst.transform.SetParent(go.transform, false); inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
            var partes = new Dictionary<string, Transform>();
            foreach (var mr in inst.GetComponentsInChildren<MeshRenderer>(true)) {
                var t = mr.transform; string n = Base(t.name); partes[n] = t; t.gameObject.layer = camada;
                bool movel = n.Contains("_Porta_");
                if (movel) { var bc = t.gameObject.AddComponent<BoxCollider>(); var bnd = t.GetComponent<MeshFilter>().sharedMesh.bounds; bc.center = bnd.center; bc.size = Vector3.Max(bnd.size, new Vector3(0.05f, 0.05f, 0.05f)); }
                else {
                    t.gameObject.AddComponent<MeshCollider>().sharedMesh = t.GetComponent<MeshFilter>().sharedMesh;
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
                }
                if (n.EndsWith("_elev") && originais.TryGetValue(n.Substring(0, n.Length - 5), out var o)) t.gameObject.tag = o.tag;
            }
            // ElevadorTorre
            var el = go.AddComponent<PipaVerse.Centro.ElevadorTorre>(); el.torre = T;
            foreach (var (nome, p) in new[] { ("Terreo", el.terreo), ("Topo", el.topo) }) {
                var e = J["elevador"][nome]; p.nome = nome;
                partes.TryGetValue($"{T}_Elev_{nome}_Porta_left", out p.portaEsq); partes.TryGetValue($"{T}_Elev_{nome}_Porta_right", out p.portaDir);
                p.abreEsq = V(e["folhas"]["left"]["abre"]); p.abreDir = V(e["folhas"]["right"]["abre"]);
                p.centro = V(e["centro"]) + off; p.frente = V(e["frente"]);
                p.chamar = V(J["ancoras"]["Chamar_" + nome]["pos"]) + off;
                // luz da cabine
                var lc = new GameObject("Luz_Cabine_" + nome).AddComponent<Light>(); lc.transform.SetParent(go.transform, true);
                lc.transform.position = p.centro + Vector3.up * 2.2f; lc.type = LightType.Point; lc.range = 3.2f; lc.intensity = 1.3f; lc.color = new Color(1f, 0.95f, 0.86f); lc.shadows = LightShadows.None;
            }
            var vid = new List<PipaVerse.Centro.ElevadorTorre.FolhaVidro>(); Vector3 meio = Vector3.zero; int nv = 0;
            foreach (var kv in (JObject)J["porta_vidro"]) {
                var f = new PipaVerse.Centro.ElevadorTorre.FolhaVidro(); partes.TryGetValue($"{T}_Porta_Vidro_{kv.Key}", out f.folha);
                f.dobradica = V(kv.Value["dobradica"]) + off; f.fechada = V(kv.Value["fechada"]); f.aberta = V(kv.Value["aberta"]); vid.Add(f); meio += f.dobradica; nv++;
            }
            el.vidro = vid.ToArray(); el.entrada = nv > 0 ? meio / nv : V(J["ancoras"]["Entrada_Rua"]["pos"]) + off;
            // luzes da recepção: 3 pontuais no eixo da entrada até o elevador, sob o forro
            var a0 = V(J["ancoras"]["Chamar_Terreo"]["pos"]) + off; var a1 = el.entrada;
            for (int k = 0; k < 3; k++) {
                var l = new GameObject("Luz_Recepcao_" + k).AddComponent<Light>(); l.transform.SetParent(go.transform, true);
                l.transform.position = Vector3.Lerp(a0, a1, (k + 0.5f) / 3f) + Vector3.up * 3.6f; l.type = LightType.Point; l.range = 7.5f; l.intensity = 2.0f; l.color = new Color(1f, 0.94f, 0.84f); l.shadows = LightShadows.None;
            }
            EditorUtility.SetDirty(el);
            sb.AppendLine($"{T}: deslocamento {off}, desligadas {desl} peças, partes {partes.Count}, portas {(el.terreo.portaEsq && el.terreo.portaDir && el.topo.portaEsq && el.topo.portaDir ? "ok" : "FALTA")}, vidro {vid.Count}");
        }
        // as 111 escadas de escalar do Centro
        int esc = 0;
        foreach (Transform t in centro.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("EscadaMao") && t.gameObject.activeSelf) { t.gameObject.SetActive(false); esc++; }
        string jp = "Assets/PipaVerse/Resources/escadas_mao.json"; var EJ = JObject.Parse(File.ReadAllText(jp)); var arr = (JArray)EJ["escadas"]; int antes = arr.Count;
        foreach (var e in arr.ToList()) { float px = (float)e["px"], pz = (float)e["pz"]; if (px > 220 && px < 540 && pz > 200 && pz < 540) e.Remove(); }
        File.WriteAllText(jp, EJ.ToString(Newtonsoft.Json.Formatting.None)); AssetDatabase.ImportAsset(jp);
        sb.AppendLine($"escadas: {esc} objetos desligados no Centro; escadas_mao.json {antes} → {arr.Count}");
        EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
        sb.AppendLine("cena salva; backup em " + bk);
        return sb.ToString();
    }
}
