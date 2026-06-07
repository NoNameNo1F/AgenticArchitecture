'use client';

const colors: Record<string, string> = {
  ChainOfThought: 'bg-blue-900/40 text-blue-300 border-blue-700/40',
  ReAct:          'bg-amber-900/40 text-amber-300 border-amber-700/40',
  PlanAndExecute: 'bg-purple-900/40 text-purple-300 border-purple-700/40',
  Reflection:     'bg-teal-900/40 text-teal-300 border-teal-700/40',
};

export default function PatternBadge({ pattern }: { pattern: string }) {
  // Extract pattern name from "PatternName: reason" format
  const name = pattern.split(':')[0].trim();
  const cls = colors[name] ?? 'bg-elevated text-text-muted border-border';
  return (
    <span className={`rounded-full border px-2 py-0.5 text-xs font-normal ${cls}`}>
      {name}
    </span>
  );
}
