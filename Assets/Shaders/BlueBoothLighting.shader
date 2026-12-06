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
        [HideInInspector] _BoothEquipmentPosition ("Equipment Light Position", Vector) = (0, 0, 1, 0)
        [HideInInspector] _BoothEquipmentColor ("Equipment Light Color", Vector) = (0, 0, 0, 0)
        [HideInInspector] _BoothAmbient ("Booth Ambient", Vector) = (1, 1, 1, 1)
        _LampSpill ("Lamp Spill", Range(0, 1)) = 0
        _InkDetail ("Ink Edge Detail", Range(0, 0.5)) = 0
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
            float4 _MainTex_TexelSize;
            half4 _Color;
            half _UseSurfaceMap;
            half _LampSpill;
            half _InkDetail;
            half4 _TextureSampleAdd;
            float4 _ClipRect;
            float _UIMaskSoftnessX;
            float _UIMaskSoftnessY;
            float4 _BoothDimensions;
            float4 _BoothKeyPosition;
            half4 _BoothKeyColor;
            float4 _BoothEquipmentPosition;
            half4 _BoothEquipmentColor;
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

            half4 SampleArtwork(float2 uv)
            {
                half4 center = tex2D(_MainTex, uv);
                if (_InkDetail > 0)
                {
                    float2 pixel = _MainTex_TexelSize.xy;
                    half4 left = tex2D(_MainTex, uv - float2(pixel.x, 0));
                    half4 right = tex2D(_MainTex, uv + float2(pixel.x, 0));
                    half4 top = tex2D(_MainTex, uv + float2(0, pixel.y));
                    half4 bottom = tex2D(_MainTex, uv - float2(0, pixel.y));
                    half solid = min(center.a, min(min(left.a, right.a), min(top.a, bottom.a)));
                    const half3 luminanceWeights = half3(.213, .715, .072);
                    half luminance = dot(center.rgb, luminanceWeights);
                    half surrounding = dot((left.rgb + right.rgb + top.rgb + bottom.rgb) * .25,
                        luminanceWeights);
                    // Reinforce only existing dark strokes inside the silhouette, without bright halos.
                    half stroke = smoothstep(.025, .17, surrounding - luminance)
                        * (1.0 - smoothstep(.09, .32, luminance)) * smoothstep(.96, .99, solid);
                    center.rgb *= 1.0 - _InkDetail * stroke;
                }
                return center;
            }

            half4 Frag(Interpolators input) : SV_Target
            {
                half4 color = (SampleArtwork(input.uv) + _TextureSampleAdd) * input.color;
                half4 surface = lerp(half4(.5, .5, .12, 0), tex2D(_SurfaceTex, input.uv), _UseSurfaceMap);
                half2 slope = surface.rg * 2.0 - 1.0;
                half3 normal = half3(slope, sqrt(saturate(1.0 - dot(slope, slope))));
                half4 field = tex2D(_BoothLightMap, input.boothUV);
                half3 key = _BoothKeyColor.rgb * field.a;
                half3 accents = field.rgb * 2.0;
                float2 position = input.boothUV * _BoothDimensions.xy;
                float2 offset = _BoothKeyPosition.xy - position;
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
                // Widen the pool below the practical lamp while keeping its origin fixed to the fixture.
                half descent = max(0, lampOffset.y);
                half poolWidth = .065 + .32 * descent;
                half side = abs(lampOffset.x - lampLean * descent);
                half pool = smoothstep(-.015, .09, lampOffset.y)
                    * (1.0 - smoothstep(poolWidth * .52, poolWidth, side))
                    * (1.0 - smoothstep(.24, .64, descent));
                half spill = _LampSpill * max(nearLamp * nearLamp, pool);
                diffuse += (key * spill * .42 + accents * (_LampSpill * .28)) * paint;
                bounce = bounce * lerp(1.0, .52, _LampSpill) + spill * .048;
                half3 reflection = key * (highlight * .14 + bounce) + accents * .046;
                half3 emission = key * hotspot * (.48 + _LampSpill * .15)
                    + accents * (.79 + _LampSpill * .38);

                if (_BoothEquipmentPosition.w > 0.0)
                {
                    float2 rackOffset = _BoothEquipmentPosition.xy - position;
                    float2 rackRadius = rackOffset * _BoothEquipmentPosition.w;
                    half rackFalloff = saturate(1.0 - dot(rackRadius, rackRadius));
                    half3 rackLight = _BoothEquipmentColor.rgb * (rackFalloff * rackFalloff);
                    half3 rackDirection = normalize(float3(rackOffset, _BoothEquipmentPosition.z));
                    half rackFacing = saturate(dot(normal, rackDirection));
                    half3 rackHalfway = normalize(rackDirection + half3(0, 0, 1));
                    half rackSpecular = pow(saturate(dot(normal, rackHalfway)), lerp(8.0, 26.0, surface.b));
                    diffuse += rackLight * (.19 + .73 * rackFacing) * paint;
                    reflection += rackLight * (.026 + rackSpecular * surface.b * .29);
                    emission += rackLight * .22;
                }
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
