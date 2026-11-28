// Pássaro / borboleta do #NVJOB Simple Boids portado para o URP (05/10/2026). O shader original ("#NVJOB/NX Shaders/Boids/Bird")
// é um surface shader do pipeline antigo e fica rosa no URP. Mesmo bater de asas no vértice (mesmas contas e mesmos nomes de
// propriedade, então os materiais do pacote mantêm os valores); iluminação PBR do URP (sol, sombras recebidas, névoa).
Shader "PipaVerse/Boids/Passaro"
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
        _Suavidade("Suavidade", Range(0, 1)) = 0.25
        _FlappingSpeed("Flapping Speed", Range(0, 50)) = 10
        _FlappYPower("Flapping Y Power", Range(0, 50)) = 2
        _FlappYOffset("Flapping Y Offset", Range(-15, 15)) = 0.1
        _FlappXPower("Flapping X Power", Range(0, 50)) = 1
        _FlappXOffset("Flapping X Offset", Range(-15, 15)) = 0.1
        _FlappXCenter("Flapping X Center Indent", Range(0, 15)) = 0.1
        _FlappZPower("Flapping Z Power", Range(-10, 10)) = 0.1
        _WaveY("Wave Y", Range(0, 30)) = 0
        _WaveYSpeed("Wave Y Speed", Range(0, 30)) = 1
        [Toggle(BUTTERFLY)] _FillWithRed("Butterfly", Float) = 0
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
            #pragma shader_feature_local BUTTERFLY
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
                float _FlappingSpeed, _FlappYPower, _FlappYOffset, _FlappXPower, _FlappXOffset, _FlappXCenter, _FlappZPower, _WaveY, _WaveYSpeed, _FillWithRed;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float4 t : TEXCOORD3; float fog : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert(A a)
            {
                V o; UNITY_SETUP_INSTANCE_ID(a); UNITY_TRANSFER_INSTANCE_ID(a, o);
                float3 wp = TransformObjectToWorld(float3(1, 1, 1));
                float3 p = a.pos.xyz;
                float yf = p.y + _FlappYOffset;
                float xf = abs(p.x) + _FlappXOffset;
                float t = _Time.y; float tmul;
                #ifdef BUTTERFLY
                    xf = xf * 0.5; tmul = 0.2;
                #else
                    xf = xf * xf * xf; tmul = 0.5;
                #endif
                float flap = sin(p.y / 5) * yf * xf * cos((t + sin(wp.y * tmul)) * _FlappingSpeed);
                p.y += flap * _FlappYPower;
                if (p.x > _FlappXCenter) p.x -= flap * _FlappXPower * p.x;
                else if (p.x < -_FlappXCenter) p.x -= flap * _FlappXPower * p.x;
                p.z += flap * _FlappZPower;
                if (_WaveY > 0) p.y += sin((t + (cos((wp.x + wp.z) * _WaveY * 0.1) * 3)) * _WaveYSpeed) * _WaveY;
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
