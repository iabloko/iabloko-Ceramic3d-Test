using System;
using System.Collections.Generic;
using UnityEngine;

namespace Core.Scripts.Game.MatrixSearch.Core.Scripts.Game.MatrixSearch
{
    public sealed class MatrixOffsetSolver
    {
        private readonly float _epsilon;
        private readonly MatrixMultiplyMode _mode;

        public MatrixOffsetSolver(float epsilon, MatrixMultiplyMode mode = MatrixMultiplyMode.OffsetMultiplyModel)
        {
            if (epsilon <= 0f)
                throw new ArgumentOutOfRangeException(nameof(epsilon), "epsilon must be positive");

            _epsilon = epsilon;
            _mode = mode;
        }

        public List<Matrix4x4> FindOffsets(Matrix4x4[] modelMatrices, Matrix4x4[] spaceMatrices)
        {
            var result = new List<Matrix4x4>();

            if (modelMatrices == null)
            {
                Debug.LogError("[MatrixOffsetSolver] modelMatrices is null.");
                return result;
            }

            if (spaceMatrices == null)
            {
                Debug.LogError("[MatrixOffsetSolver] spaceMatrices is null.");
                return result;
            }

            if (modelMatrices.Length == 0)
            {
                Debug.LogWarning("[MatrixOffsetSolver] modelMatrices is empty.");
                return result;
            }

            if (spaceMatrices.Length == 0)
            {
                Debug.LogWarning("[MatrixOffsetSolver] spaceMatrices is empty.");
                return result;
            }

            Matrix4x4 baseModel = modelMatrices[0];
            if (Mathf.Abs(baseModel.determinant) < Mathf.Epsilon)
            {
                Debug.LogError("[MatrixOffsetSolver] First model matrix is singular and cannot be inverted.");
                return result;
            }

            Matrix4x4 baseModelInverse = baseModel.inverse;

            var spaceKeys = new HashSet<MatrixKey>();
            for (int i = 0; i < spaceMatrices.Length; i++)
                spaceKeys.Add(new MatrixKey(spaceMatrices[i], _epsilon));

            var seenOffsets = new HashSet<MatrixKey>();

            for (int i = 0; i < spaceMatrices.Length; i++)
            {
                Matrix4x4 candidate = BuildCandidate(spaceMatrices[i], baseModelInverse);
                var candidateKey = new MatrixKey(candidate, _epsilon);

                if (!seenOffsets.Add(candidateKey))
                    continue;

                if (Validate(candidate, modelMatrices, spaceKeys))
                    result.Add(candidate);
            }

            return result;
        }

        private Matrix4x4 BuildCandidate(Matrix4x4 spaceMatrix, Matrix4x4 baseModelInverse)
        {
            switch (_mode)
            {
                case MatrixMultiplyMode.OffsetMultiplyModel:
                    return spaceMatrix * baseModelInverse;
                case MatrixMultiplyMode.ModelMultiplyOffset:
                    return baseModelInverse * spaceMatrix;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private bool Validate(Matrix4x4 candidateOffset, Matrix4x4[] modelMatrices, HashSet<MatrixKey> spaceKeys)
        {
            for (int j = 0; j < modelMatrices.Length; j++)
            {
                Matrix4x4 transformed = _mode == MatrixMultiplyMode.OffsetMultiplyModel
                    ? candidateOffset * modelMatrices[j]
                    : modelMatrices[j] * candidateOffset;

                if (!spaceKeys.Contains(new MatrixKey(transformed, _epsilon)))
                    return false;
            }

            return true;
        }
    }
}