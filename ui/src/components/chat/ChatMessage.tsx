import { User, Bot } from '../icons/Icons';
import type { ChatMessage as ChatMessageType, ReasoningStep } from '../../api/types';
import { ReasoningPanel } from './ReasoningPanel';

interface ChatMessageProps {
  message: ChatMessageType;
  reasoning?: ReasoningStep[];
  isLatest?: boolean;
}

export function ChatMessage({ message, reasoning, isLatest }: ChatMessageProps) {
  const isUser = message.role === 'user';
  const isAssistant = message.role === 'assistant';

  if (message.role === 'system' || message.role === 'tool') {
    // Don't render system or tool messages
    return null;
  }

  return (
    <div className={`flex gap-3 ${isUser ? 'justify-end' : 'justify-start'}`}>
      {!isUser && (
        <div className="w-8 h-8 bg-blue-100 rounded-full flex items-center justify-center flex-shrink-0">
          <Bot className="w-5 h-5 text-blue-600" />
        </div>
      )}
      
      <div className={`max-w-[80%] ${isUser ? 'order-1' : ''}`}>
        <div
          className={`rounded-lg px-4 py-3 ${
            isUser
              ? 'bg-blue-500 text-white'
              : 'bg-slate-100 text-slate-900'
          }`}
        >
          <div className="whitespace-pre-wrap break-words">
            {formatMessage(message.content)}
          </div>
        </div>
        
        {isAssistant && reasoning && reasoning.length > 0 && (
          <div className="mt-2">
            <ReasoningPanel steps={reasoning} defaultExpanded={isLatest} />
          </div>
        )}
      </div>

      {isUser && (
        <div className="w-8 h-8 bg-blue-500 rounded-full flex items-center justify-center flex-shrink-0">
          <User className="w-5 h-5 text-white" />
        </div>
      )}
    </div>
  );
}

function formatMessage(content: string): React.ReactNode {
  // Basic markdown-like formatting for code blocks
  const parts: React.ReactNode[] = [];
  let key = 0;

  // Handle code blocks
  const codeBlockRegex = /```(\w*)\n?([\s\S]*?)```/g;
  const codeBlocks: { index: number; length: number; element: React.ReactNode }[] = [];
  
  let match;
  while ((match = codeBlockRegex.exec(content)) !== null) {
    codeBlocks.push({
      index: match.index,
      length: match[0].length,
      element: (
        <pre key={key++} className="bg-slate-800 text-slate-100 rounded-lg p-4 my-2 overflow-x-auto">
          <code className="text-sm font-mono">{match[2]}</code>
        </pre>
      ),
    });
  }

  if (codeBlocks.length === 0) {
    return content;
  }

  let lastIndex = 0;
  for (const block of codeBlocks) {
    if (block.index > lastIndex) {
      parts.push(content.slice(lastIndex, block.index));
    }
    parts.push(block.element);
    lastIndex = block.index + block.length;
  }
  if (lastIndex < content.length) {
    parts.push(content.slice(lastIndex));
  }

  return parts;
}
