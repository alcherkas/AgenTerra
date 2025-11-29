# UI API Requirements Specification

> **Status: P0 (MVP) COMPLETED** ✅
> 
> Implemented: 2025-11-29

This document specifies the API additions required before building the AgenTerra UI.

## Current State

### Existing Endpoints
| Endpoint | Method | Description |
|----------|--------|-------------|
| `/api/agent/chat` | POST | Send message, receive response |
| `/api/sessions/{sessionId}` | GET | Get session state |
| `/api/sessions/{sessionId}` | DELETE | Delete a session |
| `/api/sessions/{sessionId}/reasoning` | GET | Get reasoning history |
| `/api/documents/read` | POST | Upload and parse document |
| `/api/documents/formats` | GET | List supported formats |
| `/api/health` | GET | Health check |
| `/api/info` | GET | API configuration info |

### Existing Core Methods (Not Exposed)
- `AgenTerraAgent.GetConversationHistoryAsync()` - returns `IReadOnlyList<ChatMessage>`
- `AgenTerraAgent.ChatStreamAsync()` - returns `IAsyncEnumerable<AgentRunResponseUpdate>`
- `IWorkflowStateStore.GetAllSessionIdsAsync()` - returns `IReadOnlyList<string>`

---

## Required API Additions

### 1. List All Sessions
**Priority:** P0 (Required for MVP)

**Endpoint:** `GET /api/sessions`

**Purpose:** Allow UI to display a session list/sidebar for users to select or resume conversations.

**Response Model:**
```csharp
public record SessionListResponse
{
    public required IReadOnlyList<SessionSummary> Sessions { get; init; }
}

public record SessionSummary
{
    public required string SessionId { get; init; }
    public required DateTime CreatedAt { get; init; }
    public required DateTime UpdatedAt { get; init; }
    public string? Title { get; init; }  // Optional: first user message or custom name
    public int MessageCount { get; init; }
}
```

**Implementation Notes:**
- Uses existing `IWorkflowStateStore.GetAllSessionIdsAsync()`
- For each session ID, fetch session details via `GetSessionAsync()`
- Consider pagination for large session counts (optional for MVP)

---

### 2. Get Conversation History
**Priority:** P0 (Required for MVP)

**Endpoint:** `GET /api/sessions/{sessionId}/messages`

**Purpose:** Retrieve chat history when user opens/resumes a session. Essential for page refresh handling.

**Response Model:**
```csharp
public record ConversationHistoryResponse
{
    public required string SessionId { get; init; }
    public required IReadOnlyList<ChatMessageResponse> Messages { get; init; }
}

public record ChatMessageResponse
{
    public required string Role { get; init; }  // "user", "assistant", "system"
    public required string Content { get; init; }
    public string? AuthorName { get; init; }
    public DateTime? Timestamp { get; init; }
}
```

**Implementation Notes:**
- Requires creating agent instance for session, then calling `GetConversationHistoryAsync()`
- Maps `ChatMessage` from Microsoft.Extensions.AI to response model
- Return 404 if session doesn't exist

---

### 3. Streaming Chat (SSE)
**Priority:** P1 (Important for UX, can defer)

**Endpoint:** `POST /api/agent/chat/stream`

**Purpose:** Stream responses token-by-token for better perceived performance.

**Request:** Same as existing `ChatRequest`

**Response:** Server-Sent Events (SSE) stream

**Event Format:**
```
event: token
data: {"content": "Hello"}

event: token
data: {"content": " world"}

event: reasoning
data: {"type": "think", "title": "...", "content": "..."}

event: done
data: {"sessionId": "...", "toolsUsed": ["think"]}

event: error
data: {"error": "...", "code": "..."}
```

**Implementation Notes:**
- Uses existing `AgenTerraAgent.ChatStreamAsync()` 
- Set response headers: `Content-Type: text/event-stream`, `Cache-Control: no-cache`
- Handle cancellation when client disconnects

---

### 4. Update Session Metadata
**Priority:** P2 (Nice to have)

**Endpoint:** `PATCH /api/sessions/{sessionId}`

**Purpose:** Allow users to rename/title their sessions.

**Request Model:**
```csharp
public record UpdateSessionRequest
{
    public string? Title { get; init; }
}
```

**Response:** Updated `SessionResponse`

**Implementation Notes:**
- Store title in session state with key like `session:title`
- Consider auto-generating title from first user message if not set

---

## Implementation Plan

### Phase 1: MVP API (P0)
1. **Add `SessionListResponse` and `SessionSummary` models** to `Models/`
2. **Add `ConversationHistoryResponse` and `ChatMessageResponse` models** to `Models/`
3. **Extend `SessionEndpoints.cs`:**
   - Add `GET /api/sessions` - list all sessions
   - Add `GET /api/sessions/{sessionId}/messages` - get conversation history
4. **Add tests** for new endpoints

### Phase 2: Enhanced UX (P1)
5. **Add streaming endpoint** to `AgentEndpoints.cs`
6. **Add SSE helpers** for proper event formatting
7. **Add streaming tests**

### Phase 3: Polish (P2)
8. **Add session metadata update** endpoint
9. **Consider auto-title generation** from first message

---

## API Contract Summary (MVP)

After implementation, the full MVP API will be:

| Endpoint | Method | Description |
|----------|--------|-------------|
| `/api/agent/chat` | POST | Send message, receive response |
| `/api/sessions` | GET | **NEW:** List all sessions |
| `/api/sessions/{sessionId}` | GET | Get session state |
| `/api/sessions/{sessionId}` | DELETE | Delete a session |
| `/api/sessions/{sessionId}/messages` | GET | **NEW:** Get conversation history |
| `/api/sessions/{sessionId}/reasoning` | GET | Get reasoning history |
| `/api/documents/read` | POST | Upload and parse document |
| `/api/documents/formats` | GET | List supported formats |
| `/api/health` | GET | Health check |
| `/api/info` | GET | API configuration info |

---

## UI Considerations

### Minimum UI Features Enabled by MVP API
- Chat interface with message input
- Display assistant responses with reasoning steps
- Session list sidebar
- Resume previous conversations
- Page refresh without losing context
- Document upload for knowledge

### Deferred Until Streaming
- Real-time token streaming
- Typing indicators
- Progressive response rendering

---

## Files to Modify

1. `src/AgenTerra.Api/Models/SessionResponse.cs` - Add new response models
2. `src/AgenTerra.Api/Endpoints/SessionEndpoints.cs` - Add new endpoints
3. `tests/AgenTerra.Api.Tests/SessionEndpointsTests.cs` - Add tests

## Estimated Effort
- **P0 (MVP):** ~2-3 hours
- **P1 (Streaming):** ~2-3 hours  
- **P2 (Metadata):** ~1 hour
