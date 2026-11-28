using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int maxHealth;
    private int currentHealth;

    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;

    private void Awake()
    {
        ResetHealth();
    }

    public void TakeDamage(int amount)
    {
        if (IsDead()) return;
        currentHealth -= amount;
        if (currentHealth <= 0) currentHealth = 0;
    }

    public bool IsDead()
    {
        return currentHealth <= 0;
    }

    public void Heal(int amount)
    {
        if (IsDead()) return;
        currentHealth += amount;
        if (currentHealth > maxHealth) currentHealth = maxHealth;
    }

    public void ResetHealth()
    {
        currentHealth = maxHealth;
    }
}
