// [16/10/2026] Carros SEM MARCA (tools/carros_novos, Daniel Zhabotinsky + ônibus genérico) — cópia de montar_veiculos.cs.
// [05/10/2026] Prefabs dos veículos com rodas animadas (aprovadas no Blender, tools/carros) para o TrafegoCidade:
// Assets/PipaVerse/Veiculos/<Nome>/<Nome>.glb -> Resources/Trafego/Veiculos/<Nome>.prefab
// Raiz "Veiculo_<Nome>" (frente +Z) > "Modelo" (o glb, girado 180° em Y: no glb a frente é -Z) + VeiculoRodas (pivôs de esterço
// e rodas pelos nomes, raio de tools/carros_novos/rodas_novos.json) + BoxCollider (fundo acima do centro das rodas: o raio do chão não bate
// no próprio carro) + Rigidbody cinemático. Roda: bash tools/rs.sh montar_veiculos.cs 600
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        var J = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/carros_novos/rodas_novos.json"));
        var tipo = System.Type.GetType("PipaVerse.VeiculoRodas, Assembly-CSharp"); if (tipo == null) return "ERRO: VeiculoRodas nao compilou";
        System.IO.Directory.CreateDirectory("Assets/PipaVerse/Resources/Trafego/Veiculos");
        var log = new System.Text.StringBuilder();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (var nome in new[] { "Fusca", "Chevette", "Kia", "Onibus", "Sedan86", "Compacto67", "Furgao92", "Viatura", "CaminhaoGas", "Sedan94", "Hatch95", "Perua68", "Picape89", "CaminhaoBau" }) {
            var glb = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/PipaVerse/Veiculos/{nome}/{nome}.glb");
            if (glb == null) { log.Append(nome + ": glb nao importado; "); continue; }
            var raiz = new GameObject("Veiculo_" + nome);
            var mod = (GameObject)PrefabUtility.InstantiatePrefab(glb); mod.name = "Modelo";
            mod.transform.SetParent(raiz.transform, false); mod.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            foreach (var t in mod.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
            var ts = mod.GetComponentsInChildren<Transform>(true);
            var comp = raiz.AddComponent(tipo);
            var so = new SerializedObject(comp); var arr = so.FindProperty("rodas");
            var chaves = new[] { "DE", "DD", "TE", "TD" }; arr.arraySize = chaves.Length; float rmax = 0f;
            for (int i = 0; i < chaves.Length; i++) {
                var k = chaves[i]; var roda = ts.FirstOrDefault(t => t.name == $"{nome}_Roda_{k}"); var pivo = ts.FirstOrDefault(t => t.name == $"{nome}_Pivo_{k}");
                float raio = (float)J[nome]["Roda_" + k]["raio"]; rmax = Mathf.Max(rmax, raio);
                var e = arr.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("roda").objectReferenceValue = roda; e.FindPropertyRelative("pivo").objectReferenceValue = pivo; e.FindPropertyRelative("raio").floatValue = raio;
                log.Append($"{nome} {k}: roda={(roda != null)} pivo={(pivo != null)} r={raio:F3}; ");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            // 06/10: nível de detalhe — peças "_LOD1" (carroceria reduzida, feita no Blender) aparecem só de longe;
            // as rodas (já leves) ficam nos dois níveis
            var rends = mod.GetComponentsInChildren<Renderer>(true);
            var lod1 = rends.Where(r => r.name.EndsWith("_LOD1")).ToArray();
            if (lod1.Length > 0) {
                var lod0 = rends.Where(r => !r.name.EndsWith("_LOD1")).ToArray();
                var rodasR = rends.Where(r => r.name.Contains("_Roda_")).ToArray();
                var lg = raiz.AddComponent<LODGroup>();
                lg.SetLODs(new[] { new LOD(0.18f, lod0), new LOD(0.01f, lod1.Concat(rodasR).ToArray()) });
                lg.RecalculateBounds();
                log.Append($"{nome}: LOD0 {lod0.Length} peças, LOD1 {lod1.Length} peças (troca a 18% da tela); ");
            }
            // caixa de colisão pela carroceria, fundo acima do centro das rodas
            var b = new Bounds(); bool p = true;
            foreach (var r in mod.GetComponentsInChildren<Renderer>()) { if (r.name.EndsWith("_LOD1")) continue; if (p) { b = r.bounds; p = false; } else b.Encapsulate(r.bounds); }
            var bc = raiz.AddComponent<BoxCollider>(); float y0 = rmax + 0.05f;
            bc.center = new Vector3(b.center.x, (y0 + b.max.y) / 2f, b.center.z); bc.size = new Vector3(b.size.x * 0.95f, b.max.y - y0, b.size.z * 0.97f);
            var rb = raiz.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.None;
            string cam = $"Assets/PipaVerse/Resources/Trafego/Veiculos/{nome}.prefab";
            var tam = bc.size; PrefabUtility.SaveAsPrefabAsset(raiz, cam); Object.DestroyImmediate(raiz);
            log.Append($"=> {cam} (caixa {tam}, frente +Z)\n");
        }
        AssetDatabase.SaveAssets();
        return log.ToString();
    }
}
