using System;

public class PlayerProfile
{
    public string Name { get; private set; }
    public int Level { get; private set; }
    public int Experience { get; private set; }
    public int Wins { get; private set; }
    public int Losses { get; private set; }
    public int RequiredExperience
    {
        get { return GetRequiredExperience(); }
    }
    private const int BaseExperienceRequired = 500;
    private const int ExperienceIncrease = 500;
    private const int LevelsPerIncrease = 10;
    private static readonly Random random = new Random();

    public PlayerProfile()
    {
        Name = $"DefaultUser{random.Next(1, 101)}";
        Level = 0;
        Experience = 0;
        Wins = 0;
        Losses = 0;
    }

    public void ChangeName(string newName)
    {
        if (string.IsNullOrWhiteSpace(newName)) return;
        Name = newName.Trim();
    }

    public void RegisterWin(int experienceReward)
    {
        Wins++;
        AddExperience(experienceReward);
    }

    public void RegisterLoss(int experienceReward)
    {
        Losses++;
        AddExperience(experienceReward);
    }

    private void AddExperience(int experience)
    {
        if (experience <= 0) return;
        Experience += experience;
        CheckLevelUp();
    }

    private int GetRequiredExperience()
    {
        return BaseExperienceRequired + (Level / LevelsPerIncrease) * ExperienceIncrease;
    }

    private void CheckLevelUp()
    {
        while (Experience >= GetRequiredExperience())
        {
            Experience -= GetRequiredExperience();
            Level++;
        }
    }
}
