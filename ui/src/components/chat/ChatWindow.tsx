import { useEffect, useRef } from 'react';
import { MessageSquare, Sparkles } from '../icons/Icons';
import { useChatContext } from '../../context/ChatContext';
import { ChatMessage } from './ChatMessage';
import { ChatInput } from './ChatInput';

export function ChatWindow() {
  const { messages, reasoningByIndex, isLoading, isSending, error, clearError, sendMessage } = useChatContext();
  const messagesEndRef = useRef<HTMLDivElement>(null);

  // Auto-scroll to bottom on new messages
  useEffect(() => {
    messagesEndRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [messages]);

  const suggestions = [
    'Explain how reasoning works in AgenTerra',
    'Help me analyze a document',
    'What capabilities do you have?',
  ];

  return (
    <div className="flex-1 flex flex-col overflow-hidden bg-white">
      {/* Error Toast */}
      {error && (
        <div className="mx-4 mt-4 p-3 bg-red-50 border border-red-200 rounded-lg flex items-center justify-between">
          <span className="text-red-700 text-sm">{error}</span>
          <button
            onClick={clearError}
            className="text-red-500 hover:text-red-700 text-sm font-medium"
          >
            Dismiss
          </button>
        </div>
      )}

      {/* Messages Container */}
      <div className="flex-1 overflow-y-auto p-4">
        {isLoading ? (
          // Loading skeleton
          <div className="space-y-4">
            {[1, 2, 3].map(i => (
              <div key={i} className="flex gap-3 animate-pulse">
                <div className="w-8 h-8 bg-slate-200 rounded-full" />
                <div className="flex-1">
                  <div className="h-4 bg-slate-200 rounded w-3/4 mb-2" />
                  <div className="h-4 bg-slate-200 rounded w-1/2" />
                </div>
              </div>
            ))}
          </div>
        ) : messages.length === 0 ? (
          // Empty state
          <div className="h-full flex flex-col items-center justify-center text-center">
            <div className="w-16 h-16 bg-blue-100 rounded-full flex items-center justify-center mb-4">
              <MessageSquare className="w-8 h-8 text-blue-600" />
            </div>
            <h2 className="text-xl font-semibold text-slate-900 mb-2">
              How can I help you today?
            </h2>
            <p className="text-slate-500 mb-6 max-w-md">
              I'm an AI assistant with reasoning capabilities. Ask me anything or try one of the suggestions below.
            </p>
            <div className="flex flex-wrap gap-2 justify-center max-w-lg">
              {suggestions.map((suggestion, i) => (
                <button
                  key={i}
                  onClick={() => sendMessage(suggestion)}
                  className="flex items-center gap-2 px-4 py-2 bg-slate-100 hover:bg-slate-200 rounded-full text-sm text-slate-700 transition-colors"
                >
                  <Sparkles className="w-4 h-4" />
                  {suggestion}
                </button>
              ))}
            </div>
          </div>
        ) : (
          // Message list
          <div className="space-y-4 max-w-3xl mx-auto">
            {messages.map((message, index) => (
              <ChatMessage
                key={index}
                message={message}
                reasoning={reasoningByIndex.get(index)}
                isLatest={index === messages.length - 1}
              />
            ))}
            {isSending && (
              <div className="flex gap-3">
                <div className="w-8 h-8 bg-slate-200 rounded-full flex items-center justify-center">
                  <div className="w-2 h-2 bg-slate-400 rounded-full animate-pulse" />
                </div>
                <div className="bg-slate-100 rounded-lg px-4 py-3">
                  <div className="flex gap-1">
                    <div className="w-2 h-2 bg-slate-400 rounded-full animate-bounce" style={{ animationDelay: '0ms' }} />
                    <div className="w-2 h-2 bg-slate-400 rounded-full animate-bounce" style={{ animationDelay: '150ms' }} />
                    <div className="w-2 h-2 bg-slate-400 rounded-full animate-bounce" style={{ animationDelay: '300ms' }} />
                  </div>
                </div>
              </div>
            )}
            <div ref={messagesEndRef} />
          </div>
        )}
      </div>

      {/* Chat Input */}
      <ChatInput onSend={sendMessage} disabled={isSending} />
    </div>
  );
}
