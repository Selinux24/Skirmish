using Engine.Animation;
using Engine.Content.FmtCollada;
using Engine.Content.FmtCollada.Fmt;
using Engine.Content.FmtCollada.Types;
using Engine.Content.Persistence;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using AnimationType = Engine.Content.FmtCollada.Animation;

namespace Engine.Content.FmtColladaTests
{
    [ExcludeFromCodeCoverage]
    [TestClass]
    public class LoaderAnimationsTests
    {
        [TestMethod]
        public void ProcessAnimation_NoChannels_ReturnsEmpty()
        {
            var animation = new AnimationType { Id = "walk" };

            var result = LoaderAnimations.ProcessAnimation(animation);

            Assert.IsEmpty(result);
        }

        [TestMethod]
        public void ProcessAnimation_NoSamplers_ReturnsEmpty()
        {
            var animation = new AnimationType
            {
                Id = "walk",
                Channels = [new Channel { Target = "joint1/rotate" }],
                Samplers = [],
            };

            var result = LoaderAnimations.ProcessAnimation(animation);

            Assert.IsEmpty(result);
        }

        [TestMethod]
        public void ProcessAnimation_LinearInterpolation_BuildsKeyframes()
        {
            var animation = BuildAnimation("LINEAR");

            var result = LoaderAnimations.ProcessAnimation(animation);

            Assert.HasCount(1, result);
            var content = result.First();
            Assert.AreEqual("joint1", content.JointName);
            Assert.AreEqual("rotate", content.TransformType);
            Assert.HasCount(2, content.Keyframes);
            Assert.AreEqual(0f, content.Keyframes[0].Time);
            Assert.AreEqual(1f, content.Keyframes[1].Time);
            Assert.AreEqual(KeyframeInterpolations.Linear, content.Keyframes[0].Interpolation);
            Assert.AreEqual(KeyframeInterpolations.Linear, content.Keyframes[1].Interpolation);
        }

        [TestMethod]
        public void ProcessAnimation_HermiteInterpolation_ThrowsNotImplemented()
        {
            var animation = BuildAnimation("HERMITE");

            Assert.ThrowsExactly<NotImplementedException>(() => LoaderAnimations.ProcessAnimation(animation));
        }

        [TestMethod]
        public void Load_ValidAnimationFile_ReturnsContent()
        {
            var loader = new LoaderAnimations();

            var data = loader.Load("Resources/Collada", new AnimationLibContentDataFile { AnimationFileName = "anim.dae" });

            Assert.HasCount(1, data.GetAnimations());
            var dict = data.GetAnimations().First();
            Assert.IsTrue(dict.ContainsKey("walk"));
            var content = dict["walk"].First();
            Assert.AreEqual("joint1", content.JointName);
            Assert.AreEqual("rotate", content.TransformType);
            Assert.HasCount(2, content.Keyframes);
        }

        [TestMethod]
        public void Load_MissingAnimationFile_Throws()
        {
            var loader = new LoaderAnimations();

            Assert.ThrowsExactly<FileNotFoundException>(() =>
                loader.Load("Resources/Collada", new AnimationLibContentDataFile { AnimationFileName = "missing.dae" }));
        }

        private static AnimationType BuildAnimation(string interpolation)
        {
            return new AnimationType
            {
                Id = "walk",
                Sources =
                [
                    new Source
                    {
                        Id = "time",
                        FloatArray = new NamedFloatArray { Values = [0f, 1f] },
                        TechniqueCommon = new SourceTechniqueCommon { Accessor = new Accessor { Count = 2, Stride = 1 } },
                    },
                    new Source
                    {
                        Id = "out",
                        FloatArray = new NamedFloatArray
                        {
                            Values =
                            [
                                1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 1f,
                                1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 1f,
                            ],
                        },
                        TechniqueCommon = new SourceTechniqueCommon { Accessor = new Accessor { Count = 2, Stride = 16 } },
                    },
                    new Source
                    {
                        Id = "interp",
                        NameArray = new NamedNameArray { Values = [interpolation, interpolation] },
                        TechniqueCommon = new SourceTechniqueCommon { Accessor = new Accessor { Count = 2, Stride = 1 } },
                    },
                ],
                Samplers =
                [
                    new Sampler
                    {
                        Id = "sampler1",
                        Inputs =
                        [
                            new Input { Semantic = EnumSemantics.Input, Source = "#time" },
                            new Input { Semantic = EnumSemantics.Output, Source = "#out" },
                            new Input { Semantic = EnumSemantics.Interpolation, Source = "#interp" },
                        ],
                    },
                ],
                Channels = [new Channel { Target = "joint1/rotate" }],
            };
        }
    }
}