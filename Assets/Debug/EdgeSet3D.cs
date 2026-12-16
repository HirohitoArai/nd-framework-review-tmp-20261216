using System;
using UnityEngine;

namespace Geometry3D
{
    [Serializable]
    public struct EdgeRecord3D
    {
        public Vector3 A;
        public Vector3 B;
        public string Label;

        public EdgeRecord3D(Vector3 a, Vector3 b, string label = "")
        {
            A = a;
            B = b;
            Label = label;
        }
    }

    [CreateAssetMenu(menuName = "Geometry3D/Debug Edge Set 3D", fileName = "DebugEdgeSet3D")]
    public class EdgeSet3D : ScriptableObject
    {
        public EdgeRecord3D[] Edges;
    }
}
