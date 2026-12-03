Shader "SPIN/UI/Selection Atmosphere"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _CockpitTex ("Cockpit Painting", 2D) = "black" {}
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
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
            Name "Selection Atmosphere"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0;
                float2 localPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            sampler2D _CockpitTex;
            float4 _ClipRect;

            float Hash21(float2 coordinates)
            {
                return frac(sin(dot(coordinates, float2(127.1, 311.7))) * 43758.5453);
            }

            float CloudNoise(float2 coordinates)
            {
                float2 cell = floor(coordinates);
                float2 fraction = frac(coordinates);
                float2 blend = fraction * fraction * (3 - 2 * fraction);
                return lerp(lerp(Hash21(cell), Hash21(cell + float2(1, 0)), blend.x),
                    lerp(Hash21(cell + float2(0, 1)), Hash21(cell + float2(1, 1)), blend.x), blend.y);
            }

            float CloudFractal(float2 coordinates)
            {
                float value = CloudNoise(coordinates) * .57;
                coordinates = float2(coordinates.x * 1.61 - coordinates.y * 1.17,
                    coordinates.x * 1.17 + coordinates.y * 1.61) + float2(13.2, 7.1);
                value += CloudNoise(coordinates) * .28;
                value += CloudNoise(coordinates * 2.07 + float2(5.4, 19.8)) * .15;
                return value;
            }

            float NebulaDensity(float2 coordinates, float2 noiseOffset, float shape)
            {
                float2 domain = coordinates * float2(3.4, 2.3) + float2(2.3, -4.2) + noiseOffset;
                float2 distortion = float2(CloudNoise(domain * .7),
                    CloudNoise(domain * .7 + float2(8.7, 3.2))) - .5;
                float clouds = CloudFractal(domain + distortion * 2.2);
                float filaments = 1 - abs(CloudFractal(domain * 2.4 + distortion * 3.1) * 2 - 1);
                float dust = smoothstep(.46, .68, CloudFractal(domain * 1.5 + float2(17.1, 2.4)));
                float lane = coordinates.y - coordinates.x * .22 + distortion.y * .35;
                float envelope = exp(-5 * lane * lane);
                if (shape > .5 && shape < 1.5)
                {
                    float tide = coordinates.y - .32 * sin(coordinates.x * 2.8 + distortion.x * .7) + distortion.y * .18;
                    envelope = exp(-14 * tide * tide);
                }
                else if (shape > 1.5 && shape < 2.5)
                {
                    float cloudRadius = length(coordinates);
                    float cloudAngle = atan2(coordinates.y, coordinates.x);
                    float arms = .5 + .5 * cos(cloudAngle * 2 - cloudRadius * 10 + distortion.x * 1.3);
                    envelope = pow(arms, 4) * smoothstep(.1, .3, cloudRadius)
                        * (1 - smoothstep(.65, 1.05, cloudRadius));
                }
                else if (shape > 2.5 && shape < 3.5)
                {
                    float facet = abs(coordinates.x * .85 + coordinates.y * .25)
                        + abs(coordinates.y * 1.3 - coordinates.x * .1);
                    envelope = pow(saturate(1 - facet), .65);
                    filaments *= .65 + .35 * step(0, coordinates.x - coordinates.y * .6);
                }
                else if (shape > 3.5 && shape < 4.5)
                {
                    float2 stretched = coordinates * float2(.82, 1.3);
                    float cloudRadius = length(stretched);
                    float cloudAngle = atan2(stretched.y, stretched.x);
                    float stream = cloudRadius - .62 - .08 * sin(cloudAngle * 2 + clouds * 2);
                    float swirl = .5 + .5 * sin(cloudAngle * 2 + cloudRadius * 6 + distortion.x);
                    envelope = exp(-26 * stream * stream) * (.3 + .7 * swirl * swirl);
                }
                else if (shape > 4.5)
                {
                    float fold = coordinates.y - .3 * sin(coordinates.x * 4 + distortion.x);
                    float branchOffset = abs(fold) - .16 - .12 * coordinates.x;
                    envelope = exp(-35 * branchOffset * branchOffset);
                    filaments *= .5 + .5 * sin(coordinates.x * 9 + clouds * 4);
                }
                float edges = 1 - smoothstep(.68, 1, max(abs(coordinates.x), abs(coordinates.y)));
                return smoothstep(.24, .78, clouds) * (.22 + filaments * .78)
                    * (1 - dust * .88) * envelope * edges;
            }

            v2f vert(appdata input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.localPosition = input.vertex.xy;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            float4 frag(v2f input) : SV_Target
            {
                float4 color = input.color;
                // Solid geometry, compact stellar glows, and irregular nebulae share one authored material.
                if (input.uv.x < -2.5)
                    color *= tex2D(_CockpitTex, input.uv.xy + float2(4, 0));
                else if (input.uv.x > 4.5)
                {
                    float shape = floor((input.uv.x - 4) / 4);
                    color.a *= NebulaDensity(input.uv.xy - float2(6 + shape * 4, 0), input.uv.zw, shape);
                }
                else if (input.uv.x > .5)
                {
                    float2 glowOffset = input.uv.xy - float2(2, 0);
                    float distanceSquared = dot(glowOffset, glowOffset);
                    float falloff = exp(-5 * distanceSquared);
                    color.a *= saturate((falloff - .006737947) / .993262053);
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
