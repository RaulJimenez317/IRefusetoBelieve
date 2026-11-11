Shader "I Refuse To Believe/Survivor Face Lit"
{
    Properties
    {
        [MainTexture] _BaseMap("Original Albedo",2D)="white"{}
        [MainColor] _BaseColor("Color",Color)=(1,1,1,1)
        _EyeMapping("Local UV correspondence",2D)="black"{}
        _Smoothness("Smoothness",Range(0,1))=.5
        _Metallic("Metallic",Range(0,1))=0
        _MetallicGlossMap("Metallic Map",2D)="white"{}
        _SpecColor("Specular",Color)=(.2,.2,.2,1)
        _SpecGlossMap("Specular Map",2D)="white"{}
        _BumpScale("Normal Scale",Float)=1
        [Normal] _BumpMap("Normal",2D)="bump"{}
        _OcclusionStrength("Occlusion",Range(0,1))=1
        _OcclusionMap("Occlusion Map",2D)="white"{}
        [HDR] _EmissionColor("Emission",Color)=(0,0,0,1)
        _EmissionMap("Emission Map",2D)="white"{}
        _Cutoff("Cutoff",Float)=.5
        _Cull("Cull",Float)=2
        [HideInInspector] _Surface("Surface",Float)=0
        [HideInInspector] _Blend("Blend",Float)=0
        [HideInInspector] _AlphaClip("Alpha Clip",Float)=0
        [HideInInspector] _SrcBlend("Source Blend",Float)=1
        [HideInInspector] _DstBlend("Destination Blend",Float)=0
        [HideInInspector] _ZWrite("Z Write",Float)=1
        [HideInInspector] _WorkflowMode("Workflow",Float)=1
        [HideInInspector] _ReceiveShadows("Receive Shadows",Float)=1
    }
    SubShader
    {
        Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "UniversalMaterialType"="Lit"}
        LOD 300
        Pass
        {
            Name "ForwardLit"
            Tags {"LightMode"="UniversalForwardOnly"}
            Cull [_Cull]
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _ _FACE_DUELIST _FACE_YOUNG _FACE_POLICE
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #pragma shader_feature_local_fragment _OCCLUSIONMAP
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _SPECULAR_SETUP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            TEXTURE2D(_EyeMapping);SAMPLER(sampler_EyeMapping);
            struct Attributes {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 tangentOS:TANGENT;float2 uv:TEXCOORD0;float4 face:TEXCOORD2;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Varyings {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float3 normalWS:TEXCOORD1;float3 positionWS:TEXCOORD2;float4 tangentWS:TEXCOORD3;float4 face:TEXCOORD4;float4 shadowCoord:TEXCOORD5;float fog:TEXCOORD6;UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO};
            Varyings Vert(Attributes input)
            {
                Varyings o=(Varyings)0;UNITY_SETUP_INSTANCE_ID(input);UNITY_TRANSFER_INSTANCE_ID(input,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p=GetVertexPositionInputs(input.positionOS.xyz);VertexNormalInputs n=GetVertexNormalInputs(input.normalOS,input.tangentOS);
                o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=n.normalWS;o.tangentWS=float4(n.tangentWS,input.tangentOS.w*GetOddNegativeScale());o.uv=TRANSFORM_TEX(input.uv,_BaseMap);o.face=input.face;o.shadowCoord=GetShadowCoord(p);o.fog=ComputeFogFactor(p.positionCS.z);return o;
            }
            half4 Frag(Varyings input):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                SurfaceData surface;InitializeStandardLitSurfaceData(input.uv,surface);
                if(input.face.w>.5&&input.face.y>.75)
                {
                    // Bind-space coordinates follow the existing skin; only albedo sampling is corrected.
                    float3 p=input.face.xyz;float2 query=p.xy;float mask=0;
                    float fill=0;float2 skinQuery=p.xy;
                    #if defined(_FACE_DUELIST)
                    // The remaining iris is painted on the front lock, not on the face behind it.
                    // Sample neighbouring original hair only within this measured bind-space patch.
                    float hairPatch=1-smoothstep(.62,1.12,length((p.xy-float2(.022,.899))/float2(.014,.018)));
                    hairPatch*=smoothstep(.085,.095,p.z);
                    if(hairPatch>.0001)
                    {
                        float2 hairQuery=p.xy+float2(0,.036);
                        float4 hairMapping=SAMPLE_TEXTURE2D(_EyeMapping,sampler_EyeMapping,(hairQuery-float2(-.12,.75))/float2(.24,.25));
                        if(hairMapping.a>.5)
                        {
                            half3 hairColour=SAMPLE_TEXTURE2D_LOD(_BaseMap,sampler_BaseMap,hairMapping.xy*_BaseMap_ST.xy+_BaseMap_ST.zw,0).rgb;
                            surface.albedo=lerp(surface.albedo,hairColour*_BaseColor.rgb,hairPatch);
                        }
                    }
                    mask=smoothstep(.856,.866,p.y)*(1-smoothstep(.918,.926,p.y));
                    mask*=(p.x>0?smoothstep(.001,.007,p.x):smoothstep(.008,.016,abs(p.x)))*(1-smoothstep(.048,.071,abs(p.x)));
                    if(p.x>0)mask*=(1-smoothstep(.040,.055,p.x))*smoothstep(.025,.04,p.z);
                    if(p.x>.006&&p.z>.08)mask=0;
                    query.y+=.0206;
                    if(p.x>.006)query.x=-p.x; // Visible skin behind the lock uses the unobstructed matching eye.
                    fill=smoothstep(.895,.902,p.y);skinQuery=float2(-.02689,.87441);
                    #elif defined(_FACE_YOUNG)
                    mask=smoothstep(.811,.821,p.y)*(1-smoothstep(.872,.881,p.y));
                    mask*=smoothstep(.014,.022,abs(p.x))*(1-smoothstep(.058,.073,abs(p.x)));
                    if(p.z>.078)mask=0;
                    if(p.y>.873&&p.x<-.05)mask*=1-smoothstep(.873,.881,p.y);
                    query.y+=.0244;
                    fill=smoothstep(.850,.859,p.y);skinQuery=float2(.00474,.88165);
                    #elif defined(_FACE_POLICE)
                    mask=smoothstep(.910,.917,p.y)*(1-smoothstep(.956,.966,p.y));
                    mask*=1-smoothstep(.039,.063,abs(p.x+.012));
                    query.y+=.017;
                    fill=smoothstep(.934,.942,p.y);skinQuery=float2(-.012,.963);
                    #endif
                    if(mask>.0001)
                    {
                        float2 projected=(query-float2(-.12,.75))/float2(.24,.25);
                        float4 mapping=SAMPLE_TEXTURE2D(_EyeMapping,sampler_EyeMapping,projected);
                        if(p.z>0&&(fill>.8||(mapping.a>.5&&abs(mapping.z-p.z)<.03)))
                        {
                            // Explicit source mip avoids unrelated atlas-island derivatives at UV seams.
                            half4 recoloured=SAMPLE_TEXTURE2D_LOD(_BaseMap,sampler_BaseMap,mapping.xy*_BaseMap_ST.xy+_BaseMap_ST.zw,0);
                            float4 skinMapping=SAMPLE_TEXTURE2D(_EyeMapping,sampler_EyeMapping,(skinQuery-float2(-.12,.75))/float2(.24,.25));
                            half3 skinColour=SAMPLE_TEXTURE2D_LOD(_BaseMap,sampler_BaseMap,skinMapping.xy*_BaseMap_ST.xy+_BaseMap_ST.zw,0).rgb;
                            recoloured.rgb=lerp(recoloured.rgb,skinColour,fill);
                            if(max(recoloured.r,max(recoloured.g,recoloured.b))>.003){surface.albedo=lerp(surface.albedo,recoloured.rgb*_BaseColor.rgb,mask);surface.smoothness=lerp(surface.smoothness,.08,mask);}
                        }
                    }
                }
                InputData data=(InputData)0;data.positionWS=input.positionWS;data.positionCS=input.positionCS;data.viewDirectionWS=GetWorldSpaceNormalizeViewDir(input.positionWS);data.shadowCoord=input.shadowCoord;data.fogCoord=input.fog;
                half3 bitangent=cross(input.normalWS,input.tangentWS.xyz)*input.tangentWS.w;
                data.normalWS=NormalizeNormalPerPixel(TransformTangentToWorld(surface.normalTS,half3x3(input.tangentWS.xyz,bitangent,input.normalWS)));
                data.bakedGI=SampleSH(data.normalWS);data.vertexLighting=VertexLighting(input.positionWS,data.normalWS);data.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(input.positionCS);data.shadowMask=half4(1,1,1,1);
                half4 color=UniversalFragmentPBR(data,surface);color.rgb=MixFog(color.rgb,data.fogCoord);return color;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
