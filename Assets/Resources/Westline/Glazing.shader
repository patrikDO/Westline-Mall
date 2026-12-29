Shader "Westline/Glazing"
{
    Properties { _Color ("Tint", Color) = (0.66,0.86,0.82,0.19) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct v2f
            {
                float4 clip : SV_POSITION;
                float3 view : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };
            fixed4 _Color;
            v2f vert(appdata_base v)
            {
                v2f o;
                o.clip=UnityObjectToClipPos(v.vertex);
                o.view=WorldSpaceViewDir(v.vertex);
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.uv=v.texcoord;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                half3 view=normalize(i.view);
                half grazing=1.0h-saturate(dot(normalize(i.normal),view));
                half stripe=frac(i.uv.x*.8h-i.uv.y*.35h+view.y*.10h);
                half sheen=smoothstep(.42h,.45h,stripe)*(1-smoothstep(.55h,.58h,stripe));
                sheen+=.7h*smoothstep(.59h,.60h,stripe)*(1-smoothstep(.615h,.62h,stripe));
                return fixed4(lerp(_Color.rgb,1.0h,sheen*.38h),
                    _Color.a*(.56h+grazing*grazing*1.7h+sheen*.38h));
            }
            ENDCG
        }
    }
}
