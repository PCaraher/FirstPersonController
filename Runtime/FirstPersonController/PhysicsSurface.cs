using UnityEngine;
using UnityEngine.Events;

public enum SurfaceType
{
    Rock, DirtyGround, Grass, Gravel, Leaves, Metal, Mud, Sand, Snow, Tile, Water, Wood
}

public class PhysicsSurface : MonoBehaviour
{
    public UnityEvent OnCollide;
    public SurfaceType surfaceType;

    private void OnCollisionEnter(UnityEngine.Collision collision)
    {
        OnCollide?.Invoke();
    }
}
