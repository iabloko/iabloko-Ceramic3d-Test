using System.Collections.Generic;
using System.Diagnostics;
using Sirenix.OdinInspector;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Core.Scripts.Game.MatrixSearch.Core.Scripts.Game.MatrixSearch
{
    public sealed class MatrixSearchRunner : MonoBehaviour
    {
        [SerializeField, FilePath(AbsolutePath = true)]
        private string _modelJsonPath = "Assets/Core/Data/model.json";
        [SerializeField, FilePath(AbsolutePath = true)]
        private string _spaceJsonPath = "Assets/Core/Data/space.json";
        [SerializeField, FilePath(AbsolutePath = true)]
        private string _outputJsonPath = "Assets/Core/Data/offsets.json";
        
        [SerializeField, Min(0.000001f)] private float _epsilon = 0.0001f;
        [SerializeField] private MatrixMultiplyMode _multiplyMode = MatrixMultiplyMode.OffsetMultiplyModel;
        [SerializeField] private MatrixVisualizer _visualizer;

        [ShowInInspector, ReadOnly] private int _loadedModelCount;
        [ShowInInspector, ReadOnly] private int _loadedSpaceCount;
        [ShowInInspector, ReadOnly] private int _foundOffsetCount;

        private Matrix4x4[] _modelMatrices;
        private Matrix4x4[] _spaceMatrices;
        private List<Matrix4x4> _offsets;

        [Button(ButtonSizes.Large), ButtonGroup("Pipeline")]
        public void RunAll()
        {
            Load();
            FindOffsets();
            Export();
            Visualize();
        }

        [Button, ButtonGroup("Steps")]
        public void Load()
        {
            _modelMatrices = MatrixJsonLoader.LoadMatrices(_modelJsonPath);
            _spaceMatrices = MatrixJsonLoader.LoadMatrices(_spaceJsonPath);
            _loadedModelCount = _modelMatrices?.Length ?? 0;
            _loadedSpaceCount = _spaceMatrices?.Length ?? 0;
            Debug.Log(
                $"[MatrixSearchRunner] Loaded {_loadedModelCount} model matrices and {_loadedSpaceCount} space matrices.");
        }

        [Button, ButtonGroup("Steps")]
        public void FindOffsets()
        {
            if (_modelMatrices == null || _spaceMatrices == null)
            {
                Debug.LogError("[MatrixSearchRunner] Call Load() before FindOffsets().");
                return;
            }

            var solver = new MatrixOffsetSolver(_epsilon, _multiplyMode);
            var stopwatch = Stopwatch.StartNew();
            _offsets = solver.FindOffsets(_modelMatrices, _spaceMatrices);
            stopwatch.Stop();

            _foundOffsetCount = _offsets.Count;
            Debug.Log($"[MatrixSearchRunner] Found {_offsets.Count} offset(s) in {stopwatch.ElapsedMilliseconds} ms.");
        }

        [Button, ButtonGroup("Steps")]
        public void Export()
        {
            if (_offsets == null)
            {
                Debug.LogError("[MatrixSearchRunner] Call FindOffsets() before Export().");
                return;
            }

            MatrixOffsetExporter.Export(_outputJsonPath, _offsets);
        }

        [Button, ButtonGroup("Steps")]
        public void Visualize()
        {
            if (_visualizer == null)
            {
                Debug.LogWarning("[MatrixSearchRunner] Visualizer is not assigned.");
                return;
            }

            if (_modelMatrices == null || _spaceMatrices == null || _offsets == null)
            {
                Debug.LogWarning("[MatrixSearchRunner] Nothing to visualize yet.");
                return;
            }

            _visualizer.Visualize(_modelMatrices, _spaceMatrices, _offsets);
        }

        [ContextMenu("Run All")] private void ContextRunAll() => RunAll();

        [ContextMenu("Load")] private void ContextLoad() => Load();

        [ContextMenu("Find Offsets")] private void ContextFindOffsets() => FindOffsets();

        [ContextMenu("Export")] private void ContextExport() => Export();

        [ContextMenu("Visualize")] private void ContextVisualize() => Visualize();
    }
}