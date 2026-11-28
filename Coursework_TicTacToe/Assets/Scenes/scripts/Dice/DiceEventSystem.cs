using UnityEngine;

public class DiceEventSystem : MonoBehaviour
{
    public DET GetEventByRoll(int roll)
    {
        switch (roll)
        {
            case 1:
                return DET.DamageSelf;
            case 2:
                return DET.DamageEnemy;
            case 3:
                return DET.HealSelf;
            case 4:
                return DET.SkipEnemyTurn;
            case 5:
                return DET.DoubleNextDamage;
            case 6:
                return DET.Nothing;
            default:
                return DET.Nothing;
        }
    }

    public string GetDescription(DET eventType)
    {
        switch (eventType)
        {
            case DET.DamageSelf:
                return "Неудача! Игрок получает урон";
            case DET.DamageEnemy:
                return "Противник получает дополнительный урон";
            case DET.HealSelf:
                return "Удача! Игрок восстанавливает здоровье";
            case DET.SkipEnemyTurn:
                return "Противник пропустит следующий ход";
            case DET.DoubleNextDamage:
                return "Следующая линия нанесёт двойной урон";
            case DET.Nothing:
                return "Ничего не произошло";
        }
        return "Неизвестное событие";
    }
}
