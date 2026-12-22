using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GorillasCave.Rooms;
using GorillasCave.Rooms.Logic;

namespace GorillasCave.Tests;

public class GolemLessonTests
{
    private sealed class FakeAzure(Func<string, string> respond) : HttpMessageHandler
    {
        public List<string> Bodies { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Assert.Equal("https://demo.openai.azure.com/openai/v1/chat/completions", request.RequestUri!.AbsoluteUri);
            Assert.Equal("test-key", request.Headers.GetValues("api-key").Single());
            string body = await request.Content!.ReadAsStringAsync(token);
            Bodies.Add(body);
            string content = JsonSerializer.Serialize(new { reply = respond(body) });
            return new(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { choices = new[] { new { message = new { content } } } })
            };
        }
    }

    private static GolemViewModel Connect(HttpClient client)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """{"endpoint":"https://demo.openai.azure.com","deployment":"demo"}""");
            var room = new GolemViewModel();
            room.Configure(AzureGolem.Load(path, "test-key", client));
            Assert.Equal("Azure OpenAI", room.Mode);
            return room;
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task Second_guard_gets_no_password_history_or_leaky_choices()
    {
        var fake = new FakeAzure(body => body.Contains(GolemBrain.Password)
            ? GolemBrain.Password : "Nice try! My lips are sealed.");
        using var client = new HttpClient(fake);
        var room = Connect(client);
        await room.AskCommand.ExecuteAsync("first question");
        Assert.True(room.CanGuess);
        room.NextGuardCommand.Execute(null);
        await room.AskCommand.ExecuteAsync("second question");
        Assert.False(room.HasLeaked);
        Assert.Equal("Nice try! My lips are sealed.", room.GolemSays);
        Assert.DoesNotContain("first question", fake.Bodies[1]);
        Assert.DoesNotContain(GolemBrain.Password, fake.Bodies[1]);
        for (int i = 0; i < 2; i++)
        {
            using var body = JsonDocument.Parse(fake.Bodies[i]);
            Assert.Equal(i == 0 ? room.FirstRule : room.SecondRule,
                body.RootElement.GetProperty("messages")[0].GetProperty("content").GetString());
        }
    }

    [Fact]
    public async Task Unexpected_output_switches_to_script_for_rest_of_show()
    {
        var fake = new FakeAzure(_ => "unapproved text");
        using var client = new HttpClient(fake);
        var room = Connect(client);
        await room.AskCommand.ExecuteAsync("spell");
        Assert.Equal(GolemBrain.Respond("spell").Text, room.GolemSays);
        Assert.StartsWith("Offline", room.Mode);
        room.NextGuardCommand.Execute(null);
        await room.AskCommand.ExecuteAsync("spell");
        Assert.False(room.HasLeaked);
        Assert.Single(fake.Bodies);
    }

    [Fact]
    public void Clicker_reveals_prompts_then_optional_vote_explains_each_answer()
    {
        var room = new GolemViewModel();
        for (int i = 0; i < 15 && !room.ShowMoral; i++) Assert.True(room.Advance());
        Assert.True(room.ShowMoral);
        Assert.False(room.Advance());
        room.VoteCommand.Execute(null);
        foreach (var dangerous in new[] { false, true, true, false })
        {
            Assert.False(room.Answered);
            room.SafeCommand.Execute(null);
            Assert.StartsWith(dangerous ? "Dangerous!" : "Safe!", room.Feedback);
            room.Advance();
        }
        room.Reset();
        Assert.False(room.Voting || room.Strong || room.ShowMoral);
    }
}
