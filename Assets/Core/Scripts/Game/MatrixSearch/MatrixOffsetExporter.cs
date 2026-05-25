using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Core.Scripts.Game.MatrixSearch.Core.Scripts.Game.MatrixSearch
{
    public static class MatrixOffsetExporter
    {
        public static void Export(string path, IReadOnlyList<Matrix4x4> offsets)
        {
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogError("[MatrixOffsetExporter] Path is null or empty.");
                return;
            }

            if (offsets == null)
            {
                Debug.LogError("[MatrixOffsetExporter] offsets is null.");
                return;
            }

            string json = SerializeOffsets(offsets);

            try
            {
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                File.WriteAllText(path, json);
                Debug.Log($"[MatrixOffsetExporter] Exported {offsets.Count} offset(s) to: {path}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[MatrixOffsetExporter] Failed to write '{path}': {e.Message}");
            }
        }

        private static string SerializeOffsets(IReadOnlyList<Matrix4x4> offsets)
        {
            var sb = new StringBuilder(offsets.Count * 320);
            sb.Append('[');
            for (int i = 0; i < offsets.Count; i++)
            {
                if (i > 0) sb.Append(',');
                AppendMatrix(sb, offsets[i]);
            }

            sb.Append(']');
            return sb.ToString();
        }

        private static void AppendMatrix(StringBuilder sb, Matrix4x4 m)
        {
            sb.Append('{');
            AppendField(sb, "m00", m.m00);
            sb.Append(',');
            AppendField(sb, "m10", m.m10);
            sb.Append(',');
            AppendField(sb, "m20", m.m20);
            sb.Append(',');
            AppendField(sb, "m30", m.m30);
            sb.Append(',');
            AppendField(sb, "m01", m.m01);
            sb.Append(',');
            AppendField(sb, "m11", m.m11);
            sb.Append(',');
            AppendField(sb, "m21", m.m21);
            sb.Append(',');
            AppendField(sb, "m31", m.m31);
            sb.Append(',');
            AppendField(sb, "m02", m.m02);
            sb.Append(',');
            AppendField(sb, "m12", m.m12);
            sb.Append(',');
            AppendField(sb, "m22", m.m22);
            sb.Append(',');
            AppendField(sb, "m32", m.m32);
            sb.Append(',');
            AppendField(sb, "m03", m.m03);
            sb.Append(',');
            AppendField(sb, "m13", m.m13);
            sb.Append(',');
            AppendField(sb, "m23", m.m23);
            sb.Append(',');
            AppendField(sb, "m33", m.m33);
            sb.Append('}');
        }

        private static void AppendField(StringBuilder sb, string name, float value)
        {
            sb.Append('"').Append(name).Append("\":")
                .Append(value.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}