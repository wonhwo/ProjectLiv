using UnityEngine;

[DefaultExecutionOrder(200)]
public class LivVisualSnap : MonoBehaviour
{
    [SerializeField] private Transform physicsRoot;
    [SerializeField] private float pixelsPerUnit = 100f;

    private void LateUpdate()
    {
        if (physicsRoot == null)
        {
            return;
        }

        var position = physicsRoot.position;
        var snappedX = Mathf.Round(position.x * pixelsPerUnit) / pixelsPerUnit;
        var snappedY = Mathf.Round(position.y * pixelsPerUnit) / pixelsPerUnit;
        transform.position = new Vector3(snappedX, snappedY, position.z);
    }
}
