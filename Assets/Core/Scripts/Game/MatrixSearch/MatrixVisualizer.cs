using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Core.Scripts.Game.MatrixSearch.Core.Scripts.Game.MatrixSearch
{
    [ExecuteAlways]
    public sealed class MatrixVisualizer : MonoBehaviour
    {
        private const int INSTANCE_BATCH_SIZE = 1023;
        private const float WORLD_BOUNDS_EXTENT = 1e5f;

        [SerializeField] private Mesh _cubeMesh;
        [SerializeField] private Material _spaceMaterial;
        [SerializeField] private Material _modelMaterial;
        [SerializeField, Min(0)] private int _offsetIndex;
        [SerializeField, Min(0.0001f)] private float _cubeScale = 0.1f;
        [SerializeField] private MatrixMultiplyMode _multiplyMode = MatrixMultiplyMode.OffsetMultiplyModel;

        private Matrix4x4[] _spaceRender;
        private Matrix4x4[] _modelSource;
        private Matrix4x4[] _modelRender;
        private List<Matrix4x4> _offsets;
        private readonly Matrix4x4[] _batchBuffer = new Matrix4x4[INSTANCE_BATCH_SIZE];
        private static readonly Bounds StaticBounds = new(Vector3.zero, Vector3.one * (WORLD_BOUNDS_EXTENT * 2f));

        [ShowInInspector, ReadOnly] public int CurrentOffsetIndex => _offsetIndex;

        public void Visualize(
            Matrix4x4[] modelMatrices,
            Matrix4x4[] spaceMatrices,
            IReadOnlyList<Matrix4x4> offsets)
        {
            _modelSource = modelMatrices;
            _offsets = offsets != null ? SanitizeList(offsets) : new List<Matrix4x4>();
            _spaceRender = BuildRenderMatrices(spaceMatrices);

            ClampOffsetIndex();
            RebuildModelRender();
        }

        [Button("Next Offset")]
        public void NextOffset()
        {
            if (_offsets == null || _offsets.Count == 0) return;
            _offsetIndex = (_offsetIndex + 1) % _offsets.Count;
            RebuildModelRender();
        }

        [Button("Previous Offset")]
        public void PreviousOffset()
        {
            if (_offsets == null || _offsets.Count == 0) return;
            _offsetIndex = (_offsetIndex - 1 + _offsets.Count) % _offsets.Count;
            RebuildModelRender();
        }

        private void OnDestroy() => Clear();

        private void Clear()
        {
            _spaceRender = null;
            _modelRender = null;
            _modelSource = null;
            _offsets = null;
        }

        private void OnValidate()
        {
            ClampOffsetIndex();
            RebuildModelRender();
        }

        private void Update()
        {
            if (_cubeMesh == null) return;
            DrawBatch(_spaceMaterial, _spaceRender);
            DrawBatch(_modelMaterial, _modelRender);
        }

        private void DrawBatch(Material material, Matrix4x4[] matrices)
        {
            if (material == null || matrices == null || matrices.Length == 0) return;

            var renderParams = new RenderParams(material)
            {
                worldBounds = StaticBounds,
                layer = gameObject.layer,
                receiveShadows = true,
                shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On
            };

            int total = matrices.Length;
            for (int offset = 0; offset < total; offset += INSTANCE_BATCH_SIZE)
            {
                int count = Mathf.Min(INSTANCE_BATCH_SIZE, total - offset);
                System.Array.Copy(matrices, offset, _batchBuffer, 0, count);
                Graphics.RenderMeshInstanced(renderParams, _cubeMesh, 0, _batchBuffer, count);
            }
        }

        private static bool IsSaneForRender(Matrix4x4 m)
        {
            return float.IsFinite(m.m00) && float.IsFinite(m.m01) && float.IsFinite(m.m02) && float.IsFinite(m.m03)
                   && float.IsFinite(m.m10) && float.IsFinite(m.m11) && float.IsFinite(m.m12) && float.IsFinite(m.m13)
                   && float.IsFinite(m.m20) && float.IsFinite(m.m21) && float.IsFinite(m.m22) && float.IsFinite(m.m23)
                   && float.IsFinite(m.m30) && float.IsFinite(m.m31) && float.IsFinite(m.m32) && float.IsFinite(m.m33);
        }

        private void ClampOffsetIndex()
        {
            if (_offsets == null || _offsets.Count == 0)
            {
                _offsetIndex = 0;
                return;
            }

            if (_offsetIndex >= _offsets.Count) _offsetIndex = _offsets.Count - 1;
        }

        private void RebuildModelRender()
        {
            if (_modelSource == null || _modelSource.Length == 0 || _offsets == null || _offsets.Count == 0)
            {
                _modelRender = null;
                return;
            }

            Matrix4x4 offset = _offsets[_offsetIndex];
            var temp = new List<Matrix4x4>(_modelSource.Length);
            int filtered = 0;

            for (int i = 0; i < _modelSource.Length; i++)
            {
                Matrix4x4 transformed = _multiplyMode == MatrixMultiplyMode.OffsetMultiplyModel
                    ? offset * _modelSource[i]
                    : _modelSource[i] * offset;
                Matrix4x4 render = ToRenderMatrix(transformed);
                if (IsSaneForRender(render)) temp.Add(render);
                else filtered++;
            }

            if (filtered > 0)
                Debug.LogWarning($"[MatrixVisualizer] Filtered {filtered} non-finite model matrices.");

            _modelRender = temp.ToArray();
        }

        private Matrix4x4[] BuildRenderMatrices(Matrix4x4[] source)
        {
            if (source == null) return null;
            var temp = new List<Matrix4x4>(source.Length);
            int filtered = 0;
            int firstBadIndex = -1;
            Matrix4x4 firstBadSource = Matrix4x4.identity;
            Matrix4x4 firstBadRender = Matrix4x4.identity;
            for (int i = 0; i < source.Length; i++)
            {
                Matrix4x4 render = ToRenderMatrix(source[i]);
                if (IsSaneForRender(render)) temp.Add(render);
                else
                {
                    if (firstBadIndex < 0)
                    {
                        firstBadIndex = i;
                        firstBadSource = source[i];
                        firstBadRender = render;
                    }

                    filtered++;
                }
            }

            if (filtered > 0)
            {
                Debug.LogWarning(
                    $"[MatrixVisualizer] Filtered {filtered} non-finite space matrices. " +
                    $"First bad at index {firstBadIndex}.\nsource=\n{firstBadSource}\nrender=\n{firstBadRender}");
            }

            return temp.ToArray();
        }

        private static List<Matrix4x4> SanitizeList(IReadOnlyList<Matrix4x4> input)
        {
            var result = new List<Matrix4x4>(input.Count);
            int filtered = 0;
            for (int i = 0; i < input.Count; i++)
            {
                if (IsSaneForRender(input[i])) result.Add(input[i]);
                else filtered++;
            }

            if (filtered > 0)
                Debug.LogWarning($"[MatrixVisualizer] Filtered {filtered} non-finite offsets.");
            return result;
        }

        private Matrix4x4 ToRenderMatrix(Matrix4x4 source)
        {
            float s = _cubeScale > 0f ? _cubeScale : 0.0001f;
            Matrix4x4 cubeScale = Matrix4x4.Scale(new Vector3(s, s, s));
            return source * cubeScale;
        }
    }
}