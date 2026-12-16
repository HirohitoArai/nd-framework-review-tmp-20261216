using GeometricAlgebra3D;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(Transform3D))]
public class BooleanResultMesh3D : MonoBehaviour
{
    private MeshFilter _meshFilter;
    private Transform3D _transform3D;
    [SerializeField] private Vector3[] _baseVertices;

    public void Initialize(Mesh mesh, MeshFilter meshFilter)
    {
        _meshFilter = meshFilter;
        _transform3D = GetComponent<Transform3D>();
        _baseVertices = mesh.vertices;
        _meshFilter.sharedMesh = mesh;
        ApplyTransform();
    }

    private void OnEnable()
    {
        _meshFilter = GetComponent<MeshFilter>();
        _transform3D = GetComponent<Transform3D>();
        if ((_baseVertices == null || _baseVertices.Length == 0) &&
            _meshFilter.sharedMesh != null)
        {
            _baseVertices = _meshFilter.sharedMesh.vertices;
        }
        ApplyTransform();
    }

    private void Update()
    {
        ApplyTransform();
    }

    private void ApplyTransform()
    {
        if (_meshFilter == null || _transform3D == null ||
            _meshFilter.sharedMesh == null || _baseVertices == null)
        {
            return;
        }

        var vertices = new Vector3[_baseVertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 vertex = Vector3.Scale(_baseVertices[i], _transform3D.Scale);
            GA3D.RotateVector(vertex, _transform3D.GeometricRotation, out Vector3 rotated);
            vertices[i] = rotated + _transform3D.Position;
        }

        _meshFilter.sharedMesh.vertices = vertices;
        _meshFilter.sharedMesh.RecalculateBounds();
    }
}
