using UnityEngine;

/// <summary>Camera follow point: tracks the hero vertically only, so the camera never slides past the side walls.</summary>
[DefaultExecutionOrder(100)]
public class CameraTarget : MonoBehaviour
{
    public Transform hero;
    public float fixedX = 0f;
    public float yOffset = 0.9f;

    void Update()
    {
        if (hero == null) return;
        transform.position = new Vector3(fixedX, hero.position.y + yOffset, 0f);
    }
}
