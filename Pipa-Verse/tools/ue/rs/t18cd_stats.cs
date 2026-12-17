// t18: SÓ LÊ — números do quadro atual no Play (UnityStats do editor)
using UnityEditor; public static class Script { public static string Run() =>
  $"batches={UnityStats.batches} setpass={UnityStats.setPassCalls} tris={UnityStats.triangles} renderTime={UnityStats.renderTime*1000:0.0}ms frameTime={UnityStats.frameTime*1000:0.0}ms fps~{(UnityStats.frameTime>0?1f/UnityStats.frameTime:0):0}"; }
