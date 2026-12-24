using System.Collections.Generic;
using UnityEngine;

namespace Skybound.Editor
{
    // 在原始雲朵上疊加獨立符號，避免修改共用的銀白色貼圖。
    static class CloudArt
    {
        public static Texture2D Draw(string kind)
        {
            var strokes = new List<(Vector2 a, Vector2 b)>();
            void Line(float x, float y, float u, float v) => strokes.Add((new Vector2(x,y), new Vector2(u,v)));
            switch (kind)
            {
                case "Vanishing":
                    Line(-14,17,14,17); Line(-14,-17,14,-17);
                    Line(-12,16,12,-16); Line(-12,-16,12,16);
                    Line(-5,-12,5,-12);
                    break;
                case "Moving":
                    Line(-47,0,47,0);
                    foreach (int d in new[]{-1,1})
                    {
                        Line(47*d,0,34*d,11); Line(47*d,0,34*d,-11);
                        Line(-20*d,9*d,6*d,9*d);
                    }
                    break;
                case "Bounce":
                    foreach (int y in new[]{-14,2})
                    {
                        Line(-18,y,0,y+12); Line(0,y+12,18,y);
                    }
                    break;
                case "Ice":
                    for (int i = 0; i < 6; i++)
                    {
                        var ray = new Vector2(Mathf.Sin(i*Mathf.PI/3), Mathf.Cos(i*Mathf.PI/3));
                        strokes.Add((Vector2.zero, ray*21));
                        foreach (int d in new[]{-1,1})
                            strokes.Add((ray*10, ray*15 + Vector2.Perpendicular(ray)*6*d));
                    }
                    break;
                case "Thunder":
                    Line(8,19,-10,-2); Line(-10,-2,9,2); Line(9,2,-7,-19);
                    break;
            }

            var texture = new Texture2D(256,128,TextureFormat.RGBA32,false);
            for (int y=0; y<128; y++)
            for (int x=0; x<256; x++)
            {
                var p = new Vector2(x-127.5f,y-63.5f)*.5f;
                float dist = 100;
                foreach (var line in strokes)
                {
                    var v = line.b-line.a;
                    var q = p-line.a;
                    dist = Mathf.Min(dist,(q-v*Mathf.Clamp01(Vector2.Dot(q,v)/v.sqrMagnitude)).magnitude);
                }
                Color color = kind == "Thunder" ? new Color(1,.88f,.51f) : new Color(.96f,1,1);
                if (kind == "Star")
                {
                    float radius = Mathf.Sqrt(Mathf.Abs(p.x)*1.5f)+Mathf.Sqrt(Mathf.Abs(p.y));
                    color.a = Mathf.Clamp01(5.2f-radius);
                }
                else
                {
                    color = Color.Lerp(color,new Color(.11f,.19f,.42f),Mathf.SmoothStep(0,1,dist-1.4f));
                    color.a = Mathf.Clamp01(3.65f-dist)*.95f;
                }
                texture.SetPixel(x,y,color);
            }
            texture.Apply();
            return texture;
        }
    }
}
