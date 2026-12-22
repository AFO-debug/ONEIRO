// Superficie de los escenarios hechos en Blender: textura pixelada, luz simple, las dos
// caras visibles y la niebla del proyecto. "_NoFog" la quita en los interiores oscuros.
Shader "Oneiro/LevelSurface"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Textura", 2D) = "white" {}
        _Glow ("Luz propia", Range(0, 2)) = 0
        _NoFog ("Sin niebla", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off

        CGPROGRAM
        #pragma surface surf Lambert addshadow nofog finalcolor:ApplyFog
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        half _Glow;
        half _NoFog;

        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float facing : VFACE;
        };

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Emission = c.rgb * _Glow;
            o.Normal = float3(0, 0, IN.facing < 0 ? -1 : 1);
            o.Alpha = 1;
        }

        void ApplyFog (Input IN, SurfaceOutput o, inout fixed4 color)
        {
            float d = distance(IN.worldPos, _WorldSpaceCameraPos) * unity_FogParams.x;
            float visible = saturate(max(exp2(-d * d), _NoFog));
            #ifdef UNITY_PASS_FORWARDADD
                color.rgb *= visible;
            #else
                color.rgb = lerp(unity_FogColor.rgb, color.rgb, visible);
            #endif
        }
        ENDCG
    }
    FallBack "Diffuse"
}
