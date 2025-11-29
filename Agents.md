# AgenTerra Agents

This document provides an overview of all available agents in the AgenTerra project.

## Project Guidelines
- The project should use the **Microsoft.Agents.AI** NuGet package for all AI agent capabilities.
  - Provides `ChatClientAgent`, `AgentThread`, built-in tool loop, and streaming support.
  - Includes `Microsoft.Extensions.AI.Abstractions` as a dependency (`IChatClient`, `AIFunction`, `ChatMessage`, etc.).
  - See [Microsoft Agent Framework](https://github.com/microsoft/agent-framework) for documentation.
- Each feature implementation must include:
  - **Tests** to verify correctness and reliability.
  - **Samples** to demonstrate usage and provide examples.
- Create a **feature branch** for each new feature before starting implementation.
- **Minimize external dependencies** to reduce security risks and attack surface:
  - Evaluate if a dependency is truly necessary before adding it.
  - Prefer inline implementations for small utilities (e.g., SVG icons) over external packages.
  - Each dependency adds supply chain risk—fewer packages mean fewer vulnerabilities.
  - Use `npm audit` regularly and keep `package-lock.json` committed.

## Sample Code Organization
- Sample code should be organized into separate classes in the `samples/AgenTerra.Sample` directory.
- Each feature should have its own sample class (e.g., `ReasoningToolSample.cs`, `WorkflowSessionStateSample.cs`, `KnowledgeReadersSample.cs`).
- Sample classes should:
  - Be in the `AgenTerra.Sample` namespace
  - Include XML documentation describing the sample's purpose
  - Have a public static `RunAsync()` method that can be called from `Program.cs`
- The `Program.cs` file should provide a menu to select which sample to run, making it easy to demonstrate different features independently.


## Available Agents

### C# Expert Agent
**Location:** `agents/CSharpExpert.agent.md`

A specialized agent for C# development tasks, including:
 
 **Commit Message Guideline:**
 - When committing changes, always write a reasonable commit message.
 - The message should include a short summary of the changes made.
 
 This helps maintain clarity and traceability in the project history.
