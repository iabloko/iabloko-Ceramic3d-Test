using System;
using UnityEngine;

namespace Core.Scripts.Game.MatrixSearch.Core.Scripts.Game.MatrixSearch
{
    public readonly struct MatrixKey : IEquatable<MatrixKey>
    {
        private readonly int _v00, _v10, _v20, _v30;
        private readonly int _v01, _v11, _v21, _v31;
        private readonly int _v02, _v12, _v22, _v32;
        private readonly int _v03, _v13, _v23, _v33;

        public MatrixKey(Matrix4x4 m, float epsilon)
        {
            if (epsilon <= 0f)
                throw new ArgumentOutOfRangeException(nameof(epsilon), "epsilon must be positive");

            float inv = 1f / epsilon;

            _v00 = Quantize(m.m00, inv);
            _v10 = Quantize(m.m10, inv);
            _v20 = Quantize(m.m20, inv);
            _v30 = Quantize(m.m30, inv);

            _v01 = Quantize(m.m01, inv);
            _v11 = Quantize(m.m11, inv);
            _v21 = Quantize(m.m21, inv);
            _v31 = Quantize(m.m31, inv);

            _v02 = Quantize(m.m02, inv);
            _v12 = Quantize(m.m12, inv);
            _v22 = Quantize(m.m22, inv);
            _v32 = Quantize(m.m32, inv);

            _v03 = Quantize(m.m03, inv);
            _v13 = Quantize(m.m13, inv);
            _v23 = Quantize(m.m23, inv);
            _v33 = Quantize(m.m33, inv);
        }

        private static int Quantize(float value, float inverseEpsilon)
        {
            return Mathf.RoundToInt(value * inverseEpsilon);
        }

        public bool Equals(MatrixKey other)
        {
            return _v00 == other._v00 && _v10 == other._v10 && _v20 == other._v20 && _v30 == other._v30
                   && _v01 == other._v01 && _v11 == other._v11 && _v21 == other._v21 && _v31 == other._v31
                   && _v02 == other._v02 && _v12 == other._v12 && _v22 == other._v22 && _v32 == other._v32
                   && _v03 == other._v03 && _v13 == other._v13 && _v23 == other._v23 && _v33 == other._v33;
        }

        public override bool Equals(object obj)
        {
            return obj is MatrixKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + _v00;
                h = h * 31 + _v10;
                h = h * 31 + _v20;
                h = h * 31 + _v30;
                h = h * 31 + _v01;
                h = h * 31 + _v11;
                h = h * 31 + _v21;
                h = h * 31 + _v31;
                h = h * 31 + _v02;
                h = h * 31 + _v12;
                h = h * 31 + _v22;
                h = h * 31 + _v32;
                h = h * 31 + _v03;
                h = h * 31 + _v13;
                h = h * 31 + _v23;
                h = h * 31 + _v33;
                return h;
            }
        }

        public static bool operator ==(MatrixKey left, MatrixKey right) => left.Equals(right);
        public static bool operator !=(MatrixKey left, MatrixKey right) => !left.Equals(right);
    }
}