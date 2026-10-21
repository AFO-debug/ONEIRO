// Distorsión de sueño para cada disparo: una onda que se expande desde el jugador,
// separación de colores (RGB), temblor ondulado y un destello frío.
// Está en Resources para que se incluya en las builds (se carga con Shader.Find).
Shader "Hidden/Oneiro/DreamDistortion"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Center;     // Origen de la onda, en coordenadas de pantalla (0..1)
            float _Intensity;   // 0 = sin efecto, 1 = máximo
            float _Radius;      // Radio actual de la onda
            float _Aspect;      // Ancho / alto de la pantalla
            float _EffectTime;

            fixed4 frag (v2f_img i) : SV_Target
            {
                float2 uv = i.uv;

                // Distancia al centro corrigiendo el aspecto para que la onda sea circular
                float2 delta = uv - _Center.xy;
                delta.x *= _Aspect;
                float dist = length(delta);
                float2 dir = dist > 0.0001 ? delta / dist : float2(0, 0);
                dir.x /= _Aspect;

                // Anillo que se expande, más ondas finas que vibran
                float ringOffset = (dist - _Radius) / 0.07;
                float ring = exp(-ringOffset * ringOffset); // Sin pow: con base negativa da NaN
                float ripple = sin(dist * 60.0 - _EffectTime * 25.0) * 0.003;
                float2 offset = dir * (ring * 0.05 + ripple) * _Intensity;

                // Temblor horizontal, como una imagen de VHS
                offset.x += sin(uv.y * 45.0 + _EffectTime * 35.0) * 0.004 * _Intensity;

                float2 distorted = uv + offset;

                // Separación de colores, más fuerte en el anillo
                float split = 0.012 * _Intensity * (0.4 + ring);
                fixed r = tex2D(_MainTex, distorted + dir * split).r;
                fixed g = tex2D(_MainTex, distorted).g;
                fixed b = tex2D(_MainTex, distorted - dir * split).b;
                fixed3 color = fixed3(r, g, b);

                // Se enfría y desatura un poco, y el anillo brilla
                float luminance = dot(color, float3(0.299, 0.587, 0.114));
                color = lerp(color, luminance * float3(0.75, 0.85, 1.0), 0.35 * _Intensity);
                color += ring * _Intensity * float3(0.12, 0.16, 0.25);

                return fixed4(color, 1.0);
            }
            ENDCG
        }
    }
}
