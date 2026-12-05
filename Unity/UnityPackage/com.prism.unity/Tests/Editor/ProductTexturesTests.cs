using NUnit.Framework;

namespace Prism.Unity.Editor.Tests
{
    public class ProductTexturesTests
    {
        [TestCase("compass1_AlbedoTransparency.png", "base")]
        [TestCase("compass1_MetallicSmoothness.PNG", "metallic")]
        [TestCase("compass1_Normal.png", "normal")]
        [TestCase("Lotus_BaseColor.tga", "base")]
        [TestCase("Lotus_AO.png", "occlusion")]
        [TestCase("Lotus_Emission.exr", "emission")]
        [TestCase("notes.png", null)]
        public void RoleFromSuffix(string file, string role) => Assert.AreEqual(role, ProductTextures.RoleOf(file));

        [Test]
        public void SetNameDropsRoleSuffix()
        {
            Assert.AreEqual("compass1", ProductTextures.SetNameOf("compass1_AlbedoTransparency.png"));
            Assert.AreEqual("compass1", ProductTextures.SetNameOf("compass1_NormalGL.png"));
        }

        [Test]
        public void MaterialStemDropsMatSuffix()
        {
            Assert.AreEqual("compass1", ProductTextures.MaterialStem("compass1_mat"));
            Assert.AreEqual("Lotus", ProductTextures.MaterialStem("Lotus"));
        }

        [Test]
        public void OnlyImageFilesAreTextures()
        {
            Assert.IsTrue(ProductTextures.IsTexture(@"X:\v0001\a_Normal.png"));
            Assert.IsFalse(ProductTextures.IsTexture(@"X:\v0001\versioninfo.json"));
            Assert.IsFalse(ProductTextures.IsTexture(@"X:\v0001\a.fbx"));
        }
    }
}
