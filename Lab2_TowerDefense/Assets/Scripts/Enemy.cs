using UnityEngine;

/// <summary>Enemy unit driven by the State pattern; returned to the factory pool instead of being destroyed.</summary>
public class Enemy : MonoBehaviour
{
    public Vector2Int Cell;
    public EnemyFactory Owner;
    float speed; int hp; IEnemyState state; Vector3 target;

    public void Init(Vector2Int cell, float spd, int health)
    {
        Cell = cell; speed = spd; hp = health; state = WalkState.I;
        transform.position = target = new Vector3(cell.x, 0.5f, cell.y);
    }
    public void SetState(IEnemyState s) => state = s;
    public void Tick(float dt) => state?.Tick(this, dt);

    public void MoveTowards(Vector2Int next, float dt)
    {
        target = new Vector3(next.x, 0.5f, next.y);
        transform.position = Vector3.MoveTowards(transform.position, target, speed * dt);
        if ((transform.position - target).sqrMagnitude < 0.0001f) Cell = next;
    }
    public void Release() { state = null; if (Owner != null) Owner.Release(this); else Destroy(gameObject); }
}
