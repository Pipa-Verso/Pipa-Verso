// [07/10/2026] Vasos flutuando (Eduardo #3): confere TODAS as peças instanciadas (AberturasInstanciadas*). Vaso: base precisa estar
// em chão firme (normal.y > 0,9) a no máximo 2 cm; se o chão está até 1,5 m abaixo, desce; se não há chão firme (degrau, borda,
// buraco) ou o vaso entra numa parede, sai. Portas: base no chão (±5 cm), senão desce/sobe até 0,6 m. Reescreve os .bytes.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms(); var log = "";
    foreach (var comp in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => m.GetType().Name == "AberturasInstanciadas")) {
        var so = new SerializedObject(comp); var pp = so.FindProperty("Pecas"); var dados = so.FindProperty("Dados").objectReferenceValue as TextAsset; if (!dados) continue;
        var b = dados.bytes; int p = 0; var listas = new List<List<Matrix4x4>>(); var meshes = new List<Mesh>();
        for (int q = 0; q < pp.arraySize && p < b.Length; q++) {
            int n = System.BitConverter.ToInt32(b, p); p += 4; var l = new List<Matrix4x4>();
            for (int i = 0; i < n; i++) { var m = new Matrix4x4(); for (int k = 0; k < 16; k++) { m[k / 4, k % 4] = System.BitConverter.ToSingle(b, p); p += 4; } l.Add(m); }
            listas.Add(l); meshes.Add(pp.GetArrayElementAtIndex(q).FindPropertyRelative("Perto").objectReferenceValue as Mesh);
        }
        int ok = 0, desceu = 0, tirou = 0, portaAj = 0;
        for (int q = 0; q < listas.Count; q++) {
            var mesh = meshes[q]; if (!mesh) continue; bool vaso = mesh.name.StartsWith("PlantaGLB"); bool porta = mesh.name.Contains("porta");
            if (!vaso && !porta) continue;
            var bb = mesh.bounds; var nova = new List<Matrix4x4>();
            foreach (var m in listas[q]) {
                var baseL = new Vector3(bb.center.x, bb.min.y, bb.center.z); var baseW = m.MultiplyPoint3x4(baseL);
                var topoW = m.MultiplyPoint3x4(new Vector3(bb.center.x, bb.max.y, bb.center.z)); float alt = topoW.y - baseW.y;
                var hs = Physics.RaycastAll(baseW + Vector3.up * 0.6f, Vector3.down, 2.4f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).ToList();
                if (hs.Count == 0) { if (vaso) { tirou++; continue; } nova.Add(m); continue; }
                var h0 = hs[0]; float dy = h0.point.y - baseW.y;
                if (vaso) {
                    bool firme = h0.normal.y > 0.9f;
                    // chão firme também em volta (vaso não fica pendurado em borda de degrau)
                    int cont = 0; foreach (var o in new[] { new Vector3(0.18f, 0, 0), new Vector3(-0.18f, 0, 0), new Vector3(0, 0, 0.18f), new Vector3(0, 0, -0.18f) })
                        if (Physics.Raycast(baseW + o + Vector3.up * 0.6f, Vector3.down, out var hh, 2.4f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(hh.point.y - h0.point.y) < 0.04f) cont++;
                    if (!firme || cont < 4 || dy < -1.5f || dy > 0.3f) { tirou++; continue; }
                    var m2 = m; if (Mathf.Abs(dy) > 0.02f) { m2 = Matrix4x4.Translate(Vector3.up * dy) * m; desceu++; } else ok++;
                    // dentro de parede?
                    var c = m2.MultiplyPoint3x4(bb.center); var rad = Mathf.Min(bb.extents.x, bb.extents.z) * m.lossyScale.x * 0.6f;
                    if (Physics.OverlapCapsule(c + Vector3.up * (alt * 0.1f), c + Vector3.up * (alt * 0.35f), Mathf.Max(0.05f, rad), ~0, QueryTriggerInteraction.Ignore).Any(col => col.bounds.size.y > 0.6f && !col.name.Contains("Chao") && col.transform.position.y - 0.1f < c.y)) { tirou++; continue; }
                    nova.Add(m2);
                } else {
                    if (Mathf.Abs(dy) > 0.05f && Mathf.Abs(dy) < 0.6f) { nova.Add(Matrix4x4.Translate(Vector3.up * dy) * m); portaAj++; } else nova.Add(m);
                }
            }
            listas[q] = nova;
        }
        var arq = AssetDatabase.GetAssetPath(dados);
        using (var bw = new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.GetFullPath(arq))))
            foreach (var l in listas) { bw.Write(l.Count); foreach (var m in l) for (int k = 0; k < 16; k++) bw.Write(m[k / 4, k % 4]); }
        AssetDatabase.ImportAsset(arq); comp.GetType().GetMethod("Carregar").Invoke(comp, null);
        log += $"{comp.name}: vasos ok {ok}, assentados {desceu}, tirados {tirou}; portas ajustadas {portaAj}. ";
    }
    return log;
} }
