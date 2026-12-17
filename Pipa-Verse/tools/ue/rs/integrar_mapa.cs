// Integra o CenarioBlender (importar_mapa.cs) na cena ReeloCity (03/10/2026):
//  1. desliga o visual antigo (ReeloCity menos Panorama, ChaoIrregular, Vasos, EscadasBlender; renderers de EscadasLaje/Ferro/Mao)
//  2. Colisao: desliga capsulas das caixas d'agua e postes antigos; cuboides das casas recuadas seguem blocos_json do Blender
//  3. ModelosCenario: move as arvores que o Blender moveu (tools/mapa_blender/sync_modelos.json) e suas capsulas
//  4. MataEncosta: assenta cada instancia no morro novo por raio (so onde o raio acerta chao/morro)
//  5. NavMesh refeito. Roda via tools/rs.sh integrar_mapa.cs 900
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq; using Newtonsoft.Json.Linq;
public static class Script {
    const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/mapa_blender/";
    public static string Run() {
        var log = new System.Text.StringBuilder(); var t0 = System.Diagnostics.Stopwatch.StartNew();
        var cb = GameObject.Find("CenarioBlender"); if (cb == null) return "CenarioBlender nao existe: rode importar_mapa.cs antes";
        // 1. visual antigo
        int desl = 0;
        var rc = GameObject.Find("ReeloCity"); foreach (Transform t in rc.transform) if (t.name != "Panorama" && t.gameObject.activeSelf) { t.gameObject.SetActive(false); desl++; }
        foreach (var n in new[] { "ChaoIrregular", "Vasos", "EscadasBlender" }) { var g = GameObject.Find(n); if (g != null && g.transform.parent == null) { g.SetActive(false); desl++; } }
        int rend = 0; foreach (var n in new[] { "EscadasLaje", "EscadasFerro", "EscadasMao" }) { var g = GameObject.Find(n); if (g == null) continue; foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) if (r.enabled) { r.enabled = false; rend++; } }
        log.AppendLine($"antigo: {desl} objetos desligados, {rend} renderers de escadas desligados");
        // 2. Colisao
        var col = GameObject.Find("Colisao").transform; int capsOff = 0, cubMov = 0, cubSkip = 0;
        foreach (var c in col.GetComponentsInChildren<CapsuleCollider>(true)) {
            float r = c.radius * c.transform.lossyScale.x, h = c.height * c.transform.lossyScale.y;
            if ((Mathf.Abs(r - 0.78f) < 0.03f || Mathf.Abs(r - 0.85f) < 0.03f) || (Mathf.Abs(r - 0.2f) < 0.02f && Mathf.Abs(h - 2.3f) < 0.1f)) { if (c.gameObject.activeSelf) { c.gameObject.SetActive(false); capsOff++; } }
        }
        var J = JObject.Parse(System.IO.File.ReadAllText(PASTA + "mapa.json")); var cid = cb.transform.Find("Cidade_original");
        foreach (var o in (JArray)J["objetos"]) {
            if (o["props"]["blocos_json"] == null) continue; string nome = (string)o["n"]; var casa = cid.Find(nome); if (casa == null) continue;
            var paredes = casa.GetComponentsInChildren<Renderer>().Where(r => r.name.Contains("Paredes") || r.name.Contains("Tijolo")).ToList(); if (paredes.Count == 0) { cubSkip++; continue; }
            var b = paredes[0].bounds; foreach (var r in paredes) b.Encapsulate(r.bounds);
            float dp = Mathf.Max(Mathf.Abs(b.min.x - (float)o["props"]["planta_x0"]), Mathf.Abs(b.max.x - (float)o["props"]["planta_x1"]), Mathf.Abs(b.min.z - (float)o["props"]["planta_y0"]), Mathf.Abs(b.max.z - (float)o["props"]["planta_y1"]));
            if (dp > 0.5f) { cubSkip++; log.AppendLine($"  {nome}: planta difere das paredes ({dp:F2} m), cuboides mantidos"); continue; }
            foreach (var bl in JArray.Parse((string)o["props"]["blocos_json"])) {
                var cu = col.Find((string)bl["n"]); if (cu == null) continue; var bc = cu.GetComponent<BoxCollider>(); if (bc == null) continue;
                var pos = new Vector3((float)bl["x"], (float)bl["y"], (float)bl["z"]); var tam = new Vector3((float)bl["sx"], (float)bl["sy"], (float)bl["sz"]); float yaw = (float)bl["yaw"];
                var tamAtual = Vector3.Scale(bc.size, cu.lossyScale);
                if ((cu.position - pos).magnitude < 0.02f && (tamAtual - tam).magnitude < 0.02f && Mathf.Abs(Mathf.DeltaAngle(cu.eulerAngles.y, yaw)) < 0.5f) continue;
                cu.position = pos; cu.rotation = Quaternion.Euler(0f, yaw, 0f); cu.localScale = Vector3.one; bc.center = Vector3.zero; bc.size = tam; cubMov++;
            }
        }
        log.AppendLine($"Colisao: {capsOff} capsulas antigas desligadas, {cubMov} cuboides ajustados, {cubSkip} casas mantidas");
        // 3. arvores movidas
        var plano = JArray.Parse(System.IO.File.ReadAllText(PASTA + "sync_modelos.json")); var mc = GameObject.Find("ModelosCenario").transform; int arv = 0, capMov = 0;
        foreach (var p in plano) {
            var d = new Vector3((float)p["delta"][0], 0f, (float)p["delta"][2]); if (d.magnitude < 0.2f) continue;
            var up = new Vector3((float)p["unity_pos"][0], (float)p["unity_pos"][1], (float)p["unity_pos"][2]);
            var inst = Enumerable.Range(0, mc.childCount).Select(i => mc.GetChild(i)).Where(t => t.name == (string)p["n"]).OrderBy(t => (t.position - up).magnitude).FirstOrDefault();
            if (inst == null || (inst.position - up).magnitude > 0.5f) { log.AppendLine("  arvore nao achada: " + p["n"]); continue; }
            inst.position += d; arv++;
            foreach (var c in col.GetComponentsInChildren<CapsuleCollider>(true)) if (c.gameObject.activeSelf && Vector3.Distance(new Vector3(c.transform.position.x, 0, c.transform.position.z), new Vector3(up.x, 0, up.z)) < 0.6f) { c.transform.position += d; capMov++; }
        }
        log.AppendLine($"arvores movidas: {arv} (capsulas {capMov})");
        // 4. mata no morro novo
        Physics.SyncTransforms(); var mata = GameObject.Find("MataEncosta").transform; int assent = 0, semChao = 0, emCasa = 0; float dyMax = 0, dySoma = 0;
        int mascara = ~((1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12));
        foreach (Transform t in mata) {
            var origem = new Vector3(t.position.x, 300f, t.position.z); var hits = Physics.RaycastAll(origem, Vector3.down, 400f, mascara, QueryTriggerInteraction.Ignore);
            var chao = hits.Where(h => h.collider.transform.IsChildOf(cb.transform) && !h.collider.transform.IsChildOf(cid)).OrderByDescending(h => h.point.y).FirstOrDefault();
            if (chao.collider == null) { semChao++; continue; }
            var acima = hits.Where(h => h.collider.transform.IsChildOf(cid) && h.point.y > chao.point.y + 0.3f).Any(); if (acima) { emCasa++; continue; }
            float dy = chao.point.y - t.position.y; if (Mathf.Abs(dy) > 0.02f) { t.position = new Vector3(t.position.x, chao.point.y, t.position.z); assent++; dySoma += Mathf.Abs(dy); dyMax = Mathf.Max(dyMax, Mathf.Abs(dy)); }
        }
        log.AppendLine($"mata: {assent} assentadas (dy medio {(assent > 0 ? dySoma / assent : 0):F2}, max {dyMax:F2}), {semChao} sem chao, {emCasa} sobre predio (mantidas) ({t0.Elapsed.TotalSeconds:F0}s)");
        // 5. NavMesh
        var nav = GameObject.Find("Navegacao").GetComponent<Unity.AI.Navigation.NavMeshSurface>();
        nav.BuildNavMesh();
        string navPath = "Assets/PipaVerse/Cenas/NavMesh_ReeloCity_Blender.asset"; if (AssetDatabase.LoadAssetAtPath<Object>(navPath) != null) AssetDatabase.DeleteAsset(navPath);
        AssetDatabase.CreateAsset(nav.navMeshData, navPath); var tri = UnityEngine.AI.NavMesh.CalculateTriangulation();
        log.AppendLine($"navmesh: {tri.vertices.Length} vertices, {tri.indices.Length / 3} tris ({t0.Elapsed.TotalSeconds:F0}s)");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); AssetDatabase.SaveAssets();
        log.AppendLine($"cena salva ({t0.Elapsed.TotalSeconds:F0}s)");
        return log.ToString();
    }
}
