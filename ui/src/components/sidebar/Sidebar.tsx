import { Plus } from '../icons/Icons';
import { useChatContext } from '../../context/ChatContext';
import { SessionItem } from './SessionItem';

export function Sidebar() {
  const { sessions, activeSessionId, startNewChat, selectSession, deleteSession } = useChatContext();

  return (
    <aside className="w-[280px] bg-slate-100 border-r border-slate-200 flex flex-col">
      {/* New Chat Button */}
      <div className="p-3">
        <button
          onClick={startNewChat}
          className="w-full flex items-center justify-center gap-2 bg-blue-600 text-white py-2.5 px-4 rounded-lg hover:bg-blue-700 transition-colors font-medium"
        >
          <Plus className="w-5 h-5" />
          New Chat
        </button>
      </div>

      {/* Divider */}
      <div className="border-t border-slate-200 mx-3" />

      {/* Session List */}
      <div className="flex-1 overflow-y-auto p-2">
        {sessions.length === 0 ? (
          <div className="text-center text-slate-500 text-sm py-8">
            No conversations yet.
            <br />
            Start a new chat!
          </div>
        ) : (
          <div className="space-y-1">
            {sessions.map(session => (
              <SessionItem
                key={session.sessionId}
                session={session}
                isActive={session.sessionId === activeSessionId}
                onSelect={() => selectSession(session.sessionId)}
                onDelete={() => deleteSession(session.sessionId)}
              />
            ))}
          </div>
        )}
      </div>
    </aside>
  );
}
