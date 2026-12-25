namespace GorillasCave.Show;

public sealed record Career(string Sprite, string Job, string Example);

public sealed record CareerPage(string Title, string Question, Career[] Jobs)
{
    public static CareerPage? ForRoom(string id) => id switch
    {
        "potions" => new("Who uses samples?", "We sampled potions. What do these monkeys sample at work?",
        [
            new("monkey_data", "Data scientists", "I check game scores to find tricky levels."),
            new("monkey_sports", "Sports statisticians", "I count baskets in 10 shots from each spot."),
            new("monkey_wildlife", "Wildlife biologists", "I count bats in a few caves to see where they like to sleep."),
            new("monkey_water", "Water scientists", "I test water from a few spots to see if the lake is clean.")
        ]),
        "liars" => new("Who follows clues?", "We ruled out doors. What clues help these monkeys solve a mystery?",
        [
            new("monkey_clues", "Detectives", "I compare a footprint with the shoes at the scene."),
            new("monkey_wildlife", "Park rangers", "I follow tracks to see who ate the berries."),
            new("monkey_water", "Lab scientists", "I test lake water to find out why fish left."),
            new("monkey_game", "Game testers", "I try each button to find which one freezes the game.")
        ]),
        "machines" => new("Who fixes mixed-up steps?", "We moved the peel step. What could go wrong if these steps got swapped?",
        [
            new("monkey_data", "Programmers", "I make the game count the points before it picks a winner."),
            new("monkey_robot", "Robot builders", "I teach a robot to grab a box before it lifts it."),
            new("monkey_chef", "Bakers", "I let the cake cool before I put icing on it."),
            new("monkey_art", "Animators", "I put pictures in order so a jump looks real.")
        ]),
        "doors" => new("Who works with chance?", "We tried 100 games. What would you try more than once?",
        [
            new("monkey_weather", "Weather forecasters", "I compare lots of forecasts to see how likely rain is."),
            new("monkey_game", "Game designers", "I test how often players find a rare prize."),
            new("monkey_sports", "Basketball coaches", "I track shots to pick our best shooter."),
            new("monkey_data", "Statisticians", "I roll a die 100 times to check if it looks fair.")
        ]),
        "golem" => new("Who protects secrets?", "The golem gave away a secret. What should these monkeys keep private?",
        [
            new("monkey_lock", "Security engineers", "I make sure only you can open your locker."),
            new("monkey_game", "Game developers", "I keep real names off the scoreboard."),
            new("monkey_clues", "Privacy officers", "I check photos for names before we share them."),
            new("monkey_robot", "AI testers", "I check if a chatbot can keep a pretend secret.")
        ]),
        "morality" => new("Who makes safety rules?", "We taught a car to stop. Who else needs to think about people nearby?",
        [
            new("monkey_build", "Traffic engineers", "I give walkers enough time to cross the street."),
            new("monkey_robot", "Robot engineers", "I make a robot stop when someone gets too close."),
            new("monkey_weather", "Weather forecasters", "I warn teams when a storm is on the way."),
            new("monkey_wildlife", "Park rangers", "I move a trail away from a bear's den.")
        ]),
        "bigask" => new("Who asks for details?", "We forgot to say no spiders! What would you ask before starting a job?",
        [
            new("monkey_chef", "Chefs", "What foods should I leave out of the party snacks?"),
            new("monkey_art", "Illustrators", "Should the dragon look scary or silly?"),
            new("monkey_game", "Game designers", "How many friends want to play together?"),
            new("monkey_robot", "Robot builders", "Which toys should my robot leave on the floor?")
        ]),
        _ => null
    };
}
