Shader "HoloLimb/Piano Finish"
{
    Properties
    {
        _Color ("Finish", Color) = (1,1,1,1)
        _Desk ("Desktop background", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Input
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output
            {
                float4 vertex : SV_POSITION;
                half3 finish : TEXCOORD0;
                float2 deskCoord : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            half4 _Color;
            float _Desk;
            Output vert(Input v)
            {
                Output o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Output, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.finish = _Color.rgb * v.color.r + v.color.g;
                o.deskCoord = v.vertex.xz;
                return o;
            }
            half4 frag(Output i) : SV_Target
            {
                // In the Editor only, show a muted studio surface with a contact shadow.
                if (_Desk > .5)
                {
                    float2 p = i.deskCoord;
                    float haze = exp(-7 * dot(p-float2(-.21,.26), p-float2(-.21,.26)));
                    float wash = exp(-13 * dot(p-float2(.23,.17), p-float2(.23,.17)));
                    float3 col = float3(.006,.011,.029) + haze*float3(.012,.065,.09) + wash*float3(.038,.023,.079);
                    float2 grid = abs(frac(p * 40 + .5) - .5);
                    col += (1-smoothstep(.008,.04,length(grid))) * float3(.020,.035,.044);
                    float2 d = abs(p + float2(0,.009))-float2(.157,.059);
                    float dist = length(max(d,0))-.021;
                    if (_Desk < 1.5) col *= .25+.75*smoothstep(-.01,.028,dist);
                    return half4(col,1);
                }
                return half4(i.finish,1);
            }
            ENDCG
        }
    }
}
