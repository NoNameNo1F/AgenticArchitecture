'use client';

import { Brain, Zap, Eye, Flag, CheckCircle2, AlertCircle, Loader2 } from 'lucide-react';
import type { ActivityEvent, ActivityEventType } from '@/lib/types';

interface Props {
  event: ActivityEvent;
}

const configs: Record<ActivityEventType, {
  icon: React.ReactNode;
  label: string;
  border: string;
  bg: string;
  labelColor: string;
}> = {
  'activity.start': {
    icon: <Flag size={14} />,
    label: 'Started',
    border: 'border-violet-500/40',
    bg: 'bg-violet-950/30',
    labelColor: 'text-violet-400',
  },
  'activity.step': {
    icon: <Brain size={14} />,
    label: 'Thought',
    border: 'border-blue-500/40',
    bg: 'bg-blue-950/30',
    labelColor: 'text-blue-400',
  },
  'activity.tool_call': {
    icon: <Zap size={14} />,
    label: 'Tool Call',
    border: 'border-amber-500/40',
    bg: 'bg-amber-950/30',
    labelColor: 'text-amber-400',
  },
  'activity.tool_result': {
    icon: <Eye size={14} />,
    label: 'Tool Result',
    border: 'border-emerald-500/40',
    bg: 'bg-emerald-950/30',
    labelColor: 'text-emerald-400',
  },
  'activity.complete': {
    icon: <CheckCircle2 size={14} />,
    label: 'Complete',
    border: 'border-teal-500/40',
    bg: 'bg-teal-950/30',
    labelColor: 'text-teal-400',
  },
  'activity.error': {
    icon: <AlertCircle size={14} />,
    label: 'Error',
    border: 'border-red-500/40',
    bg: 'bg-red-950/30',
    labelColor: 'text-red-400',
  },
};

export default function ActivityCard({ event }: Props) {
  const cfg = configs[event.type] ?? configs['activity.step'];

  return (
    <div className={`animate-slide-in rounded-card border ${cfg.border} ${cfg.bg} p-3 text-sm`}>
      {/* Header */}
      <div className="mb-2 flex items-center gap-2">
        <span className={`flex items-center gap-1 font-medium ${cfg.labelColor}`}>
          {cfg.icon}
          {cfg.label}
        </span>
        {event.label && (
          <span className="rounded-tag bg-white/5 px-1.5 py-0.5 text-[11px] text-text-muted">
            {event.label}
          </span>
        )}
        <span className="ml-auto text-[11px] text-text-muted/60">
          {new Date(event.timestamp).toLocaleTimeString()}
        </span>
      </div>

      {/* Detail */}
      {event.detail && (
        <p className="whitespace-pre-wrap font-mono text-[13px] leading-relaxed text-text-primary">
          {event.detail}
        </p>
      )}
    </div>
  );
}

export function StreamingIndicator() {
  return (
    <div className="flex items-center gap-2 text-sm text-text-muted">
      <Loader2 size={14} className="animate-spin" />
      <span>Reasoning…</span>
      <span className="flex gap-0.5">
        {[0, 1, 2].map((i) => (
          <span
            key={i}
            className="inline-block h-1 w-1 rounded-full bg-text-muted animate-pulse-dot"
            style={{ animationDelay: `${i * 0.3}s` }}
          />
        ))}
      </span>
    </div>
  );
}
