import type {
  ChatRequest,
  AgentChatResponse,
  SessionListResponse,
  ConversationHistoryResponse,
  DocumentReadResponse,
  HealthResponse,
  InfoResponse,
  ErrorResponse,
} from './types';

const API_BASE = 'http://localhost:5000/api';

class ApiError extends Error {
  code?: string;
  status?: number;

  constructor(message: string, code?: string, status?: number) {
    super(message);
    this.name = 'ApiError';
    this.code = code;
    this.status = status;
  }
}

async function request<T>(
  endpoint: string,
  options: RequestInit = {}
): Promise<T> {
  const url = `${API_BASE}${endpoint}`;
  
  const response = await fetch(url, {
    ...options,
    headers: {
      'Content-Type': 'application/json',
      ...options.headers,
    },
  });

  if (!response.ok) {
    let errorData: ErrorResponse | null = null;
    try {
      errorData = await response.json();
    } catch {
      // Response might not be JSON
    }
    throw new ApiError(
      errorData?.error || `HTTP error ${response.status}`,
      errorData?.code,
      response.status
    );
  }

  return response.json();
}

// Agent endpoints
export async function sendMessage(
  message: string,
  sessionId?: string,
  systemPrompt?: string
): Promise<AgentChatResponse> {
  const body: ChatRequest = { message, sessionId, systemPrompt };
  return request<AgentChatResponse>('/agent/chat', {
    method: 'POST',
    body: JSON.stringify(body),
  });
}

// Session endpoints
export async function getSessions(): Promise<SessionListResponse> {
  return request<SessionListResponse>('/sessions');
}

export async function getSessionMessages(
  sessionId: string
): Promise<ConversationHistoryResponse> {
  return request<ConversationHistoryResponse>(`/sessions/${sessionId}/messages`);
}

export async function deleteSession(sessionId: string): Promise<void> {
  await request<void>(`/sessions/${sessionId}`, {
    method: 'DELETE',
  });
}

export async function getSessionReasoning(sessionId: string): Promise<unknown> {
  return request<unknown>(`/sessions/${sessionId}/reasoning`);
}

// Document endpoints
export async function uploadDocument(file: File): Promise<DocumentReadResponse> {
  const formData = new FormData();
  formData.append('file', file);

  const url = `${API_BASE}/documents/read`;
  const response = await fetch(url, {
    method: 'POST',
    body: formData,
  });

  if (!response.ok) {
    let errorData: ErrorResponse | null = null;
    try {
      errorData = await response.json();
    } catch {
      // Response might not be JSON
    }
    throw new ApiError(
      errorData?.error || `HTTP error ${response.status}`,
      errorData?.code,
      response.status
    );
  }

  return response.json();
}

export async function getSupportedFormats(): Promise<{ formats: string[] }> {
  return request<{ formats: string[] }>('/documents/formats');
}

// Health endpoints
export async function getHealth(): Promise<HealthResponse> {
  return request<HealthResponse>('/health');
}

export async function getInfo(): Promise<InfoResponse> {
  return request<InfoResponse>('/info');
}

export { ApiError };
