// 29/10/2026 (pipa-verse-cc): números do desenho no quadro atual (só lê)
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() => $"draws={UnityStats.drawCalls} batches={UnityStats.batches} setpass={UnityStats.setPassCalls} sombras={UnityStats.shadowCasters} tris={UnityStats.triangles/1000}k visiveisSkinned={UnityStats.visibleSkinnedMeshes} instanced={UnityStats.instancedBatches} dyn={UnityStats.dynamicBatchedDrawCalls} static={UnityStats.staticBatchedDrawCalls} q={QualitySettings.GetQualityLevel()} lodBias={QualitySettings.lodBias}"; }
