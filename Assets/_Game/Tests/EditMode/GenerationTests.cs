using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class GenerationTests
{
    [Test]
    public void RegenerationPreservesSceneIdentity()
    {
        TaxiProject.Generate();
        string guid = AssetDatabase.AssetPathToGUID(EditorBuildSettings.scenes[0].path);
        TaxiProject.Generate();
        Assert.That(guid, Is.Not.Empty);
        Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(EditorBuildSettings.scenes[0].path));
        Assert.IsTrue(Camera.main.orthographic);
    }
}
