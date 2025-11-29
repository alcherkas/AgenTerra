# AgenTerra React UI Specification

> **Status:** Ready for Implementation
> 
> **Created:** 2025-11-29

## Overview

A React-based chat UI for AgenTerra that enables users to interact with an AI agent featuring reasoning capabilities, session management, and document upload.

## Tech Stack

| Component | Choice | Rationale |
|-----------|--------|-----------|
| Framework | React 18+ with Vite | Fast dev server, pre-configured CORS on port 5173 |
| Language | TypeScript | Type safety with API contracts |
| Styling | Tailwind CSS | Rapid UI development |
| State | React Context + useState | Simple, sufficient for MVP |
| HTTP Client | fetch API | No additional dependencies |
| Icons | Lucide React | Lightweight, MIT licensed |

## Project Structure

```
ui/
├── src/
│   ├── api/
│   │   ├── client.ts           # API client with fetch wrapper
│   │   └── types.ts            # TypeScript interfaces
│   ├── components/
│   │   ├── chat/
│   │   │   ├── ChatInput.tsx       # Message input with send button
│   │   │   ├── ChatMessage.tsx     # Single message bubble
│   │   │   ├── ChatWindow.tsx      # Message list container
│   │   │   └── ReasoningPanel.tsx  # Expandable reasoning steps
│   │   ├── sidebar/
│   │   │   ├── Sidebar.tsx         # Session list container
│   │   │   ├── SessionItem.tsx     # Single session row
│   │   │   └── NewChatButton.tsx   # Create new session
│   │   ├── upload/
│   │   │   └── DocumentUpload.tsx  # File upload component
│   │   └── layout/
│   │       ├── Header.tsx          # Top bar with status
│   │       └── Layout.tsx          # Main layout wrapper
│   ├── context/
│   │   └── ChatContext.tsx     # Session & message state
│   ├── hooks/
│   │   ├── useChat.ts          # Chat operations hook
│   │   └── useSessions.ts      # Session operations hook
│   ├── App.tsx
│   ├── main.tsx
│   └── index.css               # Tailwind imports
├── package.json
├── tsconfig.json
├── vite.config.ts
└── tailwind.config.js
```

---

## API Integration

### Base Configuration

```typescript
const API_BASE = 'http://localhost:5000/api';
```

### Endpoints Used

| Endpoint | Method | Purpose |
|----------|--------|---------|
| `/agent/chat` | POST | Send message, receive response |
| `/sessions` | GET | List all sessions |
| `/sessions/{id}/messages` | GET | Get conversation history |
| `/sessions/{id}` | DELETE | Delete session |
| `/sessions/{id}/reasoning` | GET | Get reasoning history |
| `/documents/read` | POST | Upload document |
| `/documents/formats` | GET | Get supported formats |
| `/health` | GET | Health check |
| `/info` | GET | API info |

---

## TypeScript Interfaces

```typescript
// src/api/types.ts

// === Requests ===
export interface ChatRequest {
  message: string;
  sessionId?: string;
  systemPrompt?: string;
}

// === Responses ===
export interface AgentChatResponse {
  response: string;
  sessionId: string;
  reasoningSteps?: ReasoningStep[];
  toolsUsed?: string[];
}

export interface ReasoningStep {
  type: 'think' | 'analyze';
  title: string;
  content: string;
  confidence: number;
  timestamp: string;
}

export interface SessionListResponse {
  sessions: SessionSummary[];
}

export interface SessionSummary {
  sessionId: string;
  createdAt: string;
  updatedAt: string;
  title?: string;
  messageCount: number;
}

export interface ConversationHistoryResponse {
  sessionId: string;
  messages: ChatMessage[];
}

export interface ChatMessage {
  role: 'user' | 'assistant' | 'system' | 'tool';
  content: string;
  authorName?: string;
}

export interface DocumentReadResponse {
  fileName: string;
  text: string;
  characterCount: number;
  pageCount?: number;
}

export interface HealthResponse {
  status: 'healthy' | 'degraded' | 'unhealthy';
  timestamp: string;
  version: string;
}

export interface InfoResponse {
  name: string;
  version: string;
  llmProvider?: string;
  llmModel?: string;
}

export interface ErrorResponse {
  error: string;
  code?: string;
}
```

---

## Layout Design

