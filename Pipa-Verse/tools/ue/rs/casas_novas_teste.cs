// [17/10/2026] Casas novas — TESTE de orientação: põe 1 casa (Vila_Casa1, garagem na frente) num lote das quadras,
// mede se a garagem fica do lado da rua (frente do lote) e apaga a casa. Não salva nada.
// Giro testado: Unity yaw = -(yaw_blender + DELTA); DELTA vem de casas_teste_delta.txt (padrão 180).
using UnityEngine; using UnityEditor; using System.Linq; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    const string T = "D:/Pipa Verse/Pipa-Verse/tools/casas_novas/";
    float delta = 180f; var fd = T + "casas_teste_delta.txt"; if (System.IO.File.Exists(fd)) delta = float.Parse(System.IO.File.ReadAllText(fd).Trim(), System.Globalization.CultureInfo.InvariantCulture);
    var plano = JObject.Parse(System.IO.File.ReadAllText(T + "plano_quadras_APROVADO_2026-10-16.json"));
    var casa = plano["casas"].First(c => (string)c["modelo"] == "Vila_Casa1");
    int lote = (int)casa["lotes"][0]; var L = plano["lotes"].First(l => (int)l["i"] == lote);
    var f = new Vector3((float)L["f"][0], 0, (float)L["f"][1]).normalized;
    var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Cenario/CasasNovas/Vila_Casa1.glb");
    if (!pf) return "glb não importado ainda";
    var g = (GameObject)PrefabUtility.InstantiatePrefab(pf);
    g.transform.position = new Vector3((float)casa["x"], 0, (float)casa["y"]);
    g.transform.rotation = Quaternion.Euler(0, -((float)casa["yaw"] + delta), 0);
    var rs = g.GetComponentsInChildren<MeshRenderer>();
    var garagem = rs.FirstOrDefault(r => r.sharedMaterials.Any(m => m && m.name.Contains("Materiais.004")));
    var todos = rs.Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
    string s = $"delta={delta} casa@{g.transform.position} tam={todos.size} ";
    if (garagem) { var v = garagem.bounds.center - todos.center; v.y = 0; s += $"garagem->frente dot={Vector3.Dot(v.normalized, f):F2} (1 = certo)"; }
    else s += "garagem não achada; mats: " + string.Join(",", rs.SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.name).Distinct());
    Object.DestroyImmediate(g);
    return s;
} }
