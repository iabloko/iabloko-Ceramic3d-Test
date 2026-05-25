using System.Collections.Generic;
using System.Text.RegularExpressions;
using Core.Scripts.Game.MatrixSearch.Core.Scripts.Game.MatrixSearch;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Core.Scripts.Game.MatrixSearch.Tests.Core.Scripts.Game.MatrixSearch.Tests
{
    [TestFixture]
    public sealed class MatrixOffsetSolverTests
    {
        private const float Epsilon = 0.0001f;

        private static Matrix4x4 Translate(float x, float y = 0f, float z = 0f)
        {
            return Matrix4x4.Translate(new Vector3(x, y, z));
        }

        private static bool ContainsOffset(IReadOnlyList<Matrix4x4> offsets, Matrix4x4 expected)
        {
            var expectedKey = new MatrixKey(expected, Epsilon);
            for (int i = 0; i < offsets.Count; i++)
                if (new MatrixKey(offsets[i], Epsilon).Equals(expectedKey))
                    return true;
            return false;
        }

        [Test]
        public void SingleOffset_FindsExactlyOne()
        {
            var model = new[] { Translate(0), Translate(1), Translate(2) };
            var space = new[] { Translate(10), Translate(11), Translate(12), Translate(50) };

            var solver = new MatrixOffsetSolver(Epsilon);
            var offsets = solver.FindOffsets(model, space);

            Assert.AreEqual(1, offsets.Count);
            Assert.IsTrue(ContainsOffset(offsets, Translate(10)));
        }

        [Test]
        public void MissingMatrix_ReturnsNoOffsets()
        {
            var model = new[] { Translate(0), Translate(1), Translate(2) };
            var space = new[] { Translate(10), Translate(11), Translate(50) };

            var solver = new MatrixOffsetSolver(Epsilon);
            var offsets = solver.FindOffsets(model, space);

            Assert.AreEqual(0, offsets.Count);
        }

        [Test]
        public void MultipleOffsets_FindsAll()
        {
            var model = new[] { Translate(0), Translate(1) };
            var space = new[] { Translate(10), Translate(11), Translate(20), Translate(21) };

            var solver = new MatrixOffsetSolver(Epsilon);
            var offsets = solver.FindOffsets(model, space);

            Assert.AreEqual(2, offsets.Count);
            Assert.IsTrue(ContainsOffset(offsets, Translate(10)));
            Assert.IsTrue(ContainsOffset(offsets, Translate(20)));
        }

        [Test]
        public void RotationMismatch_RejectsOffset()
        {
            var model = new[] { Matrix4x4.identity, Translate(1) };

            var rotated11 = Matrix4x4.TRS(
                new Vector3(11, 0, 0),
                Quaternion.Euler(0, 90, 0),
                Vector3.one);

            var space = new[] { Translate(10), rotated11 };

            var solver = new MatrixOffsetSolver(Epsilon);
            var offsets = solver.FindOffsets(model, space);

            Assert.AreEqual(0, offsets.Count,
                "Offset must not be accepted when full matrix (including rotation) does not match.");
        }

        [Test]
        public void RotationAndTranslation_MatchesFullPose()
        {
            var rotation = Quaternion.Euler(0, 45, 0);
            var modelAtOrigin = Matrix4x4.TRS(Vector3.zero, rotation, Vector3.one);
            var modelAtOne = Matrix4x4.TRS(new Vector3(1, 0, 0), rotation, Vector3.one);
            var model = new[] { modelAtOrigin, modelAtOne };

            var offset = Matrix4x4.Translate(new Vector3(5, 0, 0));
            var space = new[]
            {
                offset * modelAtOrigin,
                offset * modelAtOne,
                Matrix4x4.TRS(new Vector3(100, 0, 0), Quaternion.identity, Vector3.one)
            };

            var solver = new MatrixOffsetSolver(Epsilon);
            var offsets = solver.FindOffsets(model, space);

            Assert.AreEqual(1, offsets.Count);
            Assert.IsTrue(ContainsOffset(offsets, offset));
        }

        [Test]
        public void EmptyModel_ReturnsEmpty()
        {
            var solver = new MatrixOffsetSolver(Epsilon);
            var offsets = solver.FindOffsets(new Matrix4x4[0], new[] { Matrix4x4.identity });
            Assert.AreEqual(0, offsets.Count);
        }

        [Test]
        public void NullInput_ReturnsEmpty()
        {
            var solver = new MatrixOffsetSolver(Epsilon);

            LogAssert.Expect(LogType.Error, new Regex(@"modelMatrices is null"));
            Assert.AreEqual(0, solver.FindOffsets(null, new[] { Matrix4x4.identity }).Count);

            LogAssert.Expect(LogType.Error, new Regex(@"spaceMatrices is null"));
            Assert.AreEqual(0, solver.FindOffsets(new[] { Matrix4x4.identity }, null).Count);
        }

        [Test]
        public void MatrixKey_QuantizationWithinEpsilon_IsEqual()
        {
            var a = Matrix4x4.Translate(new Vector3(1.0f, 0f, 0f));
            var b = Matrix4x4.Translate(new Vector3(1.00001f, 0f, 0f));

            Assert.AreEqual(new MatrixKey(a, Epsilon), new MatrixKey(b, Epsilon));
        }

        [Test]
        public void MatrixKey_QuantizationOutsideEpsilon_IsNotEqual()
        {
            var a = Matrix4x4.Translate(new Vector3(1.0f, 0f, 0f));
            var b = Matrix4x4.Translate(new Vector3(1.5f, 0f, 0f));

            Assert.AreNotEqual(new MatrixKey(a, Epsilon), new MatrixKey(b, Epsilon));
        }
    }
}