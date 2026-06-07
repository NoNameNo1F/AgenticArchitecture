'use client';

import { useEffect, useRef } from 'react';
import { User, Bot } from 'lucide-react';
import type { ConversationMessage, ActivityEvent } from '@/lib/types';
import ActivityCard, { StreamingIndicator } from './ActivityCard';
import PatternBadge from './PatternBadge';

interface Props {
  messages: ConversationMessage[];
  isStreaming: boolean;
}

export default function ConversationView({ messages, isStreaming }: Props) {
  const bottomRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [messages, isStreaming]);

  if (messages.length === 0 && !isStreaming) {
    return (
      <div className="flex flex-1 flex-col items-center justify-center gap-4 text-text-muted">
        <Bot size={48} strokeWidth={1.2} />
        <p className="text-sm">Ask the agent anything. Multi-turn conversation supported.</p>
        <div className="flex flex-wrap justify-center gap-2">
          {[
            'Find all reasoning-related source files',
            'Explain how the orchestrator selects a reasoning pattern',
            'Build a plan to add a new MCP tool to this system',
            'Review and improve the ReActReasoner implementation',
          ].map((s) => (
            <span
              key={s}
              className="cursor-pointer rounded-full border border-border px-3 py-1 text-xs text-text-muted hover:border-accent/40 hover:text-text-primary transition-colors"
            >
              {s}
            </span>
          ))}
        </div>
      </div>
    );
  }

  return (
    <div className="flex flex-1 flex-col gap-6 overflow-y-auto px-4 py-4">
      {messages.map((msg, idx) => (
        <div key={idx} className="flex flex-col gap-3" data-testid="conversation-message">
          {/* Role header */}
          <div className="flex items-center gap-2">
            {msg.role === 'user' ? (
              <>
                <div className="flex h-6 w-6 items-center justify-center rounded-full bg-accent">
                  <User size={12} />
                </div>
                <span className="text-sm font-semibold text-text-primary">You</span>
              </>
            ) : (
              <>
                <div className="flex h-6 w-6 items-center justify-center rounded-full bg-violet-600">
                  <Bot size={12} />
                </div>
                <span className="text-sm font-semibold text-text-primary">Agent</span>
                {msg.chosenPattern && <PatternBadge pattern={msg.chosenPattern} />}
              </>
            )}
          </div>

          {/* Message content */}
          {msg.role === 'user' ? (
            <div className="ml-8 rounded-card border border-border bg-elevated/60 px-4 py-3 text-sm text-text-primary">
              {msg.content}
              {msg.attachments && msg.attachments.length > 0 && (
                <div className="mt-2 flex flex-wrap gap-1">
                  {msg.attachments.map((a) => (
                    <span
                      key={a.name}
                      className="rounded-tag border border-border bg-elevated px-1.5 py-0.5 font-mono text-[11px] text-text-muted"
                    >
                      {a.name}
                    </span>
                  ))}
                </div>
              )}
            </div>
          ) : (
            <div className="ml-8 flex flex-col gap-2" data-testid="assistant-message">
              {/* Activity event cards */}
              {msg.activityEvents && msg.activityEvents.length > 0 && (
                <div className="flex flex-col gap-2">
                  {msg.activityEvents.map((event: ActivityEvent, ei) => (
                    <ActivityCard key={ei} event={event} />
                  ))}
                </div>
              )}

              {/* Final text content */}
              {msg.content && !msg.isStreaming && (
                <div className="rounded-card border border-teal-500/30 bg-teal-950/20 px-4 py-3 text-sm text-text-primary whitespace-pre-wrap">
                  {msg.content}
                </div>
              )}

              {/* Streaming indicator */}
              {msg.isStreaming && <StreamingIndicator />}
            </div>
          )}
        </div>
      ))}

      {/* Global streaming indicator when nothing yet for current response */}
      {isStreaming && messages[messages.length - 1]?.role === 'user' && (
        <div className="ml-8">
          <StreamingIndicator />
        </div>
      )}

      <div ref={bottomRef} />
    </div>
  );
}
