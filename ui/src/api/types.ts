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
