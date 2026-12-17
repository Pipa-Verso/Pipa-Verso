Foto("Y_mais_perto", new UnityEngine.Vector3(0, 1.5f, 85), new UnityEngine.Vector3(0, 0, 95), 640, 400);
var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
return "shadowDistance=" + urp.shadowDistance + " cascades=" + urp.shadowCascadeCount + " asset=" + urp.name;
