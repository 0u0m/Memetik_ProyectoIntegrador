Shader "Vida/Particula"
{
    // Particulas del ambiente (luciernagas, polvo, hojas, neblina, fuegos fatuos).
    // _Brillo = 1: suma luz (luciernagas, polvo, fuegos fatuos). _Brillo = 0: mezcla normal (hojas, neblina).
    // _Suave: se desvanece al tocar el piso o paredes (para que no se vea el corte).
    Properties
    {
        _MainTex ("Textura", 2D) = "white" {}
        [HDR] _Color ("Color", Color) = (1,1,1,1)
        [Toggle] _Brillo ("Suma luz", Float) = 0
        _Suave ("Borde suave (distancia)", Float) = 1.5
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst", Float) = 10
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Caras", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half _Brillo;
                float _Suave;
            CBUFFER_END

            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; float4 screenPos : TEXCOORD1; float fog : TEXCOORD2; };

            V vert (A i)
            {
                V o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.uv = TRANSFORM_TEX(i.uv, _MainTex);
                o.color = i.color;
                o.screenPos = ComputeScreenPos(p.positionCS);
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag (V i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color * _Color;
                // borde suave contra lo que hay detras
                float2 suv = i.screenPos.xy / i.screenPos.w;
                float escena = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float yo = i.screenPos.w;
                c.a *= saturate((escena - yo) / max(_Suave, 0.01));
                if (_Brillo > 0.5)
                {
                    c.rgb *= c.a;                       // aditivo
                    c.rgb = MixFogColor(c.rgb, half3(0,0,0), i.fog);
                }
                else c.rgb = MixFog(c.rgb, i.fog);
                return c;
            }
            ENDHLSL
        }
    }
}
