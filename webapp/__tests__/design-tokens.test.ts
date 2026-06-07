/**
 * AC8 regression test: verify new/modified component files contain no
 * hardcoded hex colour literals or rgb() literals.
 *
 * This is a static analysis test that reads source files as text and
 * asserts against known bad patterns.
 */

import * as fs from 'fs';
import * as path from 'path';

// ── Files to audit (new and modified components from TASK0011) ───────────────

const REPO_ROOT = path.resolve(__dirname, '..', '..');
const WEBAPP_ROOT = path.resolve(__dirname, '..');

const AUDITED_FILES = [
  'components/QueryInput.tsx',
  'components/AttachmentChip.tsx',
  'components/SessionConfigBar.tsx',
  'components/SessionSidebar.tsx',
  'components/InfoPanel.tsx',
];

// ── Patterns that are not allowed ────────────────────────────────────────────

// Literal hex colours: #rgb, #rrggbb, #rrggbbaa
const HEX_COLOUR_PATTERN = /#[0-9a-fA-F]{3,8}\b/g;

// rgb() or rgba() function calls with numeric args (not CSS variable refs)
const RGB_LITERAL_PATTERN = /rgba?\(\s*\d+/g;

// ── Allow-list: patterns that look like hex but are not colours ──────────────

// The `#` from JSX IDs, URL fragments, or comment markers is OK.
// We filter those out by requiring the hex to appear in a string literal
// context: inside quotes or as a standalone value that looks like a colour.
// Simple approach: split file into lines, check each token.

function extractHexColoursFromLine(line: string): string[] {
  // Skip comment-only lines
  const trimmed = line.trimStart();
  if (trimmed.startsWith('//') || trimmed.startsWith('*') || trimmed.startsWith('/*')) {
    return [];
  }

  const matches = line.match(HEX_COLOUR_PATTERN) ?? [];
  return matches;
}

function extractRgbLiteralsFromLine(line: string): string[] {
  const trimmed = line.trimStart();
  if (trimmed.startsWith('//') || trimmed.startsWith('*') || trimmed.startsWith('/*')) {
    return [];
  }

  const matches = line.match(RGB_LITERAL_PATTERN) ?? [];
  return matches;
}

// ── Tests ─────────────────────────────────────────────────────────────────────

describe('AC8 — No hardcoded hex values in new components', () => {
  for (const relativePath of AUDITED_FILES) {
    const absolutePath = path.join(WEBAPP_ROOT, relativePath);

    it(`${relativePath} contains no hardcoded hex colour literals`, () => {
      const source = fs.readFileSync(absolutePath, 'utf-8');
      const lines = source.split('\n');

      const violations: string[] = [];
      lines.forEach((line, idx) => {
        const hexMatches = extractHexColoursFromLine(line);
        for (const match of hexMatches) {
          violations.push(`Line ${idx + 1}: ${match} — ${line.trim()}`);
        }
      });

      if (violations.length > 0) {
        fail(
          `Found hardcoded hex colour literals in ${relativePath}:\n` +
            violations.join('\n'),
        );
      }
    });

    it(`${relativePath} contains no hardcoded rgb() literals`, () => {
      const source = fs.readFileSync(absolutePath, 'utf-8');
      const lines = source.split('\n');

      const violations: string[] = [];
      lines.forEach((line, idx) => {
        const rgbMatches = extractRgbLiteralsFromLine(line);
        for (const match of rgbMatches) {
          violations.push(`Line ${idx + 1}: ${match} — ${line.trim()}`);
        }
      });

      if (violations.length > 0) {
        fail(
          `Found hardcoded rgb() literals in ${relativePath}:\n` +
            violations.join('\n'),
        );
      }
    });
  }
});
