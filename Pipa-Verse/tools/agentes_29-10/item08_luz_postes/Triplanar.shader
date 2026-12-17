// Material fotográfico com projeção triplanar (mesma matemática do
// jogo-pipa/src/world/Materials.ts): a textura é projetada pelas coordenadas
// do mundo, então caixas de qualquer tamanho não esticam e não precisam de UV.
// As contas são feitas nas coordenadas do Three.js (X invertido em relação à
// Unity) para as faixas da rua caírem exatamente no mesmo lugar.
Shader "PipaVerse/Triplanar"
{
    Properties
    {
        _Cor ("Cor (tinta)", Color) = (1, 1, 1, 1)
        _MapaCor ("Cor", 2D) = "white" {}
        _MapaNormal ("Normal", 2D) = "bump" {}
        _MapaRugosidade ("Rugosidade", 2D) = "white" {}
        _Metros ("Metros por repetição", Float) = 3
        _Rugosidade ("Rugosidade", Range(0, 1)) = 1
        _EscalaNormal ("Escala do normal", Float) = 1
        _TrocaPiso ("Piso: troca X por Z", Float) = 0
        _DeslocaPiso ("Piso: deslocamento", Vector) = (0, 0, 0, 0)
        _SuavidadeMax ("Suavidade máxima (grama/terra não brilham)", Range(0, 1)) = 1
        _Potencia ("Corte entre as projeções", Float) = 6
        _Desgaste ("Desgaste (manchas grandes e escorridos de sujeira)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        LOD 300

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Cor;
            float _Metros;
            float _Rugosidade;
            float _EscalaNormal;
            float _SuavidadeMax;
            float _TrocaPiso;
            float4 _DeslocaPiso;
            float _Potencia;
            float _Desgaste;
        CBUFFER_END

        TEXTURE2D(_MapaCor);        SAMPLER(sampler_MapaCor);
        TEXTURE2D(_MapaNormal);     SAMPLER(sampler_MapaNormal);
        TEXTURE2D(_MapaRugosidade); SAMPLER(sampler_MapaRugosidade);

        struct Tri
        {
            float3 w;
            float2 uvX, uvY, uvZ;
            float3 sgn;
        };

        // p e n em coordenadas do Three.js (x = -x da Unity)
        Tri TriSetup(float3 p, float3 n)
        {
            Tri t;
            float3 w = pow(abs(n), max(_Potencia, 1.0));
            t.w = w / (w.x + w.y + w.z);
            float s = 1.0 / _Metros;
            t.uvX = p.zy * s;
            t.uvY = (_TrocaPiso > 0.5 ? p.zx : p.xz) * s + _DeslocaPiso.xy;
            t.uvZ = p.xy * s;
            t.sgn = sign(n);
            return t;
        }

        float4 TriSample(TEXTURE2D_PARAM(tex, smp), Tri t)
        {
            return SAMPLE_TEXTURE2D(tex, smp, t.uvX) * t.w.x
                 + SAMPLE_TEXTURE2D(tex, smp, t.uvY) * t.w.y
                 + SAMPLE_TEXTURE2D(tex, smp, t.uvZ) * t.w.z;
        }

        // mistura UDN: cada projeção perturba o normal geométrico no seu plano
        float3 TriNormal(Tri t, float3 n)
        {
            float3 tnX = UnpackNormalScale(SAMPLE_TEXTURE2D(_MapaNormal, sampler_MapaNormal, t.uvX), _EscalaNormal);
            float3 tnY = UnpackNormalScale(SAMPLE_TEXTURE2D(_MapaNormal, sampler_MapaNormal, t.uvY), _EscalaNormal);
            float3 tnZ = UnpackNormalScale(SAMPLE_TEXTURE2D(_MapaNormal, sampler_MapaNormal, t.uvZ), _EscalaNormal);
            float3 pX = float3(0.0, tnX.y, tnX.x * t.sgn.x) * t.w.x;
            float3 pY = (_TrocaPiso > 0.5 ? float3(tnY.y * t.sgn.y, 0.0, tnY.x) : float3(tnY.x, 0.0, tnY.y * t.sgn.y)) * t.w.y;
            float3 pZ = float3(tnZ.x * t.sgn.z, tnZ.y, 0.0) * t.w.z;
            return normalize(n + pX + pY + pZ);
        }
        ENDHLSL

        // ------------------------------------------------------------ iluminação
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            // dois lados: fachadas, telhados e muros finos do jogo original eram de dupla face
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP   // 29/10/2026 (item 8): Forward+ — sem isto as luzes dos postes não chegam nas paredes/calçadas Triplanar
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"   // GPU Resident Drawer (07/10)

            // paredes e chão não espelham o céu (só vidro e carros)
            #define _ENVIRONMENTREFLECTIONS_OFF 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 staticLightmapUV : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                // profundidade para a névoa: o fator é calculado por pixel (o chão é
                // um quadrado de 1 km; por vértice a névoa cobriria tudo)
                float fogDepth : TEXCOORD2;
                DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 3);
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord : TEXCOORD4;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                VertexPositionInputs vp = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = vp.positionCS;
                o.positionWS = vp.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fogDepth = vp.positionCS.z;
                OUTPUT_LIGHTMAP_UV(v.staticLightmapUV, unity_LightmapST, o.staticLightmapUV);
                OUTPUT_SH(o.normalWS, o.vertexSH);
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                o.shadowCoord = GetShadowCoord(vp);
                #endif
                return o;
            }

            half4 Frag(Varyings i, bool frente : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 nWS = normalize(i.normalWS);
                if (!frente) nWS = -nWS; // verso: a normal aponta para quem olha
                // coordenadas do Three.js
                float3 p3 = float3(-i.positionWS.x, i.positionWS.y, i.positionWS.z);
                float3 n3 = float3(-nWS.x, nWS.y, nWS.z);
                Tri t = TriSetup(p3, n3);

                float4 cor = TriSample(TEXTURE2D_ARGS(_MapaCor, sampler_MapaCor), t) * _Cor;
                // [07/10] desgaste: manchas grandes (a própria textura em escala 7x, só a luminância) quebram a repetição e a
                // "parede de lego"; escorridos verticais escurecem as paredes (mais perto do pé de cada pano de 3 m)
                if (_Desgaste > 0.001)
                {
                    float2 uvM = (abs(n3.x) > abs(n3.z) ? p3.zy : p3.xy) / (_Metros * 7.0);
                    float macro = dot(SAMPLE_TEXTURE2D(_MapaCor, sampler_MapaCor, uvM + 0.37).rgb, float3(0.333, 0.333, 0.333));
                    float2 uvE = float2((abs(n3.x) > abs(n3.z) ? p3.z : p3.x) * 0.35, p3.y * 0.025);
                    float escorre = SAMPLE_TEXTURE2D(_MapaRugosidade, sampler_MapaRugosidade, uvE).g;
                    float parede = 1.0 - abs(n3.y);
                    float pe = saturate(1.0 - frac(p3.y / 3.0 + 0.02) * 1.6);
                    float f = lerp(1.0, 0.78 + 0.45 * macro, _Desgaste) * (1.0 - _Desgaste * parede * (0.14 * escorre + 0.10 * pe * pe));
                    cor.rgb *= f;
                }
                float rug = _Rugosidade * TriSample(TEXTURE2D_ARGS(_MapaRugosidade, sampler_MapaRugosidade), t).g;
                float3 n3p = TriNormal(t, n3);
                float3 normalWS = normalize(float3(-n3p.x, n3p.y, n3p.z));

                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.positionCS = i.positionCS;
                d.normalWS = normalWS;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                d.shadowCoord = i.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                #else
                d.shadowCoord = float4(0, 0, 0, 0);
                #endif
                float fogFactor = ComputeFogFactor(i.fogDepth);
                d.fogCoord = fogFactor;
                d.vertexLighting = half3(0, 0, 0);
                d.bakedGI = SAMPLE_GI(i.staticLightmapUV, i.vertexSH, normalWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.shadowMask = SAMPLE_SHADOWMASK(i.staticLightmapUV);

                SurfaceData s = (SurfaceData)0;
                s.albedo = cor.rgb;
                s.alpha = 1;
                s.metallic = 0;
                s.specular = half3(0, 0, 0);
                s.smoothness = min(saturate(1 - rug), _SuavidadeMax);
                s.occlusion = 1;
                s.emission = half3(0, 0, 0);
                s.normalTS = half3(0, 0, 1);

                half4 c = UniversalFragmentPBR(d, s);
                c.rgb = MixFog(c.rgb, fogFactor);
                return c;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------ sombra
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"   // GPU Resident Drawer (07/10)
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                float3 lightDirectionWS = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = positionCS;
                return o;
            }

            half4 ShadowFrag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        // ------------------------------------------------------------ profundidade
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"   // GPU Resident Drawer (07/10)

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthVert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                return o;
            }

            half DepthFrag(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        // ------------------------------------------------------------ normais (SSAO, decais)
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DNVert
            #pragma fragment DNFrag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"   // GPU Resident Drawer (07/10)

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings DNVert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 DNFrag(Varyings i) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(i.normalWS), 0.0);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
