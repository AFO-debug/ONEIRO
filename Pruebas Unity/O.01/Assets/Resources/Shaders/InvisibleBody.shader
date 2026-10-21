// El protagonista casi invisible: no tiene color propio, solo dobla lo que hay
// detrás de él (como el aire caliente) y deja ver un contorno tenue en los bordes.
//   _Visibility: cuánto se nota (sube al moverse, al enfocar y con cada latido)
//   _Reveal: 0 = invisible, 1 = cuerpo negro visible (cuando consigue el corazón)
// Lo usa InvisibleProtagonist. Está en Resources para que se incluya en las builds.
Shader "Oneiro/InvisibleBody"
{
    Properties
    {
        _Visibility ("Visibilidad", Range(0, 1)) = 0.2
        _Reveal ("Cuerpo visible", Range(0, 1)) = 0
        _Distortion ("Distorsión", Float) = 0.05
        _RimColor ("Contorno", Color) = (0.92, 0.9, 0.97, 1)
        _BodyColor ("Cuerpo", Color) = (0.03, 0.03, 0.04, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        // Copia de lo que ya se dibujó detrás, para poder doblarlo
        GrabPass { "_OneiroGrab" }

        Pass
        {
            ZWrite Off
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            sampler2D _OneiroGrab;
            float _Visibility;
            float _Reveal;
            float _Distortion;
            fixed4 _RimColor;
            fixed4 _BodyColor;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 grab : TEXCOORD0;
                float3 normalW : TEXCOORD1;
                float3 viewW : TEXCOORD2;
                float height : TEXCOORD3;
                UNITY_FOG_COORDS(4)
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.grab = ComputeGrabScreenPos(o.pos);
                o.normalW = UnityObjectToWorldNormal(v.normal);
                o.viewW = WorldSpaceViewDir(v.vertex);
                o.height = v.vertex.y;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.normalW);
                float3 view = normalize(i.viewW);
                float fresnel = 1.0 - saturate(dot(n, view)); // 1 en los bordes de la figura

                // El aire tiembla: la distorsión ondula de arriba abajo
                float3 nView = mul((float3x3)UNITY_MATRIX_V, n);
                float shimmer = 0.6 + 0.4 * sin(_Time.y * 3.0 + i.height * 12.0);
                float2 offset = nView.xy * _Distortion * _Visibility * shimmer * (0.4 + fresnel);

                float4 grab = i.grab;
                grab.xy += offset * grab.w;
                fixed3 background = tex2Dproj(_OneiroGrab, UNITY_PROJ_COORD(grab)).rgb;

                // Contorno tenue en los bordes
                float rim = pow(fresnel, 3.0) * _Visibility;
                fixed3 ghost = lerp(background, _RimColor.rgb, saturate(rim * 0.9));

                // El cuerpo ya visible: negro, con un borde claro
                fixed4 body = fixed4(lerp(_BodyColor.rgb, _RimColor.rgb, pow(fresnel, 4.0) * 0.4), 1);
                UNITY_APPLY_FOG(i.fogCoord, body);

                return fixed4(lerp(ghost, body.rgb, _Reveal), 1);
            }
            ENDCG
        }
    }
}
