# AgenTerra API Specification

## Overview

This document specifies the REST API layer for AgenTerra, enabling external clients (including future UI) to interact with the agent system.

## Project Structure

```
src/
  AgenTerra.Api/
    AgenTerra.Api.csproj
    Program.cs
    Endpoints/
      AgentEndpoints.cs
      SessionEndpoints.cs
      DocumentEndpoints.cs
    Models/
      ChatRequest.cs
      ChatResponse.cs
      SessionResponse.cs
      DocumentReadRequest.cs
      DocumentReadResponse.cs
      ErrorResponse.cs
tests/
  AgenTerra.Api.Tests/
    AgenTerra.Api.Tests.csproj
    AgentEndpointsTests.cs
    SessionEndpointsTests.cs
    DocumentEndpointsTests.cs
```

## Dependencies

- `Microsoft.AspNetCore.OpenApi` - OpenAPI/Swagger documentation
- `AgenTerra.Core` - Core agent functionality
- `Microsoft.Extensions.AI.OpenAI` - OpenAI chat client (configurable)

## API Endpoints

### 1. Agent Chat

#### POST /api/agent/chat

Send a message to the agent and receive a response.

**Request Body:**
```json
{
  "message": "string",           // Required: User message
  "sessionId": "string?",        // Optional: Session ID for conversation continuity
  "systemPrompt": "string?"      // Optional: Override default system prompt
}
```

**Response (200 OK):**
```json
{
  "response": "string",          // Agent's response message
  "sessionId": "string",         // Session ID (generated if not provided)
  "reasoningSteps": [            // Optional: Reasoning steps if tools were used
    {
      "type": "Think|Analyze",
      "title": "string",
      "content": "string",
      "confidence": 0.0-1.0,
      "timestamp": "ISO8601"
    }
  ],
  "toolsUsed": ["string"],       // List of tools invoked during response
  "tokenUsage": {                // Optional: Token usage if available
    "inputTokens": 0,
    "outputTokens": 0,
    "totalTokens": 0
  }
}
```

**Error Responses:**
- `400 Bad Request` - Invalid request (missing message, etc.)
- `500 Internal Server Error` - Agent processing error

---

### 2. Session Management

#### GET /api/sessions/{sessionId}

Retrieve session state and conversation history.

**Response (200 OK):**
```json
{
  "sessionId": "string",
  "state": {                     // Key-value state storage
    "key": "value"
  },
  "createdAt": "ISO8601",
  "updatedAt": "ISO8601"
}
```

**Error Responses:**
- `404 Not Found` - Session does not exist

---

#### DELETE /api/sessions/{sessionId}

Delete a session and its associated state.

**Response (204 No Content):** Session deleted successfully.

**Error Responses:**
- `404 Not Found` - Session does not exist

---

#### GET /api/sessions/{sessionId}/reasoning

Retrieve reasoning history for a session.

**Response (200 OK):**
```json
{
  "sessionId": "string",
  "steps": [
    {
      "type": "Think|Analyze",
      "title": "string",
      "content": "string",
      "confidence": 0.0-1.0,
      "timestamp": "ISO8601"
    }
  ]
}
```

---

### 3. Document Reading

#### POST /api/documents/read

Read and extract content from an uploaded document.

**Request:** `multipart/form-data`
- `file` - The document file (Required)

**Response (200 OK):**
```json
{
  "fileName": "string",
  "text": "string",              // Extracted text content
  "source": "string",            // Source path/name
  "fileSizeBytes": 0,
  "characterCount": 0,
  "pageCount": 0,                // For PDFs
  "metadata": {                  // Additional metadata
    "key": "value"
  }
}
```

**Error Responses:**
- `400 Bad Request` - No file provided or invalid file
- `415 Unsupported Media Type` - File type not supported

---

#### GET /api/documents/supported-formats

List supported document formats.

**Response (200 OK):**
```json
{
  "formats": [
    {
      "extension": ".txt",
      "mimeType": "text/plain",
      "description": "Plain text files"
    },
    {
      "extension": ".pdf",
      "mimeType": "application/pdf",
      "description": "PDF documents"
    }
  ]
}
```

---

### 4. Health & Info

#### GET /api/health

Health check endpoint.

**Response (200 OK):**
```json
{
  "status": "healthy",
  "timestamp": "ISO8601",
  "version": "string"
}
```

---

#### GET /api/info

Get API and agent configuration info.

**Response (200 OK):**
```json
{
  "name": "AgenTerra",
  "version": "string",
  "features": {
    "reasoning": true,
    "documentReading": true,
    "sessionState": true
  },
  "supportedModels": ["string"]
}
```

