using System.Collections.Generic;
using UnityEngine;

public static class ConvexClip2D
{
    const float EPS = 1e-6f;

    public static List<Vector2> Intersection(List<Vector2> subject, List<Vector2> clip)
    {
        List<Vector2> output = new List<Vector2>(subject);

        bool ccw = SignedArea(clip) > 0;

        for (int i = 0; i < clip.Count; i++)
        {
            Vector2 A = clip[i];
            Vector2 B = clip[(i + 1) % clip.Count];

            List<Vector2> input = output;
            output = new List<Vector2>();

            if (input.Count == 0)
                break;

            Vector2 S = input[input.Count - 1];

            foreach (Vector2 E in input)
            {
                bool Ein = Inside(E, A, B, ccw);
                bool Sin = Inside(S, A, B, ccw);

                if (Ein)
                {
                    if (!Sin)
                        output.Add(LineIntersection(S, E, A, B));

                    output.Add(E);
                }
                else if (Sin)
                {
                    output.Add(LineIntersection(S, E, A, B));
                }

                S = E;
            }
        }

        return output;
    }

    static bool Inside(Vector2 p, Vector2 a, Vector2 b, bool ccw)
    {
        float cross =
            (b.x - a.x) * (p.y - a.y) -
            (b.y - a.y) * (p.x - a.x);

        return ccw ? cross >= -EPS : cross <= EPS;
    }

    static Vector2 LineIntersection(
        Vector2 p1,
        Vector2 p2,
        Vector2 a,
        Vector2 b)
    {
        Vector2 r = p2 - p1;
        Vector2 s = b - a;

        float t = Cross(a - p1, s) / Cross(r, s);

        return p1 + t * r;
    }

    static float Cross(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }

    static float SignedArea(List<Vector2> poly)
    {
        float area = 0;

        for (int i = 0; i < poly.Count; i++)
        {
            Vector2 a = poly[i];
            Vector2 b = poly[(i + 1) % poly.Count];

            area += a.x * b.y - b.x * a.y;
        }

        return area * 0.5f;
    }
}