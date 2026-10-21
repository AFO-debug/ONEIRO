// La superficie de un marco-portal: muestra lo que ve la cámara del otro lado,
// tomado según la posición en pantalla, así se ve como una ventana a otro lugar.
// Lo usa PortalView. Está en Resources para que se incluya en las builds.
Shader "Oneiro/PortalSurface"
{
    Properties
    {
        _PortalTex ("Vista del otro lado", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Back // Solo de frente: desde atrás el marco está vacío

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _PortalTex;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 screen : TEXCOORD0;
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return tex2D(_PortalTex, i.screen.xy / i.screen.w);
            }
            ENDCG
        }
    }
}