---

## Configuration

### appsettings.json

```json
{
  "AgenTerra": {
    "DefaultModel": "gpt-4o-mini",
    "Agent": {
      "Name": "AgenTerra Assistant",
      "Instructions": "You are a helpful AI assistant..."
    },
    "OpenAI": {
      "ApiKey": "${OPENAI_API_KEY}",  // From environment variable
      "Model": "gpt-4o-mini"
    },
    "Ollama": {
      "Endpoint": "http://localhost:11434",
      "Model": "llama3.2"
    }
  },
  "Cors": {
    "AllowedOrigins": ["http://localhost:3000", "http://localhost:5173"]
  }
}
```

---

## Implementation Details

### Minimal API Structure

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddAgenTerraCore();
builder.Services.AddAgenTerraAgent(options => {
    options.Name = "AgenTerra Assistant";
}, () => {
    // Configure chat client based on settings
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();
builder.Services.AddCors();

var app = builder.Build();

// Configure middleware
app.UseCors(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>())
    .AllowAnyMethod()
    .AllowAnyHeader());

app.UseOpenApi();

// Map endpoints
app.MapAgentEndpoints();
app.MapSessionEndpoints();
app.MapDocumentEndpoints();
app.MapHealthEndpoints();

app.Run();
```

### Endpoint Registration Pattern

```csharp
// Endpoints/AgentEndpoints.cs
public static class AgentEndpoints
{
    public static IEndpointRouteBuilder MapAgentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/agent")
            .WithTags("Agent")
            .WithOpenApi();

        group.MapPost("/chat", ChatAsync)
            .WithName("Chat")
            .WithDescription("Send a message to the agent");

        return app;
    }

    private static async Task<IResult> ChatAsync(
        ChatRequest request,
        AgenTerraAgent agent,
        IReasoningTool reasoningTool,
        CancellationToken cancellationToken)
    {
        // Implementation
    }
}
```

---

## Testing Strategy

### Unit Tests
- Mock `IChatClient` for agent endpoint tests
- Mock `IWorkflowStateStore` for session endpoint tests
- Mock `IDocumentReaderFactory` for document endpoint tests

### Integration Tests
- Use `WebApplicationFactory<Program>` for full pipeline testing
- Test error handling and validation
- Test CORS configuration

### Sample Test

```csharp
public class AgentEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public AgentEndpointsTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Chat_WithValidMessage_ReturnsResponse()
    {
        // Arrange
        var request = new ChatRequest { Message = "Hello" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/agent/chat", request);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<ChatResponse>();
        Assert.NotNull(result?.Response);
    }

    [Fact]
    public async Task Chat_WithEmptyMessage_ReturnsBadRequest()
    {
        // Arrange
        var request = new ChatRequest { Message = "" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/agent/chat", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
```

---

## Sample Code

Create `ApiSample.cs` in `samples/AgenTerra.Sample/`:

```csharp
/// <summary>
/// Demonstrates calling the AgenTerra API endpoints programmatically.
/// </summary>
public static class ApiSample
{
    public static async Task RunAsync()
    {
        using var client = new HttpClient { BaseAddress = new Uri("http://localhost:5000") };

        // Chat with agent
        var chatRequest = new { message = "What is 2 + 2?" };
        var chatResponse = await client.PostAsJsonAsync("/api/agent/chat", chatRequest);
        var result = await chatResponse.Content.ReadFromJsonAsync<JsonElement>();
        Console.WriteLine($"Agent: {result.GetProperty("response").GetString()}");

        // Check supported formats
        var formats = await client.GetFromJsonAsync<JsonElement>("/api/documents/supported-formats");
        Console.WriteLine($"Supported formats: {formats}");
    }
}
```

---

## Future Enhancements (Out of Scope for Initial Implementation)

1. **Streaming Responses** - SSE endpoint for real-time token streaming
2. **Authentication** - JWT/API key authentication middleware
3. **Rate Limiting** - Request throttling per client
4. **WebSocket Support** - Bi-directional real-time communication
5. **Persistent Sessions** - Database-backed session storage
6. **OpenTelemetry** - Distributed tracing and metrics

---

## Acceptance Criteria

- [ ] All endpoints return correct status codes and response formats
- [ ] OpenAPI documentation is generated and accessible at `/swagger`
- [ ] CORS is configured for local development (localhost:3000, localhost:5173)
- [ ] Unit tests cover happy path and error scenarios
- [ ] Integration tests verify full request pipeline
- [ ] Sample demonstrates API usage
- [ ] README updated with API startup instructions
