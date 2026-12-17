// [Reelo City, 05/10/2026] Gera os dados de jogabilidade (EscadaMaoDef) das escadas de agarrar dos bairros novos, medindo no mapa importado
// (ReeloCityBairros): lado da parede por raio, pe na parede, chao na frente, topo da laje atras. Mantem as entradas existentes da Vila (ids < 5000)
// e grava Assets/PipaVerse/Resources/escadas_mao.json (backup em escadas_mao_antes_reelo.json no mesmo diretorio de tools).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
    const string JSON = "Assets/PipaVerse/Resources/escadas_mao.json";
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        var raiz = GameObject.Find("ReeloCityBairros"); if (raiz == null) return "ERRO: sem ReeloCityBairros";
        Physics.SyncTransforms();
        var sb = new System.Text.StringBuilder();
        var txt = System.IO.File.ReadAllText(JSON); var J = JObject.Parse(txt);
        System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/escadas_mao_antes_reelo.json", txt);
        var lista = new JArray(((JArray)J["escadas"]).Where(e => (int)e["id"] < 5000));
        int id = 5001, falhas = 0; var motivos = new Dictionary<string, int>();
        int mask = ~((1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12) | (1 << 2));     // so cenario (sem jogador/moradores/pipa/panorama/SoCamera/IgnoreRaycast)
        foreach (var mr in raiz.GetComponentsInChildren<MeshRenderer>(true)) {
            var n0 = mr.name.ToLowerInvariant();
            if (!(n0.Contains("escadamao") || n0.Contains("escada_mao") || n0.Contains("escadaagarrar"))) continue;
            var pai = mr.transform; bool vila = false; while (pai != null) { if (pai.name.StartsWith("Vila_") || pai.name == "Bairro_Vila") vila = true; pai = pai.parent; }
            if (vila) continue;
            var b = mr.bounds; var c = b.center; bool eixoX = b.size.x < b.size.z;
            Vector3 ax = eixoX ? Vector3.right : Vector3.forward; float meio = Mathf.Lerp(b.min.y, b.max.y, 0.5f);
            var o = new Vector3(c.x, meio, c.z);
            bool hp = Physics.Raycast(o, ax, out var hP, 1.2f, mask, QueryTriggerInteraction.Ignore);
            bool hm = Physics.Raycast(o, -ax, out var hM, 1.2f, mask, QueryTriggerInteraction.Ignore);
            if (!hp && !hm) { falhas++; motivos["sem parede"] = motivos.GetValueOrDefault("sem parede") + 1; continue; }
            RaycastHit parede = (hp && (!hm || hP.distance <= hM.distance)) ? hP : hM;
            var n = (hp && (!hm || hP.distance <= hM.distance)) ? -ax : ax;          // normal para fora da parede
            var pe = new Vector3(parede.point.x, 0f, parede.point.z);
            if (!Physics.Raycast(new Vector3(pe.x + n.x * 0.55f, b.min.y + 1.2f, pe.z + n.z * 0.55f), Vector3.down, out var hc, 6f, mask, QueryTriggerInteraction.Ignore)) { falhas++; motivos["sem chao"] = motivos.GetValueOrDefault("sem chao") + 1; continue; }
            if (!Physics.Raycast(new Vector3(pe.x - n.x * 0.6f, b.max.y + 2.5f, pe.z - n.z * 0.6f), Vector3.down, out var ht, 6f, mask, QueryTriggerInteraction.Ignore)) { falhas++; motivos["sem topo"] = motivos.GetValueOrDefault("sem topo") + 1; continue; }
            float chao = hc.point.y, topo = ht.point.y;
            if (topo - chao < 1.5f || Mathf.Abs(topo - b.max.y) > 1.6f) { falhas++; motivos["altura estranha"] = motivos.GetValueOrDefault("altura estranha") + 1; continue; }
            int degraus = Mathf.RoundToInt((topo - chao) / 0.25f) - 1;
            lista.Add(new JObject { ["id"] = id, ["predio"] = parede.collider.name, ["grupo"] = id, ["px"] = pe.x, ["pz"] = pe.z, ["nx"] = n.x, ["nz"] = n.z,
                ["topo"] = topo, ["chao"] = chao, ["degraus"] = degraus, ["passo"] = 0.25f, ["afasta"] = 0.18f, ["meia_largura"] = 0.22f, ["mureta"] = "" });
            id++;
        }
        J["escadas"] = lista;
        System.IO.File.WriteAllText(JSON, J.ToString(Newtonsoft.Json.Formatting.None));
        AssetDatabase.ImportAsset(JSON);
        sb.AppendLine($"escadas: Vila {lista.Count - (id - 5001)} + novas {id - 5001}; falhas {falhas} " + string.Join(", ", motivos.Select(k => k.Key + "=" + k.Value)));
        return sb.ToString();
    }
}
