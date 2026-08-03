using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;

public static class ColliderConversion
{
    public static BlobAssetReference<Collider> Convert(
        UnityEngine.Collider collider,
        CollisionResponsePolicy collisionResponse,
        BlobAssetStore blobStore)
    {
        var material = Material.Default;
        material.CollisionResponse = collisionResponse;

        BlobAssetReference<Collider> asset;

        if (collider is UnityEngine.BoxCollider bc)
        {
            asset = BoxCollider.Create(new BoxGeometry
            {
                Size = new float3(bc.size) * new float3(bc.transform.localScale),
                Orientation = quaternion.identity,
                Center = float3.zero
            }, CollisionFilter.Default, material);
        }
        else if (collider is UnityEngine.SphereCollider sc)
        {
            float scale = math.max(
                math.max(collider.transform.localScale.x, collider.transform.localScale.y),
                collider.transform.localScale.z);

            asset = SphereCollider.Create(new SphereGeometry
            {
                Radius = sc.radius * scale,
                Center = float3.zero
            }, CollisionFilter.Default, material);
        }
        else if (collider is UnityEngine.CapsuleCollider cc)
        {
            float rScale = math.max(collider.transform.localScale.x, collider.transform.localScale.z);

            asset = CapsuleCollider.Create(new CapsuleGeometry
            {
                Radius = cc.radius * rScale,
                Vertex0 = new float3(0, -cc.height * 0.5f, 0) * collider.transform.localScale.y,
                Vertex1 = new float3(0, cc.height * 0.5f, 0) * collider.transform.localScale.y
            }, CollisionFilter.Default, material);
        }
        else
        {
            throw new System.NotSupportedException($"不支持的类型: {collider.GetType()}");
        }

        blobStore.TryAdd(ref asset);
        return asset;
    }
}