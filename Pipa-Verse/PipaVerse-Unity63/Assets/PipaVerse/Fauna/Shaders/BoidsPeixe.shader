// Peixe do #NVJOB Simple Boids portado para o URP (05/10/2026). O original ("#NVJOB/NX Shaders/Boids/Fish") é surface shader
// do pipeline antigo (rosa no URP). Mesmo nado no vértice (corpo ondula de lado, balanço vertical), mesmos nomes de propriedade.
Shader "PipaVerse/Boids/Peixe"
{
    Properties
    {
        [HDR]_Color("Main Color", Color) = (1,1,1,1)
        _MainTex("Base (RGB)", 2D) = "white" {}
        _Saturation("Saturation", Range(0, 5)) = 1
        _Brightness("Brightness", Range(0, 5)) = 1
        _Contrast("Contrast", Range(0, 5)) = 1
        _BumpMap("Normalmap", 2D) = "bump" {}
        _IntensityNm("Intensity Normalmap", Range(-20, 20)) = 1
        _Suavidade("Suavidade", Range(0, 1)) = 0.55
        _SwimmingPower("Swimming Power", Range(0, 50)) = 1
        _SwimmingScale("Swimming Scale", Range(0.001, 50)) = 1
        _SwimmingSpeed("Swimming Speed", Range(0, 50)) = 2
        _WaveBody("Wave Body", Range(-10, 10)) = 0.3
        _Wobble("Wobble", Range(-50, 50)) = 1
        _WaveY("Wave Y", Range(0, 30)) = 0.3
        _WaveYSpeed("Wave Y Speed", Range(0, 30)) = 1
        [HideInInspector] _ScriptControl("Script Control", float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST, _BumpMap_ST, _Color;
                float _Saturation, _Brightness, _Contrast, _IntensityNm, _Suavidade;
                float _SwimmingPower, _SwimmingScale, _SwimmingSpeed, _WaveBody, _Wobble, _WaveY, _WaveYSpeed, _ScriptControl;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float4 t : TEXCOORD3; float fog : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert(A a)
            {
                V o; UNITY_SETUP_INSTANCE_ID(a); UNITY_TRANSFER_INSTANCE_ID(a, o);
                float3 wp = TransformObjectToWorld(float3(1, 1, 1));
                float3 p = a.pos.xyz; float t = _Time.y;
                float sinT = sin((t + sin(wp.y * 0.5) + _ScriptControl) * _SwimmingSpeed);
                float flap = sinT * _SwimmingPower;
                float zf = (p.z * p.z) - (p.z * _WaveBody);
                p.x += sin(zf / _SwimmingScale) * flap;
                p.y += sin(zf / 10) * flap * _Wobble;
                p.y += sin((t + sin((wp.x + wp.y) * _WaveY * 0.6)) * _WaveYSpeed) * _WaveY;
                o.ws = TransformObjectToWorld(p); o.n = TransformObjectToWorldNormal(a.n);
                o.t = float4(TransformObjectToWorldDir(a.t.xyz), a.t.w * GetOddNegativeScale());
                o.pos = TransformWorldToHClip(o.ws); o.uv = TRANSFORM_TEX(a.uv, _MainTex); o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 frag(V i, bool frente : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Color;
                float lum = dot(tex.rgb, float3(0.2126, 0.7152, 0.0722));
                float3 cor = lerp(lum.xxx, tex.rgb, _Saturation) * _Brightness;
                cor = saturate((cor - 0.5) * _Contrast + 0.5);
                float3 n = normalize(i.n); if (!frente) n = -n;
                float3 nt = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv)); nt.xy *= _IntensityNm;
                float3 b = cross(n, i.t.xyz) * i.t.w;
                n = normalize(nt.x * i.t.xyz + nt.y * b + nt.z * n);
                InputData d = (InputData)0;
                d.positionWS = i.ws; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws);
                d.shadowCoord = TransformWorldToShadowCoord(i.ws); d.fogCoord = i.fog; d.bakedGI = SampleSH(n);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.pos); d.shadowMask = half4(1, 1, 1, 1);
                SurfaceData s = (SurfaceData)0; s.albedo = cor; s.alpha = 1; s.smoothness = _Suavidade; s.occlusion = 1; s.normalTS = float3(0, 0, 1);
                half4 c = UniversalFragmentPBR(d, s); c.rgb = MixFog(c.rgb, i.fog); return c;
            }
            ENDHLSL
        }
    }
}
