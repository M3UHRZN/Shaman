using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class OtukenDomePrefabTests
{
    [Test]
    public void Prefab_GorselVeColliderUnitYaricaplariEsittir()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/meuthings/Prefabs/Building/OtukenDome.prefab");
        Assert.IsNotNull(prefab);

        Transform visual = prefab.transform.Find("Visual");
        Transform colliderTransform = prefab.transform.Find("DomeCollider");
        Assert.IsNotNull(visual);
        Assert.IsNotNull(colliderTransform);

        MeshFilter meshFilter = visual.GetComponent<MeshFilter>();
        SphereCollider sphere = colliderTransform.GetComponent<SphereCollider>();
        Assert.IsNotNull(meshFilter);
        Assert.IsNotNull(sphere);

        float visualRadius = meshFilter.sharedMesh.bounds.extents.x * visual.localScale.x;
        float colliderRadius = sphere.radius * colliderTransform.localScale.x;
        Assert.AreEqual(colliderRadius, visualRadius, 1e-4f);
        Assert.AreEqual(1f, colliderRadius, 1e-4f);
        Assert.IsTrue(sphere.isTrigger);
        Assert.AreEqual("Wall", colliderTransform.gameObject.tag);
    }
}
