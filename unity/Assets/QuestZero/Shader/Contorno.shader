Shader "QuestZero/Contorno"
{
    // Guscio un poco più grande dell'oggetto, visto da dietro: resta solo il bordo. Fisso, senza lampeggi (RNF-17).
    Properties
    {
        _Colore ("Colore", Color) = (0.2, 0.85, 1, 1)
        _Spessore ("Spessore a un metro, in metri", Float) = 0.006
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Colore;
                float _Spessore;
            CBUFFER_END
            struct Dati { float4 posto : POSITION; float3 normale : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Punto { float4 posto : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            Punto vert (Dati d)
            {
                Punto p;
                UNITY_SETUP_INSTANCE_ID(d);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(p);
                float3 m = TransformObjectToWorld(d.posto.xyz);
                float lontano = distance(m, GetCameraPositionWS());
                m += TransformObjectToWorldNormal(d.normale) * _Spessore * clamp(lontano, 0.6, 12);
                p.posto = TransformWorldToHClip(m);
                return p;
            }
            half4 frag () : SV_Target { return _Colore; }
            ENDHLSL
        }
    }
}
