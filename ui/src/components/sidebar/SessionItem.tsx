import { useState } from 'react';
import { Trash2, MessageSquare } from '../icons/Icons';
import type { SessionSummary } from '../../api/types';

interface SessionItemProps {
  session: SessionSummary;
  isActive: boolean;
  onSelect: () => void;
  onDelete: () => void;
}

function formatRelativeTime(dateString: string): string {
  const date = new Date(dateString);
  const now = new Date();
  const diffMs = now.getTime() - date.getTime();
  const diffMins = Math.floor(diffMs / 60000);
  const diffHours = Math.floor(diffMs / 3600000);
  const diffDays = Math.floor(diffMs / 86400000);

  if (diffMins < 1) return 'Just now';
  if (diffMins < 60) return `${diffMins}m ago`;
  if (diffHours < 24) return `${diffHours}h ago`;
  if (diffDays < 7) return `${diffDays}d ago`;
  return date.toLocaleDateString();
}

export function SessionItem({ session, isActive, onSelect, onDelete }: SessionItemProps) {
  const [isHovered, setIsHovered] = useState(false);

  const title = session.title || 'New conversation';
  const truncatedTitle = title.length > 50 ? title.substring(0, 50) + '...' : title;

  const handleDelete = (e: React.MouseEvent) => {
    e.stopPropagation();
    onDelete();
  };

  return (
    <div
      className={`group p-3 rounded-lg cursor-pointer transition-colors ${
        isActive
          ? 'bg-blue-100 border border-blue-200'
          : 'hover:bg-slate-200 border border-transparent'
      }`}
      onClick={onSelect}
      onMouseEnter={() => setIsHovered(true)}
      onMouseLeave={() => setIsHovered(false)}
    >
      <div className="flex items-start gap-2">
        <MessageSquare className="w-4 h-4 text-slate-500 mt-0.5 flex-shrink-0" />
        <div className="flex-1 min-w-0">
          <div className="font-medium text-sm text-slate-900 truncate">
            {truncatedTitle}
          </div>
          <div className="flex items-center gap-2 text-xs text-slate-500 mt-1">
            <span>{formatRelativeTime(session.updatedAt)}</span>
            <span>·</span>
            <span>{session.messageCount} messages</span>
          </div>
        </div>
        {isHovered && (
          <button
            onClick={handleDelete}
            className="p-1 hover:bg-red-100 rounded text-slate-400 hover:text-red-600 transition-colors"
            title="Delete conversation"
          >
            <Trash2 className="w-4 h-4" />
          </button>
        )}
      </div>
    </div>
  );
}
