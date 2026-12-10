using A2A;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.A2A;
using Microsoft.Extensions.AI;
using OllamaSharp;

// The hosts our front desk is allowed to talk to. Anything else in an
// agent card is rejected - secure by default.
string[] allowedHosts = ["localhost"];

// Local demo servers run plain http, so we opt in explicitly.
A2AAgentOptions a2aOptions = new() { AllowAgentCardHostsInsecureHttp = true };

AIAgent hrAgent = await new A2ACardResolver(new Uri("http://localhost:5101"))
    .GetAIAgentAsync(allowedHosts, a2aOptions);

AIAgent itAgent = await new A2ACardResolver(new Uri("http://localhost:5102"))
    .GetAIAgentAsync(allowedHosts, a2aOptions);

Console.WriteLine($"Connected to: {hrAgent.Name} - {hrAgent.Description}");
Console.WriteLine($"Connected to: {itAgent.Name} - {itAgent.Description}");
Console.WriteLine();

IChatClient chatClient = new OllamaApiClient(
    new Uri("http://localhost:11434"), "qwen3:8b");

AIAgent frontDesk = chatClient.AsAIAgent(new ChatClientAgentOptions
{
    Name = "FrontDesk",
    ChatOptions = new()
    {
        Instructions =
            """
            You are the employee helpdesk front desk. Delegate payroll and
            leave questions to the HR payroll agent tool, and hardware or
            ticket questions to the IT hardware agent tool. Always pass the
            employee's name along. Combine the tool answers into one short,
            friendly reply.
            """,
        Tools = [hrAgent.AsAIFunction(), itAgent.AsAIFunction()],
        Reasoning = new() { Effort = ReasoningEffort.None },
    },
});

AgentSession session = await frontDesk.CreateSessionAsync();

string question =
    "Hi, I'm Maria Grech. My laptop died this morning and I also want to " +
    "check how many leave days I have left this year.";

Console.WriteLine($"Employee: {question}");
Console.WriteLine();

AgentResponse response = await frontDesk.RunAsync(question, session);
Console.WriteLine($"Front desk: {response}");

Console.WriteLine();
string followUp = "Thanks! And what was my net pay last month?";
Console.WriteLine($"Employee: {followUp}");
Console.WriteLine();

response = await frontDesk.RunAsync(followUp, session);
Console.WriteLine($"Front desk: {response}");