```
┌─────────────────────────────────────────────────────────┐
│ Header                                        [Status]  │
├──────────────┬──────────────────────────────────────────┤
│              │                                          │
│   Sidebar    │              ChatWindow                  │
│   (280px)    │                                          │
│              │  ┌────────────────────────────────────┐  │
│  [+ New]     │  │                                    │  │
│              │  │  Messages...                       │  │
│  ──────────  │  │                                    │  │
│              │  │  [User message]                    │  │
│  Session 1   │  │                                    │  │
│  Session 2   │  │  [Assistant message]               │  │
│  Session 3   │  │    └─ [Reasoning Panel]            │  │
│              │  │                                    │  │
│              │  └────────────────────────────────────┘  │
│              │                                          │
│              │  ┌────────────────────────────────────┐  │
│              │  │ [📎] Type a message...      [Send] │  │
│              │  └────────────────────────────────────┘  │
└──────────────┴──────────────────────────────────────────┘
```

### Dimensions
- Sidebar: 280px fixed width
- Header: 56px height
- Chat input: 80px height (auto-expands to 160px max)
- Main content: fills remaining space

---

## Components Specification

### 1. Layout (`Layout.tsx`)

**Props:** `children: ReactNode`

**Behavior:**
- Flex container with sidebar and main content
- Responsive: sidebar collapses to hamburger menu on mobile (<768px)

---

### 2. Sidebar (`Sidebar.tsx`)

**State:**
- `sessions: SessionSummary[]`
- `activeSessionId: string | null`
- `isLoading: boolean`

**Features:**
- "New Chat" button at top (prominent, primary color)
- Divider line
- Session list sorted by `updatedAt` descending
- Each session shows:
  - Title (first user message, truncated to 50 chars) or "New conversation"
  - Relative time (e.g., "2 hours ago")
- Click session → load conversation
- Hover → show delete button (trash icon)
- Active session → highlighted background

---

### 3. SessionItem (`SessionItem.tsx`)

**Props:**
```typescript
interface SessionItemProps {
  session: SessionSummary;
  isActive: boolean;
  onSelect: () => void;
  onDelete: () => void;
}
```

**Layout:**
```
┌────────────────────────────────┐
│ Title or "New conversation"    │ ← Bold, truncate with ellipsis
│ 2 hours ago · 5 messages    [🗑]│ ← Muted text, delete on hover
└────────────────────────────────┘
```

---

### 4. ChatWindow (`ChatWindow.tsx`)

**State:**
- `messages: ChatMessage[]`
- `reasoningByIndex: Map<number, ReasoningStep[]>`

**Features:**
- Scrollable container with `overflow-y: auto`
- Auto-scroll to bottom on new messages
- Loading skeleton while fetching history
- Empty state: "Start a conversation" with suggestions

---

### 5. ChatMessage (`ChatMessage.tsx`)

**Props:**
```typescript
interface ChatMessageProps {
  message: ChatMessage;
  reasoning?: ReasoningStep[];
  isLatest?: boolean;
}
```

**User Message:**
```
                              ┌─────────────────────┐
                              │ Message content     │ ← Blue background
                              │ with word wrap      │    White text
                              └─────────────────────┘
```

**Assistant Message:**
```
┌─────────────────────────────────┐
│ Message content with markdown   │ ← Gray background
│ support for **bold**, `code`,   │    Dark text
│ and code blocks                 │
│                                 │
│ [▼ Show reasoning (2 steps)]    │ ← Only if reasoning present
└─────────────────────────────────┘
```

---

### 6. ReasoningPanel (`ReasoningPanel.tsx`)

**Props:**
```typescript
interface ReasoningPanelProps {
  steps: ReasoningStep[];
  defaultExpanded?: boolean;
}
```

**Collapsed:**
```
[▶ Show reasoning (2 steps)]
```

**Expanded:**
```
[▼ Hide reasoning]
┌─────────────────────────────────┐
│ 🧠 Think: Initial Analysis      │
│ ████████░░ 80%                  │ ← Confidence bar
│ ─────────────────────────────── │
│ Thinking through the problem... │ ← Content (collapsed by default)
│ [Show more]                     │
├─────────────────────────────────┤
│ 📊 Analyze: Breaking down...    │
│ █████████░ 90%                  │
│ ─────────────────────────────── │
│ Let me analyze this step by... │
│ [Show more]                     │
└─────────────────────────────────┘
```

**Icons:**
- Think: 🧠 (or Brain icon from Lucide)
- Analyze: 📊 (or BarChart icon from Lucide)

---

### 7. ChatInput (`ChatInput.tsx`)

**State:**
- `message: string`
- `isSubmitting: boolean`

