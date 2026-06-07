/**
 * Unit tests for webapp/components/QueryInput.tsx
 *
 * Covers: file validation, attachment chips, submission, clearing after submit.
 */

import React from 'react';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import QueryInput from '@/components/QueryInput';

// ── Constants ─────────────────────────────────────────────────────────────────

const MAX_IMAGE_BYTES = 10 * 1024 * 1024;    // 10 MB
const MAX_DOC_BYTES = 20 * 1024 * 1024;      // 20 MB
const VALID_IMAGE_BYTES = 1 * 1024 * 1024;   // 1 MB
const VALID_DOC_BYTES = 5 * 1024 * 1024;     // 5 MB

// ── Helpers ───────────────────────────────────────────────────────────────────

function makeFile(name: string, sizeBytes: number, type: string): File {
  // File constructor doesn't honour explicit size — we set a Blob of the right length
  const content = new Uint8Array(sizeBytes);
  return new File([content], name, { type });
}

function renderQueryInput(overrides: Partial<React.ComponentProps<typeof QueryInput>> = {}) {
  const defaults = {
    onSubmit: jest.fn(),
    isStreaming: false,
  };
  return render(<QueryInput {...defaults} {...overrides} />);
}

// ── Rendering ─────────────────────────────────────────────────────────────────

describe('QueryInput — rendering', () => {
  it('renders_Textarea_AndSubmitButton', () => {
    renderQueryInput();

    expect(screen.getByRole('textbox')).toBeInTheDocument();
    expect(screen.getByTitle('Send (Enter)')).toBeInTheDocument();
  });

  it('renders_AttachButton', () => {
    renderQueryInput();

    expect(screen.getByTestId('attach-button')).toBeInTheDocument();
  });

  it('renders_HiddenFileInput', () => {
    renderQueryInput();

    expect(screen.getByTestId('file-input')).toBeInTheDocument();
  });

  it('submitButton_Disabled_WhenTextareaIsEmpty', () => {
    renderQueryInput();

    const submitButton = screen.getByTitle('Send (Enter)');
    expect(submitButton).toBeDisabled();
  });
});

// ── Submission ────────────────────────────────────────────────────────────────

describe('QueryInput — submission', () => {
  it('onSubmit_Called_WithTextAndEmptyFilesArray_OnFormSubmit', async () => {
    const user = userEvent.setup();
    const onSubmit = jest.fn();
    renderQueryInput({ onSubmit });

    await user.type(screen.getByRole('textbox'), 'Hello agent');
    await user.click(screen.getByTitle('Send (Enter)'));

    expect(onSubmit).toHaveBeenCalledTimes(1);
    expect(onSubmit).toHaveBeenCalledWith('Hello agent', []);
  });

  it('onSubmit_TrimsWhitespace_BeforeCallingCallback', async () => {
    const user = userEvent.setup();
    const onSubmit = jest.fn();
    renderQueryInput({ onSubmit });

    await user.type(screen.getByRole('textbox'), '  trim me  ');
    await user.click(screen.getByTitle('Send (Enter)'));

    expect(onSubmit).toHaveBeenCalledWith('trim me', []);
  });

  it('onSubmit_NotCalled_WhenTextareaIsEmpty', async () => {
    const user = userEvent.setup();
    const onSubmit = jest.fn();
    renderQueryInput({ onSubmit });

    // The button is disabled — clicking should not fire
    const submitButton = screen.getByTitle('Send (Enter)');
    await user.click(submitButton);

    expect(onSubmit).not.toHaveBeenCalled();
  });

  it('textarea_ClearedAfterSubmit', async () => {
    const user = userEvent.setup();
    renderQueryInput();
    const textarea = screen.getByRole('textbox') as HTMLTextAreaElement;

    await user.type(textarea, 'Some message');
    await user.click(screen.getByTitle('Send (Enter)'));

    expect(textarea.value).toBe('');
  });
});

// ── File attachment validation ────────────────────────────────────────────────

