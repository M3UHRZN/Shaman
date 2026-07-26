using System.Runtime.InteropServices;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class HardSphereObstacleTests
{
    [StructLayout(LayoutKind.Sequential)]
    private struct EnemyData
    {
        public Vector3 position;
        public Vector3 velocity;
        public Vector3 separationForce;
        public Vector3 avoidanceForce;
        public Vector3 knockbackVelocity;
        public float speed;
        public float currentHP;
        public float maxHP;
        public float attackRange;
        public float attackSpeed;
        public float separationRadius;
        public float separationStrength;
        public float lastAttackTime;
        public uint state;
        public uint targetType;
        public uint enemyTypeIndex;
        public float towerDetectionRange;
        public float speedMultiplier;
        public uint behaviorType;
        public float groundYOffset;
        public float aggroRange;
        public uint isAggroed;
        public Vector3 wanderTarget;
        public float wanderTimer;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ObstacleData
    {
        public Vector3 position;
        public float radius;
        public Vector3 halfExtents;
        public uint shapeType;
    }

    [Test]
    public void HardObstacleConstraint_IctekiDusmaniYuzeyeProjeler()
    {
        Vector3 result = Dispatch(new Vector3(1f, 7f, 0f), 4f);

        Assert.AreEqual(4f, result.x, 1e-4f);
        Assert.AreEqual(7f, result.y, 1e-4f);
        Assert.AreEqual(0f, result.z, 1e-4f);
    }

    [Test]
    public void HardObstacleConstraint_DisaridakiDusmaniDegistirmez()
    {
        Vector3 input = new Vector3(5f, 9f, 0f);

        Assert.AreEqual(input, Dispatch(input, 4f));
    }

    [Test]
    public void HardObstacleConstraint_MerkezdeDeterministikYonKullanir()
    {
        Vector3 result = Dispatch(new Vector3(0f, 3f, 0f), 4f);

        Assert.AreEqual(new Vector3(4f, 3f, 0f), result);
    }

    private static Vector3 Dispatch(Vector3 position, float radius)
    {
        Assert.IsTrue(SystemInfo.supportsComputeShaders, "Compute shader desteği gerekli.");
        ComputeShader shader = AssetDatabase.LoadAssetAtPath<ComputeShader>(
            "Assets/meuthings/Shaders/CS_EnemyMovement.compute");
        Assert.IsNotNull(shader);
        Assert.IsTrue(shader.HasKernel("HardObstacleConstraint"));

        int kernel = shader.FindKernel("HardObstacleConstraint");
        var enemies = new[]
        {
            new EnemyData { position = position, state = 1u }
        };
        var obstacles = new[]
        {
            new ObstacleData
            {
                position = Vector3.zero,
                radius = radius,
                halfExtents = Vector3.zero,
                shapeType = 2u
            }
        };

        using var enemyBuffer = new ComputeBuffer(1, Marshal.SizeOf<EnemyData>());
        using var obstacleBuffer = new ComputeBuffer(1, Marshal.SizeOf<ObstacleData>());
        enemyBuffer.SetData(enemies);
        obstacleBuffer.SetData(obstacles);
        shader.SetBuffer(kernel, "_EnemyBuffer", enemyBuffer);
        shader.SetBuffer(kernel, "_ObstacleBuffer", obstacleBuffer);
        shader.SetInt("_EnemyCount", 1);
        shader.SetInt("_ObstacleCount", 1);
        shader.Dispatch(kernel, 1, 1, 1);
        enemyBuffer.GetData(enemies);
        return enemies[0].position;
    }
}
