import { useState } from 'react';
import { ChevronDown, ChevronRight, Brain, BarChart2 } from '../icons/Icons';
import type { ReasoningStep } from '../../api/types';

interface ReasoningPanelProps {
  steps: ReasoningStep[];
  defaultExpanded?: boolean;
}

export function ReasoningPanel({ steps, defaultExpanded = false }: ReasoningPanelProps) {
  const [isExpanded, setIsExpanded] = useState(defaultExpanded);
  const [expandedSteps, setExpandedSteps] = useState<Set<number>>(new Set());

  const toggleStep = (index: number) => {
    setExpandedSteps(prev => {
      const next = new Set(prev);
      if (next.has(index)) {
        next.delete(index);
      } else {
        next.add(index);
      }
      return next;
    });
  };

  const getStepIcon = (type: ReasoningStep['type']) => {
    switch (type) {
      case 'think':
        return <Brain className="w-4 h-4" />;
      case 'analyze':
        return <BarChart2 className="w-4 h-4" />;
      default:
        return <Brain className="w-4 h-4" />;
    }
  };

  const getStepStyles = (type: ReasoningStep['type']) => {
    switch (type) {
      case 'think':
        return {
          badge: 'bg-purple-100 text-purple-700',
          bar: 'bg-purple-500',
        };
      case 'analyze':
        return {
          badge: 'bg-amber-100 text-amber-700',
          bar: 'bg-amber-500',
        };
      default:
        return {
          badge: 'bg-slate-100 text-slate-700',
          bar: 'bg-slate-500',
        };
    }
  };

  return (
    <div className="border border-slate-200 rounded-lg bg-slate-50">
      <button
        onClick={() => setIsExpanded(!isExpanded)}
        className="w-full flex items-center gap-2 px-3 py-2 text-sm text-slate-600 hover:text-slate-900 transition-colors"
      >
        {isExpanded ? (
          <ChevronDown className="w-4 h-4" />
        ) : (
          <ChevronRight className="w-4 h-4" />
        )}
        <span>
          {isExpanded ? 'Hide' : 'Show'} reasoning ({steps.length} step{steps.length !== 1 ? 's' : ''})
        </span>
      </button>

      {isExpanded && (
        <div className="border-t border-slate-200">
          {steps.map((step, index) => {
            const styles = getStepStyles(step.type);
            const isStepExpanded = expandedSteps.has(index);
            const contentPreview = step.content.length > 150
              ? step.content.slice(0, 150) + '...'
              : step.content;

            return (
              <div
                key={index}
                className={`p-3 ${index > 0 ? 'border-t border-slate-200' : ''}`}
              >
                <div className="flex items-center gap-2 mb-2">
                  <span className={`flex items-center gap-1.5 px-2 py-0.5 rounded-full text-xs font-medium ${styles.badge}`}>
                    {getStepIcon(step.type)}
                    {step.type.charAt(0).toUpperCase() + step.type.slice(1)}
                  </span>
                  <span className="text-sm font-medium text-slate-700">{step.title}</span>
                </div>

                {/* Confidence bar */}
                <div className="flex items-center gap-2 mb-2">
                  <div className="flex-1 h-1.5 bg-slate-200 rounded-full overflow-hidden">
                    <div
                      className={`h-full ${styles.bar} transition-all`}
                      style={{ width: `${step.confidence * 100}%` }}
                    />
                  </div>
                  <span className="text-xs text-slate-500">
                    {Math.round(step.confidence * 100)}%
                  </span>
                </div>

                {/* Content */}
                <div className="text-sm text-slate-600">
                  {isStepExpanded || step.content.length <= 150 ? (
                    <p className="whitespace-pre-wrap">{step.content}</p>
                  ) : (
                    <>
                      <p className="whitespace-pre-wrap">{contentPreview}</p>
                      <button
                        onClick={() => toggleStep(index)}
                        className="text-blue-600 hover:text-blue-700 text-xs mt-1"
                      >
                        Show more
                      </button>
                    </>
                  )}
                  {isStepExpanded && step.content.length > 150 && (
                    <button
                      onClick={() => toggleStep(index)}
                      className="text-blue-600 hover:text-blue-700 text-xs mt-1"
                    >
                      Show less
                    </button>
                  )}
                </div>
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
}