describe('QueryInput — file validation', () => {
  it('selectValidImage_AddsChip_NoError', async () => {
    const user = userEvent.setup();
    renderQueryInput();

    const fileInput = screen.getByTestId('file-input') as HTMLInputElement;
    const validImage = makeFile('photo.png', VALID_IMAGE_BYTES, 'image/png');

    await user.upload(fileInput, validImage);

    // Chip should appear — identified by filename text
    await waitFor(() => {
      expect(screen.getByTitle('photo.png')).toBeInTheDocument();
    });
    expect(screen.queryByTestId('file-error')).not.toBeInTheDocument();
  });

  it('selectOversizedImage_ShowsError_DoesNotAddChip', async () => {
    const user = userEvent.setup();
    renderQueryInput();

    const fileInput = screen.getByTestId('file-input') as HTMLInputElement;
    const tooBigImage = makeFile('huge.jpg', MAX_IMAGE_BYTES + 1, 'image/jpeg');

    await user.upload(fileInput, tooBigImage);

    await waitFor(() => {
      expect(screen.getByTestId('file-error')).toBeInTheDocument();
    });
    expect(screen.getByTestId('file-error')).toHaveTextContent('Image files must be under 10 MB');
    expect(screen.queryByTitle('huge.jpg')).not.toBeInTheDocument();
  });

  it('selectOversizedDocument_ShowsError_DoesNotAddChip', async () => {
    const user = userEvent.setup();
    renderQueryInput();

    const fileInput = screen.getByTestId('file-input') as HTMLInputElement;
    const tooBigPdf = makeFile('large.pdf', MAX_DOC_BYTES + 1, 'application/pdf');

    await user.upload(fileInput, tooBigPdf);

    await waitFor(() => {
      expect(screen.getByTestId('file-error')).toBeInTheDocument();
    });
    expect(screen.getByTestId('file-error')).toHaveTextContent('Document files must be under 20 MB');
    expect(screen.queryByTitle('large.pdf')).not.toBeInTheDocument();
  });

  it('selectUnsupportedMime_ShowsError_DoesNotAddChip', async () => {
    const user = userEvent.setup();
    renderQueryInput();

    const fileInput = screen.getByTestId('file-input') as HTMLInputElement;
    const exeFile = makeFile('virus.exe', 1024, 'application/x-msdownload');

    await user.upload(fileInput, exeFile);

    await waitFor(() => {
      expect(screen.getByTestId('file-error')).toBeInTheDocument();
    });
    expect(screen.getByTestId('file-error')).toHaveTextContent('File type not supported');
    expect(screen.queryByTitle('virus.exe')).not.toBeInTheDocument();
  });

  it('chipRemoveButton_RemovesFile', async () => {
    const user = userEvent.setup();
    renderQueryInput();

    const fileInput = screen.getByTestId('file-input') as HTMLInputElement;
    const file = makeFile('doc.txt', 500, 'text/plain');

    await user.upload(fileInput, file);

    await waitFor(() => {
      expect(screen.getByTitle('doc.txt')).toBeInTheDocument();
    });

    const removeButton = screen.getByTestId('attachment-chip-remove');
    await user.click(removeButton);

    await waitFor(() => {
      expect(screen.queryByTitle('doc.txt')).not.toBeInTheDocument();
    });
  });

  it('submit_WithFiles_CallsOnSubmitWithFilesArray', async () => {
    const user = userEvent.setup();
    const onSubmit = jest.fn();
    renderQueryInput({ onSubmit });

    const fileInput = screen.getByTestId('file-input') as HTMLInputElement;
    const file = makeFile('data.csv', VALID_DOC_BYTES, 'text/csv');

    await user.upload(fileInput, file);
    await waitFor(() => screen.getByTitle('data.csv'));

    await user.type(screen.getByRole('textbox'), 'Analyse data');
    await user.click(screen.getByTitle('Send (Enter)'));

    expect(onSubmit).toHaveBeenCalledWith('Analyse data', [file]);
  });

  it('submit_WithFiles_ClearsChipsAfterSubmit', async () => {
    const user = userEvent.setup();
    renderQueryInput();

    const fileInput = screen.getByTestId('file-input') as HTMLInputElement;
    const file = makeFile('report.pdf', VALID_DOC_BYTES, 'application/pdf');

    await user.upload(fileInput, file);
    await waitFor(() => screen.getByTitle('report.pdf'));

    await user.type(screen.getByRole('textbox'), 'Please review');
    await user.click(screen.getByTitle('Send (Enter)'));

    await waitFor(() => {
      expect(screen.queryByTitle('report.pdf')).not.toBeInTheDocument();
    });
  });

  it('selectMoreThanFiveFiles_ShowsError_OnlyAddsUpToLimit', async () => {
    const user = userEvent.setup();
    renderQueryInput();

    const fileInput = screen.getByTestId('file-input') as HTMLInputElement;

    // Upload 5 valid files first to fill the limit
    const firstBatch = [
      makeFile('a.txt', 500, 'text/plain'),
      makeFile('b.txt', 500, 'text/plain'),
      makeFile('c.txt', 500, 'text/plain'),
      makeFile('d.txt', 500, 'text/plain'),
      makeFile('e.txt', 500, 'text/plain'),
    ];
    await user.upload(fileInput, firstBatch);
    await waitFor(() => screen.getByTitle('a.txt'));

    // Attempt to upload a 6th file — should trigger the max-files error
    const sixthFile = makeFile('f.txt', 500, 'text/plain');
    await user.upload(fileInput, sixthFile);

    await waitFor(() => {
      expect(screen.getByTestId('file-error')).toBeInTheDocument();
    });
    expect(screen.getByTestId('file-error')).toHaveTextContent('Maximum 5 files allowed');
    // The 6th file should not be added as a chip
    expect(screen.queryByTitle('f.txt')).not.toBeInTheDocument();
  });

  it('dismissError_ClearsFileError', async () => {
    const user = userEvent.setup();
    renderQueryInput();

    const fileInput = screen.getByTestId('file-input') as HTMLInputElement;
    const badFile = makeFile('bad.exe', 1024, 'application/x-msdownload');

    await user.upload(fileInput, badFile);
    await waitFor(() => screen.getByTestId('file-error'));

    // Click the X dismiss button inside the error banner
    const dismissButton = screen.getByLabelText('Dismiss error');
    await user.click(dismissButton);

    await waitFor(() => {
      expect(screen.queryByTestId('file-error')).not.toBeInTheDocument();
    });
  });
});

// ── Streaming state ───────────────────────────────────────────────────────────

describe('QueryInput — streaming state', () => {
  it('isStreaming_True_ShowsStopButton', () => {
    renderQueryInput({ isStreaming: true });

    expect(screen.getByTitle('Stop')).toBeInTheDocument();
    expect(screen.queryByTitle('Send (Enter)')).not.toBeInTheDocument();
  });

  it('onStop_Called_WhenStopButtonClicked', async () => {
    const user = userEvent.setup();
    const onStop = jest.fn();
    renderQueryInput({ isStreaming: true, onStop });

    await user.click(screen.getByTitle('Stop'));

    expect(onStop).toHaveBeenCalledTimes(1);
  });
});
