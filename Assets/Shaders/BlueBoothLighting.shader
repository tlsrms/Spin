Shader "SPIN/UI/Blue Booth Lighting"
{
    Properties
    {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        [NoScaleOffset] _SurfaceTex ("Normal XY / Smoothness / Emission", 2D) = "gray" {}
        [HideInInspector] [NoScaleOffset] _BoothLightMap ("Booth Light Map", 2D) = "black" {}
        [HideInInspector] _BoothDimensions ("Booth Dimensions", Vector) = (1, 1, 0, 0)
        [HideInInspector] _BoothKeyPosition ("Booth Key Position", Vector) = (0, 0, 1, 0)
        [HideInInspector] _BoothKeyColor ("Booth Key Color", Vector) = (0, 0, 0, 0)
        [HideInInspector] _BoothAmbient ("Booth Ambient", Vector) = (1, 1, 1, 1)
        _UseSurfaceMap ("Use Surface Map", Float) = 0
        _Color ("Tint", Color) = (1, 1, 1, 1)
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
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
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
        Blend One OneMinusSrcAlpha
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

            struct Attributes
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 boothUV : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Interpolators
            {
                float4 vertex : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 boothUV : TEXCOORD1;
                float4 clipMask : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            sampler2D _SurfaceTex;
            sampler2D _BoothLightMap;
            float4 _MainTex_ST;
            half4 _Color;
            half _UseSurfaceMap;
            half4 _TextureSampleAdd;
            float4 _ClipRect;
            float _UIMaskSoftnessX;
            float _UIMaskSoftnessY;
            float4 _BoothDimensions;
            float4 _BoothKeyPosition;
            half4 _BoothKeyColor;
            half4 _BoothAmbient;

            Interpolators Vert(Attributes input)
            {
                Interpolators output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.color = input.color * _Color;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);

                output.boothUV = input.boothUV;

                float4 clipRect = clamp(_ClipRect, -2e10, 2e10);
                float2 pixelSize = output.vertex.w / abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                float2 softness = float2(_UIMaskSoftnessX, _UIMaskSoftnessY);
                output.clipMask = float4(input.vertex.xy * 2.0 - clipRect.xy - clipRect.zw,
                    0.25 / (0.25 * softness + abs(pixelSize)));
                return output;
            }

            half4 Frag(Interpolators input) : SV_Target
            {
                half4 color = (tex2D(_MainTex, input.uv) + _TextureSampleAdd) * input.color;
                half4 surface = lerp(half4(.5, .5, .12, 0), tex2D(_SurfaceTex, input.uv), _UseSurfaceMap);
                half2 slope = surface.rg * 2.0 - 1.0;
                half3 normal = half3(slope, sqrt(saturate(1.0 - dot(slope, slope))));
                half4 field = tex2D(_BoothLightMap, input.boothUV);
                half3 key = _BoothKeyColor.rgb * field.a;
                half3 accents = field.rgb * 2.0;
                float2 offset = _BoothKeyPosition.xy - input.boothUV * _BoothDimensions.xy;
                half3 direction = normalize(float3(offset, max(_BoothKeyPosition.z, .001)));
                half facing = saturate(dot(normal, direction));
                half edge = max(fwidth(facing), .029);
                half cel = .10 + .33 * smoothstep(.37 - edge, .37 + edge, facing)
                    + .43 * smoothstep(.65 - edge, .65 + edge, facing);
                float2 lampOffset = offset * _BoothKeyPosition.w;
                half radius = length(lampOffset);
                half hotspot = 1.0 - smoothstep(.035, .24, radius);
                half nearLamp = 1.0 - smoothstep(.045, .39, radius);
                half lampLean = _BoothKeyPosition.x < _BoothDimensions.x * .5 ? -.40 : .40;
                half downlight = smoothstep(.025, .17, lampOffset.y)
                    * (1.0 - smoothstep(.12, .30, abs(lampOffset.x - lampLean * lampOffset.y)))
                    * (1.0 - smoothstep(.18, .56, radius));
                half3 halfway = normalize(direction + half3(0, 0, 1));
                half specular = pow(saturate(dot(normal, halfway)), lerp(8.0, 32.0, surface.b));
                half highlight = smoothstep(.34, .55, specular) * facing * surface.b;
                half luminance = dot(color.rgb, half3(.213, .715, .072));
                half channelMax = max(color.r, max(color.g, color.b));
                // Saturated cobalt paint can have low luminance even when it is far above the ink.
                half paint = smoothstep(.017, .105, max(luminance, channelMax * .58));
                half3 diffuse = _BoothAmbient.rgb + (key * cel + accents * .58) * paint;
                // Concentrate the warm bounce around the lamp and along its path down the wall.
                half bounce = (.092 * nearLamp * nearLamp + .055 * downlight)
                    * smoothstep(.07, .64, facing);
                half3 reflection = key * (highlight * .14 + bounce) + accents * .046;
                half3 emission = key * hotspot * .48 + accents * .79;
                color.rgb = color.rgb * diffuse + reflection * paint * paint
                    + emission * surface.a * paint;

                #ifdef UNITY_UI_CLIP_RECT
                float2 mask = saturate((_ClipRect.zw - _ClipRect.xy - abs(input.clipMask.xy)) * input.clipMask.zw);
                color.a *= mask.x * mask.y;
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
