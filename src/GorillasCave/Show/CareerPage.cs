using GorillasCave.Rooms;

namespace GorillasCave.Show;

public enum Act { Party, Chance, Logic, Mischief, Vault, Victory }

public static class Adventure
{
    public static Act Chapter(string id) => id switch
    {
        "potions" or "doors" => Act.Chance,
        "liars" or "deduction" or "machines" or "blocks" => Act.Logic,
        "morality" or "bigask" or "golem" => Act.Mischief,
        "treasure" => Act.Vault,
        _ => Act.Party
    };

    public static string Title(this Act act) => act switch
    {
        Act.Chance => "I   ·   Caverns of Chance",
        Act.Logic => "II   ·   Halls of Logic",
        Act.Mischief => "III   ·   Machines of Mischief",
        Act.Vault => "Final challenge",
        _ => "The adventure begins"
    };
}

public sealed record Career(string Sprite, string Job, string Example);

public sealed record CareerPage(LessonIdea Idea, string Title, string Question, Career[] Jobs)
{
    public static CareerPage? Camp(Act act) => act switch
    {
        Act.Chance => new(LessonIdea.Test, "Who tests a guess?", "What would you try more than once?",
        [
            new("monkey_data", "Scientists", "I test seeds to see how many sprout."),
            new("monkey_sports", "Sports analysts", "I count baskets from each spot."),
            new("monkey_weather", "Forecasters", "I check how often I predicted rain."),
            new("monkey_game", "Game designers", "I test how often a rare prize drops.")
        ]),
        Act.Logic => new(LessonIdea.Debug, "Who hunts bugs?", "Which clue would you look for first?",
        [
            new("monkey_clues", "Detectives", "I match footprints to shoes."),
            new("monkey_game", "Programmers", "I step through code to find a bug."),
            new("monkey_build", "Engineers", "I test one gear at a time."),
            new("monkey_wildlife", "Wildlife trackers", "I check tracks for signs of bears.")
        ]),
        Act.Mischief => new(LessonIdea.Safety, "Who thinks ahead?", "What could go wrong? How could we prevent it?",
        [
            new("monkey_data", "AI researchers", "I look for questions that fool an AI."),
            new("monkey_lock", "Security engineers", "I keep your passwords private."),
            new("monkey_robot", "Robot builders", "I make robots stop near people."),
            new("monkey_build", "Safety engineers", "I test brakes before a car hits the road.")
        ]),
        _ => null
    };
}
