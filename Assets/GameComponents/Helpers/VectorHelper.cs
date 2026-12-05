using UnityEngine;

public class VectorHelper
{
    public static Vector2 GetVector2(Vector3 currentVector)
    {
        return new Vector2(currentVector.x, currentVector.y);
    }

    public static Vector3 GetVector3(Vector2 currentVector)
    {
        return new Vector3(currentVector.x, currentVector.y,0);
    }
}