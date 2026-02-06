using UnityEngine;

public enum CentipedeEntityType
{
    Player,
    Bullet,
    CentipedeSegment,
    Mushroom
}

public class CentipedeEntity : MonoBehaviour
{
    public CentipedeEntityType entityType;
}
