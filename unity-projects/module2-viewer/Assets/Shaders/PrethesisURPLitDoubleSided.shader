Shader "Prethesis/URP Lit Double Sided"
{
    // Lightweight double-sided URP Lit shader for Module 2 (Pre-thesis Web Graphics Research).
    //
    // Why this shader is needed:
    // Built-in URP Lit renders both sides when _Cull = 0 (Off), but omits SV_IsFrontFace / VFACE
    // normal flipping in its forward pass. Back-facing or inverted-normal polygons (such as
    // Cube.007's outer top frame, Cube.046's rear I/O panel, Cube.063's rear PCIe bracket, and
    // Cube.101 Sub[08]'s RTX 2060 backplate) therefore evaluate dot(N, L) <= 0 for lights on
    // the camera side and appear dark.
    //
    // This shader keeps standard URP PBR shading and property names (_BaseMap, _BaseColor,
    // _Metallic, _Smoothness, _Cull) while flipping input.normalWS on back-facing fragments via
    // SRP Core's cross-API FRONT_FACE_SEMANTIC / IS_FRONT_VFACE macros. Desktop DX12 compilation
    // passed in Editor shader logs; WebGL build compatibility remains to be verified in Task 4.6.
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _Metallic("Metallic", Range(0.0, 1.0)) = 0.0
        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.5
        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
        [HDR] _EmissionColor("Emission Color", Color) = (0, 0, 0, 1)
        _EmissionMap("Emission Map", 2D) = "white" {}

        // Standard URP Lit render-state and SRP Batcher properties
        _Surface("Surface", Float) = 0.0
        _Blend("Blend", Float) = 0.0
        _Cull("Cull", Float) = 0.0
        _AlphaClip("Alpha Clip", Float) = 0.0
        _SrcBlend("SrcBlend", Float) = 1.0
        _DstBlend("DstBlend", Float) = 0.0
        _ZWrite("ZWrite", Float) = 1.0
        _ReceiveShadows("Receive Shadows", Float) = 1.0

        // Obsolete / compatibility aliases kept synchronized with _BaseMap and _BaseColor
        [HideInInspector] _MainTex("BaseMap", 2D) = "white" {}
        [HideInInspector] _Color("Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _SpecColor("Specular", Color) = (0.2, 0.2, 0.2, 1)
        [HideInInspector] _BumpScale("Bump Scale", Float) = 1.0
        [HideInInspector] _Parallax("Parallax", Float) = 0.005
        [HideInInspector] _OcclusionStrength("Occlusion Strength", Float) = 1.0
        [HideInInspector] _ClearCoatMask("Clear Coat Mask", Float) = 0.0
        [HideInInspector] _ClearCoatSmoothness("Clear Coat Smoothness", Float) = 0.0
        [HideInInspector] _DetailAlbedoMap("Detail Albedo", 2D) = "linearGrey" {}
        [HideInInspector] _BumpMap("Normal Map", 2D) = "bump" {}
        [HideInInspector] _DetailAlbedoMapScale("Detail Albedo Scale", Float) = 1.0
        [HideInInspector] _DetailNormalMapScale("Detail Normal Scale", Float) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend[_SrcBlend][_DstBlend]
            ZWrite[_ZWrite]
            Cull[_Cull]

            HLSLPROGRAM
            // Shader Model 3.0+ is required for SV_IsFrontFace / VFACE.
            #pragma target 3.0
            #pragma vertex LitPassVertex
            #pragma fragment DoubleSidedLitFragment

            #pragma shader_feature_local _RECEIVE_SHADOWS_OFF
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _SPECULARHIGHLIGHTS_OFF
            #pragma shader_feature_local_fragment _ENVIRONMENTREFLECTIONS_OFF

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            void DoubleSidedLitFragment(
                Varyings input,
                FRONT_FACE_TYPE faceFlag : FRONT_FACE_SEMANTIC,
                out half4 outColor : SV_Target0)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Flip the interpolated world-space normal when rasterizing the back face of a
                // triangle so direct lighting and glossy reflections orient toward the camera side.
                half normalSign = IS_FRONT_VFACE(faceFlag, 1.0h, -1.0h);
                input.normalWS *= normalSign;

                SurfaceData surfaceData;
                InitializeStandardLitSurfaceData(input.uv, surfaceData);

                InputData inputData;
                InitializeInputData(input, surfaceData.normalTS, inputData);
                InitializeBakedGIData(input, inputData);

                half4 shaded = UniversalFragmentPBR(inputData, surfaceData);
                shaded.rgb = MixFog(shaded.rgb, inputData.fogCoord);
                shaded.a = OutputAlpha(shaded.a, IsSurfaceTypeTransparent());
                outColor = shaded;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            // Cull Back in ShadowCaster prevents inverted outer polygons (such as Cube.007's
            // top frame facing -Y) from offsetting shadow normal bias toward the overhead light
            // and self-shadowing themselves.
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull[_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull[_Cull]

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
