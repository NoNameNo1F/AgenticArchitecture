// This route has been superseded by /api/chat/sessions/[id]/stream
// Kept to avoid 404 for any existing bookmarks; returns 410 Gone.
import { NextResponse } from 'next/server';

export async function POST() {
  return NextResponse.json(
    { error: 'This endpoint is deprecated. Use /api/chat/sessions/{id}/stream instead.' },
    { status: 410 },
  );
}
