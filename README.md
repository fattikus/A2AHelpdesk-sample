# A2A Helpdesk — Multi-Team AI Agents in .NET, 100% Local

Companion code for the blog post [A2A for .NET Hits Release Candidate — And It Kills Your Agent Glue Code](https://blog.promptly.mt/a2a-dotnet-helpdesk/).

An employee helpdesk where a front-desk agent delegates to two remote agents owned by different "teams" — HR payroll and IT hardware — over the open [A2A (Agent2Agent) protocol](https://a2a-protocol.org/latest/). Everything runs locally on Ollama. No cloud keys, no custom integration code between the services.

## Architecture

```
FrontDesk (console)  --A2A-->  HrPayrollAgent (ASP.NET, :5101)
        \------------A2A-->  ItHardwareAgent (ASP.NET, :5102)

All three agents are backed by local Ollama (qwen3:8b).
```

- **HrPayrollAgent** — payslip and leave-balance tools, exposed via the A2A hosting packages with an agent card at `/.well-known/agent-card.json`
- **ItHardwareAgent** — hardware ticket tools, same shape on port 5102
- **FrontDesk** — resolves both agent cards with `A2ACardResolver`, turns each remote agent into a tool with `AsAIFunction()`, and runs a multi-turn conversation

## Stack

| Package | Version | Status |
|---|---|---|
| Microsoft.Agents.AI.A2A | 1.29.0-rc1 | Release Candidate |
| Microsoft.Agents.AI.Hosting.A2A.AspNetCore | 1.29.0-preview.261207.1 | Preview |
| Microsoft.Agents.AI | 1.29.0 | GA |
| OllamaSharp | 5.5.2 | |

Requires **.NET 10** and [Ollama](https://ollama.com).

## Run it

```bash
git clone https://github.com/fattikus/A2AHelpdesk-sample.git
cd A2AHelpdesk-sample
ollama pull qwen3:8b

# Terminal 1
dotnet run --project HrPayrollAgent

# Terminal 2
dotnet run --project ItHardwareAgent

# Terminal 3
dotnet run --project FrontDesk
```

Expected output (real run):

```text
Connected to: HrPayrollAgent - Answers payroll and leave questions for employees.
Connected to: ItHardwareAgent - Handles hardware issues, replacement devices and support tickets.

Employee: Hi, I'm Maria Grech. My laptop died this morning and I also want to check how many leave days I have left this year.

Front desk: A support ticket (IT-7342) has been created for your laptop issue, and a replacement device will be ready for pickup from the IT desk within 1 business day. You have 11.5 days of annual leave remaining for 2026, of which 3 must be used before 31 December.

Employee: Thanks! And what was my net pay last month?

Front desk: Your net pay for November 2026 was EUR 2,987.45.
```

## Notes

- The demo servers run plain `http` on localhost, so the client opts in with `AllowAgentCardHostsInsecureHttp = true` (experimental API — hence `NoWarn: MAAI001` in `FrontDesk.csproj`). In production, A2A is https-only with a required `allowedHosts` list.
- qwen3 is a reasoning model; `Reasoning = new() { Effort = ReasoningEffort.None }` keeps tool round-trips fast on local hardware.
- Override the Ollama endpoint/model for the agent services via config: `Ollama:Endpoint`, `Ollama:Model`.

## License

MIT
