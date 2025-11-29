import { createContext, useContext, useState, useCallback, useEffect, type ReactNode } from 'react';
import type {
  SessionSummary,
  ChatMessage,
  ReasoningStep,
  HealthResponse,
  InfoResponse,
} from '../api/types';
import * as api from '../api/client';

interface ChatContextValue {
  // State
  sessions: SessionSummary[];
  activeSessionId: string | null;
  messages: ChatMessage[];
  reasoningByIndex: Map<number, ReasoningStep[]>;
  isLoading: boolean;
  isSending: boolean;
  error: string | null;
  health: HealthResponse | null;
  info: InfoResponse | null;

  // Actions
  loadSessions: () => Promise<void>;
  selectSession: (sessionId: string) => Promise<void>;
  startNewChat: () => void;
  sendMessage: (content: string) => Promise<void>;
  deleteSession: (sessionId: string) => Promise<void>;
  clearError: () => void;
}

const ChatContext = createContext<ChatContextValue | null>(null);

export function useChatContext(): ChatContextValue {
  const context = useContext(ChatContext);
  if (!context) {
    throw new Error('useChatContext must be used within a ChatProvider');
  }
  return context;
}

interface ChatProviderProps {
  children: ReactNode;
}

export function ChatProvider({ children }: ChatProviderProps) {
  const [sessions, setSessions] = useState<SessionSummary[]>([]);
  const [activeSessionId, setActiveSessionId] = useState<string | null>(null);
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [reasoningByIndex, setReasoningByIndex] = useState<Map<number, ReasoningStep[]>>(new Map());
  const [isLoading, setIsLoading] = useState(false);
  const [isSending, setIsSending] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [health, setHealth] = useState<HealthResponse | null>(null);
  const [info, setInfo] = useState<InfoResponse | null>(null);

  const clearError = useCallback(() => {
    setError(null);
  }, []);

  const loadSessions = useCallback(async () => {
    try {
      const response = await api.getSessions();
      setSessions(response.sessions.sort((a, b) => 
        new Date(b.updatedAt).getTime() - new Date(a.updatedAt).getTime()
      ));
    } catch (err) {
      console.error('Failed to load sessions:', err);
      setError('Failed to load sessions');
    }
  }, []);

  const selectSession = useCallback(async (sessionId: string) => {
    setIsLoading(true);
    setError(null);
    try {
      const response = await api.getSessionMessages(sessionId);
      setMessages(response.messages);
      setActiveSessionId(sessionId);
      setReasoningByIndex(new Map());
    } catch (err) {
      console.error('Failed to load session:', err);
      setError('Failed to load conversation history');
    } finally {
      setIsLoading(false);
    }
  }, []);

  const startNewChat = useCallback(() => {
    setActiveSessionId(null);
    setMessages([]);
    setReasoningByIndex(new Map());
    setError(null);
  }, []);

  const sendMessage = useCallback(async (content: string) => {
    if (!content.trim()) return;

    setIsSending(true);
    setError(null);

    // Optimistically add user message
    const userMessage: ChatMessage = { role: 'user', content };
    setMessages(prev => [...prev, userMessage]);

    try {
      const response = await api.sendMessage(content, activeSessionId ?? undefined);
      
      // Add assistant message
      const assistantMessage: ChatMessage = { role: 'assistant', content: response.response };
      setMessages(prev => [...prev, assistantMessage]);

      // Store reasoning steps if present
      if (response.reasoningSteps && response.reasoningSteps.length > 0) {
        setReasoningByIndex(prev => {
          const newMap = new Map(prev);
          // Store reasoning at the index of the assistant message (current messages + 1 for user + 1 for assistant - 1 for 0-index)
          const assistantIndex = messages.length + 1;
          newMap.set(assistantIndex, response.reasoningSteps!);
          return newMap;
        });
      }

      // Update session ID if this was a new chat
      if (!activeSessionId && response.sessionId) {
        setActiveSessionId(response.sessionId);
      }

      // Refresh sessions list
      await loadSessions();
    } catch (err) {
      console.error('Failed to send message:', err);
      setError('Failed to send message. Please try again.');
      // Remove optimistic user message on error
      setMessages(prev => prev.slice(0, -1));
    } finally {
      setIsSending(false);
    }
  }, [activeSessionId, messages.length, loadSessions]);

  const deleteSessionHandler = useCallback(async (sessionId: string) => {
    try {
      await api.deleteSession(sessionId);
      setSessions(prev => prev.filter(s => s.sessionId !== sessionId));
      
      // If we deleted the active session, start a new chat
      if (activeSessionId === sessionId) {
        startNewChat();
      }
    } catch (err) {
      console.error('Failed to delete session:', err);
      setError('Failed to delete session');
    }
  }, [activeSessionId, startNewChat]);

  // Initial load
  useEffect(() => {
    const initialize = async () => {
      setIsLoading(true);
      try {
        const [healthRes, infoRes] = await Promise.all([
          api.getHealth().catch(() => null),
          api.getInfo().catch(() => null),
        ]);
        setHealth(healthRes);
        setInfo(infoRes);
        await loadSessions();
      } catch (err) {
        console.error('Failed to initialize:', err);
        setError('Failed to connect to the server');
      } finally {
        setIsLoading(false);
      }
    };

    initialize();
  }, [loadSessions]);

  const value: ChatContextValue = {
    sessions,
    activeSessionId,
    messages,
    reasoningByIndex,
    isLoading,
    isSending,
    error,
    health,
    info,
    loadSessions,
    selectSession,
    startNewChat,
    sendMessage,
    deleteSession: deleteSessionHandler,
    clearError,
  };

  return (
    <ChatContext.Provider value={value}>
      {children}
    </ChatContext.Provider>
  );
}
