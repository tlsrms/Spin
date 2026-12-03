Shader "SPIN/UI/Orbit Jog Wheel"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _JogWheelTex ("Jog Wheel Artwork", 2D) = "black" {}
        _CueNoteTex ("Cue Note Artwork", 2D) = "white" {}
        _CueInk ("Cue Ink", Color) = (.077, .078, .15, 1)
        _CuePaper ("Cue Paper", Color) = (1, .91, .80, 1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct Attributes
            {
                float4 position : POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0;
                float2 localPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _JogWheelTex;
            sampler2D _CueNoteTex;
            float4 _CueInk;
            float4 _CuePaper;
            float4 _ClipRect;

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.position);
                output.localPosition = input.position.xy;
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float4 color = input.color;
                // Solid geometry uses UV zero. Artwork occupies separate UV ranges.
                if (input.uv.x > 3.5)
                {
                    float2 offset = (input.uv.xy - float2(4.5, .5)) * 2;
                    float radius = length(offset);
                    float edge = max(.65 * fwidth(radius), .0001);
                    // The radius ratio keeps both lane rims the width of the inner lane's rim.
                    float rimScale = input.uv.z > 0 ? input.uv.z : 1;
                    float faceEdge = 1 - .21 * rimScale;
                    float trimEdge = 1 - .06 * rimScale;
                    // Use only the painted face. Radial masks define the circular silhouette.
                    float pigment = saturate(tex2D(_CueNoteTex, float2(.499, .493) + offset * .30).r * 2);
                    float face = 1 - smoothstep(faceEdge - edge, faceEdge + edge, radius);
                    float rim = 1 - smoothstep(trimEdge - edge, trimEdge + edge, radius);
                    float dotMask = 1 - smoothstep(.091 - edge, .091 + edge, radius);
                    float light = smoothstep(.75, .84, dot(offset, float2(-.65, .76)));
                    float3 rimColor = lerp(color.rgb, _CuePaper.rgb, light * .36);
                    color.rgb = lerp(_CueInk.rgb, rimColor, rim);
                    color.rgb = lerp(color.rgb, rimColor * lerp(.48, .78, pigment), face);
                    color.rgb = lerp(color.rgb, _CuePaper.rgb, dotMask);
                    color.a *= (1 - smoothstep(1 - edge, 1, radius)) * lerp(1, lerp(.25, 1, dotMask), face);
                }
                else if (input.uv.x > 1.5)
                {
                    float2 offset = input.uv.xy - float2(2.5, .5);
                    float radius = length(offset) * 2;
                    float edge = max(fwidth(radius), .0001);
                    float3 wheel = tex2D(_JogWheelTex, offset * .99 + float2(.497, .5)).rgb;
                    float peak = max(wheel.r, max(wheel.g, wheel.b));
                    // Keep the ink floor and compress reflections before compositing the notes.
                    #ifdef UNITY_COLORSPACE_GAMMA
                    wheel *= 1 - .22 * smoothstep(.078, .18, peak);
                    #else
                    wheel *= 1 - .38 * smoothstep(.007, .027, peak);
                    #endif
                    color.rgb *= wheel;
                    color.a *= 1 - smoothstep(1 - edge, 1, radius);
                }
                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(input.localPosition, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - .001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
