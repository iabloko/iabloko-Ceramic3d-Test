using System;
using System.IO;
using UnityEngine;

namespace Core.Scripts.Game.MatrixSearch.Core.Scripts.Game.MatrixSearch
{
    public static class MatrixJsonLoader
    {
        [Serializable]
        private struct SerializableMatrix
        {
            public float m00, m10, m20, m30;
            public float m01, m11, m21, m31;
            public float m02, m12, m22, m32;
            public float m03, m13, m23, m33;
        }

        [Serializable]
        private sealed class MatricesWrapper
        {
            public SerializableMatrix[] matrices;
        }

        public static Matrix4x4[] LoadMatrices(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogError("[MatrixJsonLoader] Path is null or empty.");
                return Array.Empty<Matrix4x4>();
            }

            if (!File.Exists(path))
            {
                Debug.LogError($"[MatrixJsonLoader] File not found: {path}");
                return Array.Empty<Matrix4x4>();
            }

            string raw;
            try
            {
                raw = File.ReadAllText(path);
            }
            catch (Exception e)
            {
                Debug.LogError($"[MatrixJsonLoader] Failed to read file '{path}': {e.Message}");
                return Array.Empty<Matrix4x4>();
            }

            string trimmed = raw.TrimStart();
            string wrapped = trimmed.StartsWith("[")
                ? "{\"matrices\":" + raw + "}"
                : raw;

            MatricesWrapper parsed;
            try
            {
                parsed = JsonUtility.FromJson<MatricesWrapper>(wrapped);
            }
            catch (Exception e)
            {
                Debug.LogError($"[MatrixJsonLoader] Failed to parse JSON in '{path}': {e.Message}");
                return Array.Empty<Matrix4x4>();
            }

            if (parsed == null || parsed.matrices == null)
            {
                Debug.LogError($"[MatrixJsonLoader] Parsed JSON contained no matrices: {path}");
                return Array.Empty<Matrix4x4>();
            }

            var result = new Matrix4x4[parsed.matrices.Length];
            for (int i = 0; i < parsed.matrices.Length; i++)
                result[i] = ToMatrix(parsed.matrices[i]);
            return result;
        }

        private static Matrix4x4 ToMatrix(SerializableMatrix s)
        {
            return new Matrix4x4(
                new Vector4(s.m00, s.m10, s.m20, s.m30),
                new Vector4(s.m01, s.m11, s.m21, s.m31),
                new Vector4(s.m02, s.m12, s.m22, s.m32),
                new Vector4(s.m03, s.m13, s.m23, s.m33));
        }
    }
}
