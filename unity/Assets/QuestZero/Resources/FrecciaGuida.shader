Shader "QuestZero/FrecciaGuida"
{
    // Le frecce della guida: segni piatti, senza luci né ombre della scena, per non confonderle con quelle dell'edificio.
    // La luce scorre lungo il percorso, un'onda morbida ogni secondo e mezzo che non si spegne mai del tutto (RNF-17).
    Properties
    {
        _Colore ("Colore", Color) = (0.1, 0.72, 1, 1)
        _Fase ("Ritardo dell'onda, in cicli", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _Davanti ("Test di profondità", Float) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+20" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            ZTest [_Davanti]
            Offset -2, -2
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Colore;
                float _Fase;
                float _Davanti;
            CBUFFER_END
            struct Dati { float4 posto : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Punto { float4 posto : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Punto vert (Dati d)
            {
                Punto p;
                UNITY_SETUP_INSTANCE_ID(d);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(p);
                p.posto = TransformObjectToHClip(d.posto.xyz);
                p.uv = d.uv * 2 - 1;
                return p;
            }
            half4 frag (Punto p) : SV_Target
            {
                float lato = abs(p.uv.x);
                float bordo = max(abs(p.uv.y + lato * 0.9 - 0.42) / 1.35 - 0.3, lato - 0.82);
                float liscio = max(fwidth(bordo), 0.001);
                half forma = saturate(0.5 - bordo / liscio);
                half dentro = saturate(0.5 - (bordo + 0.09) / liscio);
                half onda = 0.5 + 0.5 * cos(6.2832 * (_Time.y / 1.5 - _Fase));
                half3 tinta = lerp(half3(1, 1, 1), _Colore.rgb * lerp(0.7, 1.15, onda), dentro);
                return half4(tinta, forma * lerp(0.6, 1, onda));
            }
            ENDHLSL
        }
    }
}
