using System.ComponentModel;
using A2A;
using A2A.AspNetCore;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OllamaSharp;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5101");
builder.Services.AddHttpClient().AddLogging();

IChatClient chatClient = new OllamaApiClient(
    new Uri(builder.Configuration["Ollama:Endpoint"] ?? "http://localhost:11434"),
    builder.Configuration["Ollama:Model"] ?? "qwen3:8b");

[Description("Gets the latest payslip summary for an employee by their name.")]
static string GetPayslip([Description("The employee's full name")] string employeeName) =>
    $"Payslip for {employeeName} (November 2026): gross EUR 4,200.00, net EUR 2,987.45, paid on 28 Nov 2026 via bank transfer.";

[Description("Gets the remaining annual leave balance for an employee by their name.")]
static string GetLeaveBalance([Description("The employee's full name")] string employeeName) =>
    $"{employeeName} has 11.5 days of annual leave remaining for 2026, of which 3 must be used before 31 December.";

AIAgent payrollAgent = chatClient.AsAIAgent(new ChatClientAgentOptions
{
    Name = "HrPayrollAgent",
    Description = "Answers payroll and leave questions for employees.",
    ChatOptions = new()
    {
        Instructions =
            """
            You are the HR payroll agent. Answer questions about payslips and
            leave balances using your tools. Be brief and factual. If the
            question is not about payroll or leave, say it is out of scope.
            """,
        Tools =
        [
            AIFunctionFactory.Create(GetPayslip),
            AIFunctionFactory.Create(GetLeaveBalance),
        ],
        Reasoning = new() { Effort = ReasoningEffort.None },
    },
});

var agentUrl = "http://localhost:5101";

AgentCard agentCard = new()
{
    Name = "HrPayrollAgent",
    Description = "Answers payroll and leave questions for employees.",
    Version = "1.0.0",
    DefaultInputModes = ["text/plain"],
    DefaultOutputModes = ["text/plain"],
    Capabilities = new() { Streaming = false, PushNotifications = false },
    Skills =
    [
        new()
        {
            Id = "payslips",
            Name = "Payslips",
            Description = "Looks up an employee's latest payslip.",
            Tags = ["hr", "payroll"],
            Examples = ["What was my net pay last month?"],
        },
        new()
        {
            Id = "leave",
            Name = "Leave balance",
            Description = "Checks remaining annual leave.",
            Tags = ["hr", "leave"],
            Examples = ["How many leave days do I have left?"],
        },
    ],
    SupportedInterfaces =
    [
        new() { Url = agentUrl, ProtocolBinding = ProtocolBindingNames.JsonRpc, ProtocolVersion = "1.0" },
        new() { Url = agentUrl, ProtocolBinding = ProtocolBindingNames.HttpJson, ProtocolVersion = "1.0" },
    ],
};

builder.AddA2AServer(payrollAgent);

var app = builder.Build();

app.MapA2AHttpJson(payrollAgent, "/");
app.MapA2AJsonRpc(payrollAgent, "/");
app.MapWellKnownAgentCard(agentCard);

await app.RunAsync();