**Props:**
```typescript
interface ChatInputProps {
  onSend: (message: string) => Promise<void>;
  disabled?: boolean;
}
```

**Features:**
- Textarea with auto-resize (1-5 lines)
- Placeholder: "Type a message..."
- Submit on Enter (Shift+Enter for newline)
- Send button disabled when empty or submitting
- Optional: Document upload button (📎)

**Layout:**
```
┌────────────────────────────────────────────────────┐
│ [📎] │ Type a message...                    │ [➤] │
└──────┴──────────────────────────────────────┴──────┘
```

---

### 8. DocumentUpload (`DocumentUpload.tsx`)

**State:**
- `isDragging: boolean`
- `isUploading: boolean`
- `uploadedDoc: DocumentReadResponse | null`

**Features:**
- Click 📎 button to open file picker
- Drag-and-drop zone appears on drag over chat input
- Accept: `.txt`, `.md`, `.markdown`, `.pdf`
- Show upload progress
- After upload: show preview card with filename & character count
- Click preview to insert document reference into message

---

### 9. Header (`Header.tsx`)

**Features:**
- App title: "AgenTerra"
- Status indicator (green dot = healthy, yellow = degraded, red = unhealthy)
- Optional: LLM provider badge (e.g., "GPT-4o-mini")

**Layout:**
```
┌────────────────────────────────────────────────────┐
│ 🤖 AgenTerra              [●] GPT-4o-mini │ Healthy │
└────────────────────────────────────────────────────┘
```

---

## State Management

### ChatContext

```typescript
interface ChatContextValue {
  // State
  sessions: SessionSummary[];
  activeSessionId: string | null;
  messages: ChatMessage[];
  reasoningByIndex: Map<number, ReasoningStep[]>;
  isLoading: boolean;
  isSending: boolean;
  error: string | null;
  
  // Actions
  loadSessions: () => Promise<void>;
  selectSession: (sessionId: string) => Promise<void>;
  startNewChat: () => void;
  sendMessage: (content: string) => Promise<void>;
  deleteSession: (sessionId: string) => Promise<void>;
  clearError: () => void;
}
```

### Data Flow

1. **App Initialization:**
   ```
   Mount → loadSessions() → GET /api/sessions → setSessions()
         → getHealth() → GET /api/health → setStatus()
   ```

2. **Select Session:**
   ```
   Click session → selectSession(id)
                 → GET /api/sessions/{id}/messages
                 → setMessages() + setActiveSessionId()
   ```

3. **Send Message:**
   ```
   Submit → setIsSending(true)
          → Add user message to local state (optimistic)
          → POST /api/agent/chat { message, sessionId }
          → On success: Add assistant message, store reasoning
          → setIsSending(false)
          → loadSessions() (to update sidebar)
   ```

4. **New Chat:**
   ```
   Click "New Chat" → setActiveSessionId(null)
                    → setMessages([])
   First message creates session (API returns new sessionId)
   ```

---

## UI States

### Loading States

| State | UI |
|-------|-----|
| Initial load | Skeleton sidebar, empty chat with spinner |
| Loading session | Skeleton message bubbles |
| Sending message | Pulsing dot in chat, disabled input |
| Uploading document | Progress bar in upload zone |

### Empty States

| State | Message |
|-------|---------|
| No sessions | "No conversations yet. Start a new chat!" |
| New chat | "How can I help you today?" + suggestion chips |

### Error States

| Error | UI |
|-------|-----|
| Network error | Toast: "Connection error. Retrying..." |
| API error | Toast: "Something went wrong. Please try again." |
| Session not found | Redirect to new chat + toast |

---

## Styling

### Color Palette (Tailwind)

```javascript
// tailwind.config.js
module.exports = {
  theme: {
    extend: {
      colors: {
        // Using Tailwind defaults
        // Primary: blue-500, blue-600
        // Background: slate-50, white
        // Text: slate-900, slate-600
        // Borders: slate-200
      }
    }
  }
}
```

### Component Styles

| Component | Background | Text | Border |
|-----------|------------|------|--------|
| Sidebar | `slate-100` | `slate-900` | `slate-200` |
| User message | `blue-500` | `white` | none |
| Assistant message | `slate-100` | `slate-900` | none |
| Reasoning panel | `slate-50` | `slate-700` | `slate-200` |
| Think badge | `purple-100` | `purple-700` | none |
| Analyze badge | `amber-100` | `amber-700` | none |
| Input | `white` | `slate-900` | `slate-300` |

### Spacing

