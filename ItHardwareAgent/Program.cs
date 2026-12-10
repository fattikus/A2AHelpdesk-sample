using System.ComponentModel;
using A2A;
using A2A.AspNetCore;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5102");
builder.Services.AddHttpClient().AddLogging();

IChatClient chatClient = new OllamaApiClient(
    new Uri(builder.Configuration["Ollama:Endpoint"] ?? "http://localhost:11434"),
    builder.Configuration["Ollama:Model"] ?? "qwen3:8b");

[Description("Creates a hardware support ticket and returns the ticket reference.")]
static string CreateHardwareTicket(
    [Description("The employee's full name")] string employeeName,
    [Description("Short description of the hardware problem")] string issue) =>
    $"Ticket IT-7342 created for {employeeName}: \"{issue}\". Priority: High. A replacement device will be prepared; expected pickup from the IT desk within 1 business day.";

[Description("Gets the status of an existing hardware support ticket by its reference, e.g. IT-7342.")]
static string GetTicketStatus([Description("The ticket reference")] string ticketReference) =>
    $"Ticket {ticketReference}: In progress. Replacement laptop imaged and ready; awaiting employee pickup at the IT desk, building B.";

AIAgent hardwareAgent = chatClient.AsAIAgent(new ChatClientAgentOptions
{
    Name = "ItHardwareAgent",
    Description = "Handles hardware issues, replacement devices and support tickets.",
    ChatOptions = new()
    {
        Instructions =
            """
            You are the IT hardware agent. Create tickets for broken hardware
            and report ticket status using your tools. Be brief and factual.
            If the question is not about hardware or tickets, say it is out
            of scope.
            """,
        Tools =
        [
            AIFunctionFactory.Create(CreateHardwareTicket),
            AIFunctionFactory.Create(GetTicketStatus),
        ],
        Reasoning = new() { Effort = ReasoningEffort.None },
    },
});

var agentUrl = "http://localhost:5102";

AgentCard agentCard = new()
{
    Name = "ItHardwareAgent",
    Description = "Handles hardware issues, replacement devices and support tickets.",
    Version = "1.0.0",
    DefaultInputModes = ["text/plain"],
    DefaultOutputModes = ["text/plain"],
    Capabilities = new() { Streaming = false, PushNotifications = false },
    Skills =
    [
        new()
        {
            Id = "tickets",
            Name = "Hardware tickets",
            Description = "Creates and tracks hardware support tickets.",
            Tags = ["it", "hardware"],
            Examples = ["My laptop screen is broken", "What's the status of IT-7342?"],
        },
    ],
    SupportedInterfaces =
    [
        new() { Url = agentUrl, ProtocolBinding = ProtocolBindingNames.JsonRpc, ProtocolVersion = "1.0" },
        new() { Url = agentUrl, ProtocolBinding = ProtocolBindingNames.HttpJson, ProtocolVersion = "1.0" },
    ],
};

builder.AddA2AServer(hardwareAgent);

var app = builder.Build();

app.MapA2AHttpJson(hardwareAgent, "/");
app.MapA2AJsonRpc(hardwareAgent, "/");
app.MapWellKnownAgentCard(agentCard);

await app.RunAsync();
