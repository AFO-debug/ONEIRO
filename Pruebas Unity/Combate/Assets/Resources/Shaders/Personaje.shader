// Personajes y armas: luz suave, un borde claro que los separa del fondo,
// detalles que brillan (corazón, vitrales) y un destello al recibir golpes.
Shader "Oneiro/Personaje"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Textura", 2D) = "white" {}
        [Normal] _BumpMap ("Relieve", 2D) = "bump" {}
        _GlowTex ("Luz propia", 2D) = "black" {}
        _Glow ("Fuerza de la luz propia", Range(0, 4)) = 1
        _RimColor ("Color del borde", Color) = (0.75,0.7,1,1)
        _Rim ("Fuerza del borde", Range(0, 2)) = 0.6
        _Flash ("Destello", Color) = (1,1,1,0)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off

        CGPROGRAM
        #pragma surface surf Wrap addshadow
        #pragma target 3.0

        sampler2D _MainTex, _BumpMap, _GlowTex;
        fixed4 _Color, _RimColor, _Flash;
        half _Glow, _Rim;

        struct Input
        {
            float2 uv_MainTex;
            float3 viewDir;
            float facing : VFACE;
        };

        half4 LightingWrap (SurfaceOutput s, half3 lightDir, half atten)
        {
            half d = saturate(dot(s.Normal, lightDir) * 0.7 + 0.3);
            return half4(s.Albedo * _LightColor0.rgb * d * atten, 1);
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            half3 n = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
            o.Normal = IN.facing < 0 ? -n : n;
            half rim = pow(1 - saturate(dot(normalize(IN.viewDir), o.Normal)), 3) * _Rim;
            o.Albedo = lerp(c.rgb, _Flash.rgb, _Flash.a * 0.5);
            o.Emission = tex2D(_GlowTex, IN.uv_MainTex).rgb * _Glow + _RimColor.rgb * rim * 0.5 + _Flash.rgb * _Flash.a;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