- Container padding: `p-4` (16px)
- Message gap: `space-y-4` (16px)
- Component gap: `gap-2` (8px)
- Border radius: `rounded-lg` (8px) for messages, `rounded-xl` (12px) for containers

---

## Implementation Plan

### Phase 1: Project Setup & Core Chat
**Estimated: 3-4 hours**

1. Initialize Vite + React + TypeScript project
2. Install and configure Tailwind CSS
3. Create API client (`api/client.ts`, `api/types.ts`)
4. Create Layout component
5. Create ChatWindow + ChatMessage (basic)
6. Create ChatInput with send functionality
7. Wire up to API

**Deliverable:** Working chat that can send/receive messages

### Phase 2: Session Management
**Estimated: 2-3 hours**

8. Create Sidebar + SessionItem
9. Implement session list loading
10. Implement session selection (load history)
11. Implement "New Chat" functionality
12. Implement session deletion

**Deliverable:** Full session management

### Phase 3: Reasoning Display
**Estimated: 1-2 hours**

13. Create ReasoningPanel component
14. Add collapsible/expandable behavior
15. Add confidence visualization
16. Wire reasoning steps from chat response

**Deliverable:** Reasoning steps visible in chat

### Phase 4: Document Upload
**Estimated: 1-2 hours**

17. Create DocumentUpload component
18. Implement file selection and drag-drop
19. Wire to document upload API
20. Show upload preview

**Deliverable:** Document upload working

### Phase 5: Polish
**Estimated: 2-3 hours**

21. Add loading skeletons
22. Add empty states
23. Add error handling with toasts
24. Add keyboard shortcuts
25. Mobile responsive adjustments

**Deliverable:** Production-ready UI

---

## Setup Commands

```bash
# Navigate to project
cd /path/to/AgenTerra

# Create Vite project
npm create vite@latest ui -- --template react-ts

# Enter UI directory
cd ui

# Install dependencies
npm install lucide-react

# Install Tailwind
npm install -D tailwindcss postcss autoprefixer
npx tailwindcss init -p

# Start development
npm run dev
# → http://localhost:5173

# In another terminal, start API
cd ../src/AgenTerra.Api
OPENAI_API_KEY=your-key dotnet run
# → http://localhost:5000
```

---

## Acceptance Criteria

### MVP (Phases 1-2)
- [ ] User can send a message and see the response
- [ ] User can start a new conversation
- [ ] User can see list of past sessions
- [ ] User can switch between sessions
- [ ] User can delete a session
- [ ] Chat history persists across page refresh

### Full Release (Phases 3-5)
- [ ] User can view reasoning steps for any response
- [ ] User can upload documents (.txt, .md, .pdf)
- [ ] Loading states provide visual feedback
- [ ] Errors are displayed with actionable messages
- [ ] UI works on mobile devices

---

## File Checklist

| File | Priority | Status |
|------|----------|--------|
| `ui/package.json` | P0 | ⬜ |
| `ui/vite.config.ts` | P0 | ⬜ |
| `ui/tailwind.config.js` | P0 | ⬜ |
| `ui/src/api/types.ts` | P0 | ⬜ |
| `ui/src/api/client.ts` | P0 | ⬜ |
| `ui/src/context/ChatContext.tsx` | P0 | ⬜ |
| `ui/src/components/layout/Layout.tsx` | P0 | ⬜ |
| `ui/src/components/chat/ChatWindow.tsx` | P0 | ⬜ |
| `ui/src/components/chat/ChatMessage.tsx` | P0 | ⬜ |
| `ui/src/components/chat/ChatInput.tsx` | P0 | ⬜ |
| `ui/src/components/sidebar/Sidebar.tsx` | P1 | ⬜ |
| `ui/src/components/sidebar/SessionItem.tsx` | P1 | ⬜ |
| `ui/src/components/chat/ReasoningPanel.tsx` | P2 | ⬜ |
| `ui/src/components/upload/DocumentUpload.tsx` | P3 | ⬜ |
| `ui/src/components/layout/Header.tsx` | P1 | ⬜ |
| `ui/src/App.tsx` | P0 | ⬜ |
| `ui/src/main.tsx` | P0 | ⬜ |
| `ui/src/index.css` | P0 | ⬜ |

---

## Total Estimated Effort

| Phase | Hours |
|-------|-------|
| Phase 1: Core Chat | 3-4 |
| Phase 2: Sessions | 2-3 |
| Phase 3: Reasoning | 1-2 |
| Phase 4: Documents | 1-2 |
| Phase 5: Polish | 2-3 |
| **Total** | **9-14** |
