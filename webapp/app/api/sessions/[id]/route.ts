// This route has been superseded by /api/chat/sessions/[id]
// Kept to avoid 404; returns 410 Gone.
import { NextResponse } from 'next/server';

export async function GET() {
  return NextResponse.json(
    { error: 'This endpoint is deprecated. Use /api/chat/sessions/{id} instead.' },
    { status: 410 },
  );
}
