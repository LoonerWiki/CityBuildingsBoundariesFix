// Compile-only game API. Never install this assembly.
using UnityEngine;
[assembly: System.Runtime.CompilerServices.ReferenceAssembly]

public class BalloonBodyPhysics : MonoBehaviour {}
public class BasementRoom : MonoBehaviour
{
    public enum RoomKind { City = 4 }
    public RoomKind CurrentRoom { get; }
    public Bounds InteriorBounds { get; }
    public Bounds BalloonBounds { get; }
}
