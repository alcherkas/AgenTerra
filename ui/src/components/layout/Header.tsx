import { Bot, Circle } from '../icons/Icons';
import { useChatContext } from '../../context/ChatContext';

export function Header() {
  const { health, info } = useChatContext();

  const statusColor = health?.status === 'healthy'
    ? 'text-green-500'
    : health?.status === 'degraded'
    ? 'text-yellow-500'
    : 'text-red-500';

  const statusText = health?.status === 'healthy'
    ? 'Healthy'
    : health?.status === 'degraded'
    ? 'Degraded'
    : 'Unhealthy';

  return (
    <header className="h-14 border-b border-slate-200 bg-white px-4 flex items-center justify-between">
      <div className="flex items-center gap-2">
        <Bot className="w-6 h-6 text-blue-600" />
        <span className="font-semibold text-lg">AgenTerra</span>
      </div>
      
      <div className="flex items-center gap-4">
        {info?.llmModel && (
          <span className="text-sm bg-slate-100 px-2 py-1 rounded-md text-slate-600">
            {info.llmModel}
          </span>
        )}
        
        {health && (
          <div className="flex items-center gap-1.5">
            <Circle className={`w-2.5 h-2.5 fill-current ${statusColor}`} />
            <span className="text-sm text-slate-600">{statusText}</span>
          </div>
        )}
      </div>
    </header>
  );
}
