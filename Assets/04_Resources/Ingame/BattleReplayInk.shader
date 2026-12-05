Shader "Puzzle/Battle Replay Ink"
{
    Properties
    {
        [PerRendererData] _MainTex ("재생 화면", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct Vertex
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };
            struct Pixel
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 canvasPosition : TEXCOORD1;
                fixed alpha : COLOR;
            };
            sampler2D _MainTex;
            float4 _ClipRect;

            Pixel vert(Vertex input)
            {
                Pixel output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.canvasPosition = input.position.xy;
                output.alpha = input.color.a;
                return output;
            }

            fixed4 frag(Pixel input) : SV_Target
            {
                half3 rgb = tex2D(_MainTex, input.uv).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    rgb = LinearToGammaSpace(rgb);
                #endif
                half light = dot(rgb, half3(0.28h, 0.55h, 0.17h));
                half3 ink = lerp(half3(0.045h, 0.052h, 0.058h), half3(0.48h, 0.50h, 0.51h), light);
                #ifndef UNITY_COLORSPACE_GAMMA
                    ink = GammaToLinearSpace(ink);
                #endif
                fixed alpha = input.alpha;
                #ifdef UNITY_UI_CLIP_RECT
                    alpha *= UnityGet2DClipping(input.canvasPosition, _ClipRect);
                #endif
                return fixed4(ink, alpha);
            }
            ENDCG
        }
    }
}
