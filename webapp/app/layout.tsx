import type { Metadata } from 'next';
import './globals.css';

export const metadata: Metadata = {
  title: 'AgentIntelligent — Streaming Demo',
  description: 'Real-time visualization of multi-turn agentic reasoning with MCP tools',
};

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="en" className="dark">
      <body className="min-h-screen bg-page text-text-primary antialiased">
        {children}
      </body>
    </html>
  );
}
